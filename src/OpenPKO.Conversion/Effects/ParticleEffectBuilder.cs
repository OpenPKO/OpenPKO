using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Conversion.Models.Gltf;
using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Geometry;
using OpenPKO.Legacy.MindPower.Particles;
using OpenPKO.Logging;
using static OpenPKO.Conversion.Effects.EffectValues;

namespace OpenPKO.Conversion.Effects
{
    /// <summary>
    /// Converts a parsed .par file into a particle effect. If a module set covers the original type of a system, the
    /// system converts. The builder skips and logs a system of another type, or a system or strip that it cannot convert.
    /// It logs the parts that the format does not contain, one time for each file. The first two functions give the
    /// content path of a converted texture or effect mesh, or null if it is not there. The third function gives true if
    /// a file is in the effect folder.
    /// </summary>
    public class ParticleEffectBuilder(string fileName, Func<string, string> convertTexture,
        Func<string, string> convertMesh, Func<string, bool> isEffectFile)
    {
        private const uint PlayTimeVersion = 6;

        private const uint RangeDivisorVersion = 13;

        private const int PointFilter = 1;

        private const int LinearFilter = 2;

        private const string ModelEffectExtension = ".eff";

        private const string ParticleEffectExtension = ".par";

        private const float DegreesPerRadian = 180f / MathF.PI;

        private const float ShrinkEndDistance = 0.5f;

        private const int VerticesPerSample = 2;

        private const float DecalCoveredSizeAdded = 1;

        private static readonly ParticleSystemType[] ConvertedTypes =
        [
            ParticleSystemType.Snow, ParticleSystemType.Fire, ParticleSystemType.Blast, ParticleSystemType.Ripple,
            ParticleSystemType.Model, ParticleSystemType.Strip, ParticleSystemType.Wind, ParticleSystemType.Arrow,
            ParticleSystemType.Round, ParticleSystemType.Shrink, ParticleSystemType.Range2, ParticleSystemType.Dummy,
            ParticleSystemType.Shade,
        ];

        private static readonly Float3 NoAngle = new Float3(0, 0, 0);

        private static readonly Rgba White = new Rgba(255, 255, 255, 255);

        private readonly List<string> _partsNotConverted = [];

        public ParticleEffectFile Build(ParFile source)
        {
            if (source.Models?.Length > 0)
            {
                AddPart("character models");
            }

            var systems = source.Emitters
                .Select((emitter, index) => BuildSystem(emitter, index, source))
                .Where(system => system != null)
                .ToArray();
            var strips = (source.Strips ?? [])
                .Select(BuildStrip)
                .Where(strip => strip != null)
                .ToArray();

            if (_partsNotConverted.Count > 0)
            {
                Log.Warning(
                    $"particle effect '{fileName}' parts not converted: {string.Join(", ", _partsNotConverted)}");
            }

            return new ParticleEffectFile { Systems = systems, Strips = strips };
        }

        private Strip BuildStrip(ParticleStrip source, int index)
        {
            var context = $"particle effect '{fileName}' strip {index}";

            if (source.Dummy[0] < 0 || source.Dummy[1] < 0 || source.MaxLength < 1 || !(source.Life > 0)
                || !(source.Step >= 0))
            {
                Log.Warning($"{context}: dummies {source.Dummy[0]} and {source.Dummy[1]}, length {source.MaxLength}, "
                            + $"life {source.Life} or interval {source.Step} is not valid, skipped");

                return null;
            }

            var texture = convertTexture(source.TextureName);

            if (texture == null)
            {
                Log.Warning($"{context}: texture '{source.TextureName}' is missing, skipped");

                return null;
            }

            if (FindBlendClass(source.SourceBlend, source.DestinationBlend, context) is not { } blend)
            {
                return null;
            }

            return new Strip
            {
                StartDummy = (uint)source.Dummy[0],
                EndDummy = (uint)source.Dummy[1],
                MaxSamples = (source.MaxLength + 1) / VerticesPerSample,
                Interval = source.Step,
                Life = source.Life,
                Color = ToRgba(source.Color),
                Texture = texture,
                Blend = blend,
            };
        }

        private static BlendClass? FindBlendClass(int sourceBlend, int destinationBlend, string context)
        {
            var blend = BlendClassTable.Find(sourceBlend, destinationBlend);
            var pair = $"{(D3DBlend)sourceBlend}/{(D3DBlend)destinationBlend}";

            if (blend == null)
            {
                Log.Warning($"{context}: blend {pair} has no blend class, skipped");

                return null;
            }

            if (!blend.IsExact)
            {
                Log.Warning($"{context}: blend {pair} has no exact blend class, converted as {blend.Blend}");
            }

            return blend.Blend;
        }

        private ParticleSystem BuildSystem(ParticleEmitter source, int index, ParFile file)
        {
            var context = $"particle effect '{fileName}' system {index} '{source.PartName}'";

            if (source.Type == ParticleSystemType.Blast2)
            {
                Log.Warning($"{context}: type Blast2 moves by the direction of the damage text, which no module "
                            + "covers, skipped");

                return null;
            }

            if (source.Type == ParticleSystemType.Blast3)
            {
                Log.Warning($"{context}: type Blast3 has a ring of velocities, which no module covers, skipped");

                return null;
            }

            if (!ConvertedTypes.Contains(source.Type))
            {
                Log.Warning($"{context}: type {source.Type} has no module set yet, skipped");

                return null;
            }

            if (source.UsePath != 0 && source.Path.PathPoints.Length < 2)
            {
                Log.Warning($"{context}: its path has {source.Path.PathPoints.Length} points, skipped");

                return null;
            }

            if (source.ModelRangeFlag != 0)
            {
                Log.Warning($"{context}: model point ranges are not supported, skipped");

                return null;
            }

            if (source.Type == ParticleSystemType.Fire && !string.IsNullOrEmpty(source.HitEffectName)
                                                       && source.UsePath == 0)
            {
                Log.Warning($"{context}: the original stops a fire with a hit effect and no path before it spawns, "
                            + "skipped");

                return null;
            }

            var hasLifetime = source.Type is not (ParticleSystemType.Strip or ParticleSystemType.Range2);
            var hasFullLife = source.Type is ParticleSystemType.Model or ParticleSystemType.Arrow
                or ParticleSystemType.Wind or ParticleSystemType.Round or ParticleSystemType.Shade;
            var rangeDivisor = hasLifetime && !hasFullLife ? FindRangeDivisor(source, file.Version) : 1;
            var isContinuous = source.Type is not (ParticleSystemType.Blast or ParticleSystemType.Model
                or ParticleSystemType.Strip or ParticleSystemType.Arrow or ParticleSystemType.Round
                or ParticleSystemType.Shade);

            if ((source.Type != ParticleSystemType.Strip && !(source.Life > 0)) || rangeDivisor < 1
                || source.FrameSize.Length == 0 || (isContinuous && !(source.Step >= 0)))
            {
                Log.Warning($"{context}: life {source.Life}, range divisor {rangeDivisor}, spawn interval "
                            + $"{source.Step} or {source.FrameSize.Length} keys is not valid, skipped");

                return null;
            }

            if (source.Type == ParticleSystemType.Snow && (source.Velocity == 0 || source.Direction.Z == 0))
            {
                Log.Warning($"{context}: the up speed is 0, so no particle spawns, skipped");

                return null;
            }

            if (source.ModelDirection != 0 && source.Type is not (ParticleSystemType.Model or ParticleSystemType.Strip))
            {
                AddPart("model direction");
            }

            if (source.Mediay != 0)
            {
                AddPart("mediay");
            }

            var isOld = file.Version < PlayTimeVersion;
            var overLife = source.FrameSize.Select((size, key) => new ParticleKeyframe
            {
                Size = size,
                Color = ToRgba(source.FrameColor[key]),
                // Because the axis swap mirrors the space, each rotation turns in the opposite direction.
                Angle = ToFloat3(-Axis.ToGltf(source.FrameAngle[key]) * DegreesPerRadian),
            }).ToArray();
            var system = new ParticleSystem
            {
                ParticleCount = source.Type is ParticleSystemType.Model or ParticleSystemType.Strip
                    or ParticleSystemType.Arrow or ParticleSystemType.Shade
                    ? 1
                    : source.ParticleCount,
                Billboard = source.Billboard != 0,
                Offset = ToFloat3(Axis.ToGltf(source.Offset)),
                Delay = isOld ? 0 : source.DelayTime,
                // The original plays each system of an old file for the file length.
                PlayTime = isOld ? file.Length : source.PlayTime,
                HitEffect = FindHitEffect(source.HitEffectName, context),
                Lifetime = hasLifetime
                    ? new ParticleLifetime
                    {
                        Life = source.Life,
                        RangeDivisor = rangeDivisor,
                        Loops = source.Type == ParticleSystemType.Round,
                    }
                    : null,
                // A strip shows its first key. A range2 particle has the size of the first key and stays white. Wind and
                // arrow particles do not turn by the keys.
                OverLife = source.Type switch
                {
                    ParticleSystemType.Strip => overLife[..1],
                    ParticleSystemType.Range2 =>
                        [new ParticleKeyframe { Size = source.FrameSize[0], Color = White, Angle = NoAngle }],
                    ParticleSystemType.Wind or ParticleSystemType.Arrow => overLife
                        .Select(key => new ParticleKeyframe { Size = key.Size, Color = key.Color, Angle = NoAngle })
                        .ToArray(),
                    _ => overLife,
                },
                Path = source.UsePath != 0
                    ? new ParticlePath
                    {
                        Speed = source.Path.Velocity,
                        Points = source.Path.PathPoints.Select(point => ToFloat3(Axis.ToGltf(point))).ToArray(),
                    }
                    : null,
            };

            if (!AddMeshOrModelEffect(system, source, context))
            {
                return null;
            }

            switch (source.Type)
            {
                case ParticleSystemType.Blast:
                    AddBlastModules(system, source);
                    break;
                case ParticleSystemType.Model:
                    AddModelModules(system);
                    break;
                case ParticleSystemType.Arrow:
                    AddModelModules(system);
                    // The original does not turn the model effect of an arrow to the camera.
                    system.Billboard &= system.ModelEffect == null;
                    break;
                case ParticleSystemType.Round:
                    AddRoundModules(system, source);
                    break;
                case ParticleSystemType.Strip:
                    AddModelModules(system);
                    // A strip shows at the corner of its range, and not at the centre.
                    system.Offset = ToFloat3(Axis.ToGltf(source.Offset - (ReadRange(source) / 2)));
                    break;
                case ParticleSystemType.Shade:
                    AddDecalModules(system, source);
                    break;
                default:
                    AddContinuousModules(system, source, rangeDivisor);
                    break;
            }

            return system;
        }

        private bool AddMeshOrModelEffect(ParticleSystem system, ParticleEmitter source, string context)
        {
            if (source.ModelName.EndsWith(ModelEffectExtension, StringComparison.OrdinalIgnoreCase))
            {
                if (!isEffectFile(source.ModelName))
                {
                    Log.Warning($"{context}: model effect '{source.ModelName}' is missing, skipped");

                    return false;
                }

                system.ModelEffect = Path.GetFileNameWithoutExtension(source.ModelName).ToLowerInvariant();
                system.EndsWithModelEffect = source.Type is ParticleSystemType.Model or ParticleSystemType.Strip
                    or ParticleSystemType.Arrow;

                system.BindsToDummy = source.Type is ParticleSystemType.Model or ParticleSystemType.Strip
                                      && !system.Billboard && source.ModelDirection == 0;
                system.HasModelDirection = source.Type is ParticleSystemType.Model or ParticleSystemType.Strip
                                           && !system.Billboard && source.ModelDirection != 0;

                // The original turns the model effect of these types to the velocity of the particle.
                if (source.Type is ParticleSystemType.Shrink or ParticleSystemType.Range2)
                {
                    system.AlignToVelocity = true;
                    system.Billboard = false;
                }

                return true;
            }

            system.Mesh = BuiltInMesh.All.Contains(source.ModelName) ? source.ModelName : convertMesh(source.ModelName);

            if (system.Mesh == null)
            {
                Log.Warning($"{context}: mesh '{source.ModelName}' is missing or did not convert, skipped");

                return false;
            }

            system.Texture = convertTexture(source.TextureName);

            if (system.Texture == null)
            {
                Log.Warning($"{context}: texture '{source.TextureName}' is missing, skipped");

                return false;
            }

            if (FindBlendClass(source.SourceBlend, source.DestinationBlend, context) is not { } blend)
            {
                return false;
            }

            if (source.MagFilter is not (PointFilter or LinearFilter) || source.MinFilter != source.MagFilter)
            {
                Log.Warning($"{context}: texture filters {source.MinFilter}/{source.MagFilter} converted by the "
                            + "magnification filter, linear when it is not point");
            }

            system.Blend = blend;
            system.TextureFilter = source.MagFilter == PointFilter ? TextureFilter.Nearest : TextureFilter.Linear;

            return true;
        }

        private static void AddBlastModules(ParticleSystem system, ParticleEmitter source)
        {
            var direction = Axis.ToGltf(source.Direction);

            system.Spawn = new ParticleSpawn { Kind = SpawnKind.Burst };
            system.Origin = new ParticleOrigin
            {
                Kind = OriginKind.Box,
                Size = ToFloat3(Axis.ToGltf(ReadRange(source))),
            };
            system.Velocity = new ParticleVelocity
            {
                Kind = VelocityKind.RandomBox,
                Speed = source.Velocity,
                // The original makes the Y speed negative. The factor of that axis is negative here, and the result is
                // the same velocity for the same random values.
                Direction = new Float3(direction.X, direction.Y, -direction.Z),
                RandomSigns = true,
            };
            system.Motion = new ParticleMotion
            {
                Kind = MotionKind.Ballistic,
                Acceleration = ToFloat3(Axis.ToGltf(source.Acceleration)),
            };
        }

        private static void AddContinuousModules(ParticleSystem system, ParticleEmitter source, int rangeDivisor)
        {
            var direction = Axis.ToGltf(source.Direction);
            var directionVelocity = new ParticleVelocity
            {
                Kind = VelocityKind.Direction,
                Speed = source.Velocity,
                Direction = ToFloat3(direction),
            };

            system.Spawn = new ParticleSpawn { Kind = SpawnKind.Continuous, Interval = source.Step };
            system.Origin = new ParticleOrigin { Kind = OriginKind.Box, Size = ToFloat3(Axis.ToGltf(ReadRange(source))) };
            system.Motion = new ParticleMotion
            {
                Kind = MotionKind.Linear,
                // The original takes a random sign in each step, also for a zero acceleration.
                Jitter = source.Type is ParticleSystemType.Snow or ParticleSystemType.Fire or ParticleSystemType.Dummy
                    ? ToFloat3(Axis.ToGltf(source.Acceleration))
                    : null,
            };

            switch (source.Type)
            {
                case ParticleSystemType.Snow:
                    system.StopBehavior = StopBehavior.StopEmitting;
                    system.Velocity = new ParticleVelocity
                    {
                        Kind = VelocityKind.RandomRange,
                        Speed = source.Velocity,
                        Direction = ToFloat3(direction),
                        RandomSigns = true,
                        RangeDivisor = rangeDivisor,
                    };
                    break;
                case ParticleSystemType.Fire:
                    system.StopBehavior = StopBehavior.StopEmitting;
                    system.Velocity = directionVelocity;
                    // The original stops at the path end also when the hit effect name does not resolve.
                    system.End = !string.IsNullOrEmpty(source.HitEffectName)
                        ? new ParticleEnd { Kind = EndKind.PathEnd }
                        : null;
                    break;
                case ParticleSystemType.Wind:
                    AddWindModules(system, source, direction);
                    break;
                case ParticleSystemType.Dummy:
                    system.Origin = new ParticleOrigin { Kind = OriginKind.Segment };
                    system.Velocity = directionVelocity;
                    break;
                case ParticleSystemType.Ripple:
                    system.Spawn.SpawnAtStart = true;
                    // The original gives a ripple mesh the bone of its effect when it spawns, and keeps it.
                    system.BindsAtSpawn = system.Mesh != null && !system.Billboard;
                    break;
                case ParticleSystemType.Shrink:
                    system.StopBehavior = StopBehavior.StopEmitting;
                    system.Velocity = new ParticleVelocity { Kind = VelocityKind.TowardCenter, Speed = source.Velocity };
                    system.End = new ParticleEnd { Kind = EndKind.CenterDistance, Distance = ShrinkEndDistance };
                    break;
                case ParticleSystemType.Range2:
                    // The life of a range2 system is the time that it spawns.
                    system.Spawn.Duration = source.Life;
                    system.Origin.Kind = OriginKind.BoxTop;
                    system.Velocity = directionVelocity;
                    system.End = new ParticleEnd { Kind = EndKind.GroundContact };
                    break;
            }
        }

        /// <summary>
        /// The original moves a wind particle out along its Y direction and up along its Z direction, and it turns the
        /// movement about its Z axis at the speed. The X direction has no effect.
        /// </summary>
        private static void AddWindModules(ParticleSystem system, ParticleEmitter source, Vector3 direction)
        {
            var spiral = new Vector3(0, direction.Y, direction.Z);

            system.Velocity = new ParticleVelocity
            {
                Kind = VelocityKind.Direction,
                Speed = spiral.Length(),
                Direction = ToFloat3(spiral),
            };
            system.Motion = new ParticleMotion
            {
                Kind = MotionKind.Spiral,
                OrbitSpeed = ToGltfOrbitSpeed(source.Velocity),
            };
        }

        /// <summary>
        /// The original places the particles at equal angles on a ring of the Y range, from its Y axis, and turns them
        /// about its Z axis at the speed.
        /// </summary>
        private static void AddRoundModules(ParticleSystem system, ParticleEmitter source)
        {
            system.Spawn = new ParticleSpawn { Kind = SpawnKind.OneShot };
            system.Origin = new ParticleOrigin { Kind = OriginKind.Ring, Radius = source.Range[1] };
            system.Motion = new ParticleMotion
            {
                Kind = MotionKind.Orbit,
                OrbitSpeed = ToGltfOrbitSpeed(source.Velocity),
            };
        }

        private static float ToGltfOrbitSpeed(float radiansPerSecond)
        {
            return -radiansPerSecond * DegreesPerRadian;
        }

        private static Vector3 ReadRange(ParticleEmitter source)
        {
            return new Vector3(source.Range[0], source.Range[1], source.Range[2]);
        }

        private static void AddModelModules(ParticleSystem system)
        {
            system.Spawn = new ParticleSpawn { Kind = SpawnKind.Single };
            system.Origin = new ParticleOrigin { Kind = OriginKind.BoxCenter };
            system.Motion = new ParticleMotion { Kind = MotionKind.None };
        }

        private static void AddDecalModules(ParticleSystem system, ParticleEmitter source)
        {
            AddModelModules(system);
            system.Spawn.Kind = SpawnKind.OneShot;
            system.Decal = true;
            system.Mesh = null;
            system.Billboard = false;
            system.Offset = ToFloat3(Axis.ToGltf(source.Offset - (ReadRange(source) / 2)));
            system.Lifetime.Life = source.Life * source.FrameSize.Length;
            system.OverLife = system.OverLife
                .Select(key => new ParticleKeyframe
                    { Size = source.FrameSize[0] + DecalCoveredSizeAdded, Color = key.Color, Angle = NoAngle })
                .ToArray();
        }

        private static int FindRangeDivisor(ParticleEmitter source, uint version)
        {
            if (version >= RangeDivisorVersion)
            {
                return source.Roadom;
            }

            return source.Type is ParticleSystemType.Snow or ParticleSystemType.Fire or ParticleSystemType.Dummy
                ? 4
                : 2;
        }

        private string FindHitEffect(string name, string context)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            if (name.EndsWith(ParticleEffectExtension, StringComparison.OrdinalIgnoreCase) && isEffectFile(name))
            {
                return Path.GetFileNameWithoutExtension(name).ToLowerInvariant();
            }

            Log.Warning($"{context}: hit effect '{name}' names no particle effect, not converted");

            return null;
        }

        private void AddPart(string part)
        {
            if (!_partsNotConverted.Contains(part))
            {
                _partsNotConverted.Add(part);
            }
        }
    }
}
