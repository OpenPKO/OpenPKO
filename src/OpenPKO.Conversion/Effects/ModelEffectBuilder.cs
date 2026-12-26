using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Conversion.Models.Gltf;
using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Effects;
using OpenPKO.Legacy.MindPower.Geometry;
using OpenPKO.Logging;
using static OpenPKO.Conversion.Effects.EffectValues;

namespace OpenPKO.Conversion.Effects
{
    /// <summary>
    /// Turns a parsed .eff into a model effect. A sub-effect that cannot convert is skipped and logged, and the
    /// parts that the format does not hold are logged once for the file. The two functions give the content path of
    /// a converted texture or effect mesh, or null when it is missing.
    /// </summary>
    public class ModelEffectBuilder(string fileName, Func<string, string> convertTexture,
        Func<string, string> convertMesh)
    {
        // eff2.vsh reads the mesh UV. eff1.vsh, eff3.vsh and eff4.vsh are one program: they read the UV of each
        // vertex from the UV set that the effect sets for the frame.
        private const int MeshUvShader = 1;

        private static readonly int[] UvSetShaders = [0, 2, 3];

        private const uint AlphaVersion = 6;

        private const uint RotationBoardVersion = 7;

        private const float DegreesPerRadian = 180f / MathF.PI;

        private const float UvTolerance = 1e-4f;

        private static readonly Vector2[] QuadUv = [new(0, 1), new(0, 0), new(1, 0), new(1, 1)];

        private static readonly Vector2[] TriangleUv = [new(0, 1), new(0.5f, 0), new(1, 1)];

        private static readonly Dictionary<string, Vector2[]> MeshUv = new Dictionary<string, Vector2[]>
        {
            [BuiltInMesh.Triangle] = TriangleUv,
            [BuiltInMesh.TrianglePlane] = TriangleUv,
            [BuiltInMesh.Rect] = QuadUv,
            [BuiltInMesh.RectZ] = QuadUv,
            [BuiltInMesh.RectPlane] = QuadUv,
        };

        private readonly List<string> _partsNotConverted = [];

        private record UvAnimation(UvSource Source, UvFrames Frames);

        private record UvSets(UvSource Source, Vector2[][] Sets, float FrameTime);

        public ModelEffectFile Build(EffFile source)
        {
            if (source.UsePath != 0)
            {
                AddPart("path");
            }

            if (source.UseSound != 0)
            {
                AddPart("sound");
            }

            var rotation = source.Rotating != 0
                ? BuildRotation(source.RotationAxis, source.RotationVelocity,
                    $"model effect '{fileName}' whole-effect rotation")
                : null;
            var subEffects = source.Effects
                .Select((subEffect, index) => BuildSubEffect(subEffect, index, source.Version))
                .Where(subEffect => subEffect != null)
                .ToArray();

            if (_partsNotConverted.Count > 0)
            {
                Log.Warning($"model effect '{fileName}' parts not converted: {string.Join(", ", _partsNotConverted)}");
            }

            return new ModelEffectFile { Rotation = rotation, SubEffects = subEffects };
        }

        private SubEffect BuildSubEffect(Effect source, int index, uint version)
        {
            var context = $"model effect '{fileName}' sub-effect {index} '{source.Name}'";

            var mesh = BuiltInMesh.All.Contains(source.ModelName) ? source.ModelName : convertMesh(source.ModelName);

            if (mesh == null)
            {
                Log.Warning($"{context}: mesh '{source.ModelName}' is missing or did not convert, skipped");

                return null;
            }

            var blend = BlendClassTable.Find(source.SourceBlend, source.DestinationBlend);
            var pair = $"{(D3DBlend)source.SourceBlend}/{(D3DBlend)source.DestinationBlend}";

            if (blend == null)
            {
                Log.Warning($"{context}: blend {pair} has no blend class, skipped");

                return null;
            }

            if (!blend.IsExact)
            {
                Log.Warning($"{context}: blend {pair} has no exact blend class, converted as {blend.Blend}");
            }

            var isShape = BuiltInMesh.Shapes.Contains(source.ModelName);
            var segments = isShape ? FindSegments(source) : (int?)null;

            if (segments < 1)
            {
                Log.Warning($"{context}: {source.ModelName} has {segments} segments, skipped");

                return null;
            }

            string texture = null;
            TextureFrames textureFrames = null;

            if (source.EffectType == EffectType.FrameTex)
            {
                textureFrames = BuildTextureFrames(source, context);

                if (textureFrames == null)
                {
                    return null;
                }
            }
            else
            {
                texture = convertTexture(source.TextureName);

                if (texture == null)
                {
                    Log.Warning($"{context}: texture '{source.TextureName}' is missing, skipped");

                    return null;
                }
            }

            if (!SelectUvAnimation(source, context, out var uv))
            {
                return null;
            }

            return new SubEffect
            {
                Mesh = mesh,
                Segments = segments,
                Texture = texture,
                TextureFrames = textureFrames,
                Blend = blend.Blend,
                Alpha = version < AlphaVersion || source.Alpha != 0,
                Billboard = source.Billboard != 0,
                RotateToBoard = version < RotationBoardVersion || source.RotationBoard != 0,
                UvSource = uv?.Source ?? UvSource.Mesh,
                UvFrames = uv?.Frames,
                RotationLoop = source.RotationLoop != 0
                    ? BuildRotation(AsVector3(source.RotationLoopVector), source.RotationLoopVector.W,
                        $"{context} rotation loop")
                    : null,
                Keyframes = source.FrameTime.Select((time, frame) => new SubEffectKeyframe
                {
                    Time = time,
                    Scale = ToFloat3(Axis.ToGltf(source.FrameSize[frame])),
                    // The axis swap mirrors the space, so each rotation turns the other way.
                    Angle = ToFloat3(-Axis.ToGltf(source.FrameAngle[frame]) * DegreesPerRadian),
                    Position = ToFloat3(Axis.ToGltf(source.FramePosition[frame])),
                    Color = ToRgba(source.FrameColor[frame]),
                    Shape = isShape ? BuildShape(source, frame) : null,
                }).ToArray(),
            };
        }

        private TextureFrames BuildTextureFrames(Effect source, string context)
        {
            if (source.TextureFrameNames.Length == 0)
            {
                Log.Warning($"{context}: texture frames have no texture, skipped");

                return null;
            }

            var textures = new string[source.TextureFrameNames.Length];

            for (var i = 0; i < textures.Length; i++)
            {
                textures[i] = convertTexture(source.TextureFrameNames[i]);

                if (textures[i] == null)
                {
                    Log.Warning($"{context}: texture frame '{source.TextureFrameNames[i]}' is missing, skipped");

                    return null;
                }
            }

            // The original reads the frame time twice, and the second value is the one it keeps.
            return new TextureFrames { FrameTime = source.TextureFrameTimeB, Textures = textures };
        }

        private bool SelectUvAnimation(Effect source, string context, out UvAnimation uv)
        {
            uv = null;

            if (source.VertexShaderIndex == MeshUvShader)
            {
                return true;
            }

            if (!UvSetShaders.Contains(source.VertexShaderIndex))
            {
                Log.Warning($"{context}: vertex shader index {source.VertexShaderIndex} has no UV source, skipped");

                return false;
            }

            var uvSets = source.EffectType switch
            {
                EffectType.ModelTexture => new UvSets(UvSource.AtlasFrames, source.TextureLists,
                    source.TextureFrameTime),
                EffectType.ModelUv => new UvSets(UvSource.UvScroll, source.TextureCoordinateLists,
                    source.TextureCoordinateFrameTime),
                _ => null,
            };

            if (uvSets == null)
            {
                return true;
            }

            if (!MeshUv.TryGetValue(source.ModelName, out var meshUv))
            {
                // The original fills no UV set for a Cone, Cylinder or effect mesh: the shader reads the sets of an
                // earlier draw.
                var part = uvSets.Source == UvSource.AtlasFrames ? "atlas frames" : "UV scroll";

                AddPart($"{part} on {source.ModelName}");

                return true;
            }
            var rects = new UvRect[uvSets.Sets.Length];

            for (var i = 0; i < rects.Length; i++)
            {
                if (!TryFindRect(uvSets.Sets[i], meshUv, out rects[i]))
                {
                    Log.Warning($"{context}: UV set {i} is not a rect of the {source.ModelName} UV, skipped");

                    return false;
                }
            }

            if (rects.Length == 0 || (rects.Length == 1 && IsWholeTexture(rects[0])))
            {
                return true;
            }

            uv = new UvAnimation(uvSets.Source, new UvFrames { FrameTime = uvSets.FrameTime, Rects = rects });

            return true;
        }

        private static bool TryFindRect(Vector2[] uvSet, Vector2[] meshUv, out UvRect rect)
        {
            rect = default;

            if (uvSet.Length != meshUv.Length)
            {
                return false;
            }

            // In each flat built-in mesh, vertices 0 and 2 differ in U, and vertices 0 and 1 differ in V.
            var size = new Vector2((uvSet[2].X - uvSet[0].X) / (meshUv[2].X - meshUv[0].X),
                (uvSet[0].Y - uvSet[1].Y) / (meshUv[0].Y - meshUv[1].Y));
            var position = uvSet[0] - (meshUv[0] * size);

            for (var i = 0; i < uvSet.Length; i++)
            {
                if (Vector2.Distance(position + (meshUv[i] * size), uvSet[i]) > UvTolerance)
                {
                    return false;
                }
            }

            rect = new UvRect(new Float2(position.X, position.Y), new Float2(size.X, size.Y));

            return true;
        }

        private static bool IsWholeTexture(UvRect rect)
        {
            return rect.Position is { X: 0, Y: 0 } && rect.Size is { X: 1, Y: 1 };
        }

        private static int FindSegments(Effect source)
        {
            return source.UseParameter > 0 ? source.CylinderParameters[0].Segments : source.SegmentCount;
        }

        private static ShapeKeyframe BuildShape(Effect source, int frame)
        {
            if (source.UseParameter > 0)
            {
                var parameters = source.CylinderParameters[frame];

                return new ShapeKeyframe
                {
                    TopRadius = parameters.TopRadius,
                    BottomRadius = parameters.BottomRadius,
                    Height = parameters.Height,
                };
            }

            return new ShapeKeyframe
            {
                // The original makes a cone with no top ring, whatever top radius the file holds.
                TopRadius = source.ModelName == BuiltInMesh.Cone ? 0 : source.TopRadius,
                BottomRadius = source.BottomRadius,
                Height = source.Height,
            };
        }

        private static RotationLoop BuildRotation(Vector3 axis, float radiansPerSecond, string context)
        {
            if (axis == Vector3.Zero)
            {
                Log.Warning($"{context}: the axis has no length, not converted");

                return null;
            }

            return new RotationLoop
            {
                Axis = ToFloat3(Axis.ToGltf(Vector3.Normalize(axis))),
                // The axis swap mirrors the space, so the turn goes the other way.
                Speed = -radiansPerSecond * DegreesPerRadian,
            };
        }

        private void AddPart(string part)
        {
            if (!_partsNotConverted.Contains(part))
            {
                _partsNotConverted.Add(part);
            }
        }

        private static Vector3 AsVector3(Vector4 vector)
        {
            return new Vector3(vector.X, vector.Y, vector.Z);
        }
    }
}
