using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Newtonsoft.Json;
using OpenPKO.Content;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Logging;

namespace OpenPKO.Client.Rendering.Effects;

public class EffectLibrary(IContentSource contentSource)
{
    private const BaseMaterial3D.TextureFilterEnum ModelEffectFilter = BaseMaterial3D.TextureFilterEnum.Linear;

    private const int MaxSegments = 256;

    private const int MaxParticleCount = 100;

    private const float DegreesToRadians = Mathf.Pi / 180f;

    private readonly Dictionary<string, Task<ModelEffectDefinition?>> _modelEffects =
        new Dictionary<string, Task<ModelEffectDefinition?>>(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, Task<ParticleEffectDefinition?>> _particleEffects =
        new Dictionary<string, Task<ParticleEffectDefinition?>>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> ListModelEffects()
    {
        return List(ModelEffectFile.Folder, ModelEffectFile.Extension, ModelEffectFile.NameOf);
    }

    public IReadOnlyList<string> ListParticleEffects()
    {
        return List(ParticleEffectFile.Folder, ParticleEffectFile.Extension, ParticleEffectFile.NameOf);
    }

    public Task<ParticleEffectDefinition?> ReadParticleEffect(string name)
    {
        if (!_particleEffects.TryGetValue(name, out var reading))
        {
            reading = LoadParticleEffect(name);
            _particleEffects[name] = reading;
        }

        return reading;
    }

    private IReadOnlyList<string> List(string folder, string extension, Func<string, string> nameOf)
    {
        return contentSource.List(folder)
            .Where(path => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            .Select(nameOf)
            .ToList();
    }

    public Task<ModelEffectDefinition?> ReadModelEffect(string name)
    {
        if (!_modelEffects.TryGetValue(name, out var reading))
        {
            reading = LoadModelEffect(name);
            _modelEffects[name] = reading;
        }

        return reading;
    }

    public void Clear()
    {
        _modelEffects.Clear();
        _particleEffects.Clear();
    }

    private async Task<TFile?> ReadFile<TFile>(string path, string kind, Func<Stream, TFile> read)
        where TFile : class
    {
        if (!IsContent(path))
        {
            Log.Warning($"no {kind} at '{path}'");

            return null;
        }

        try
        {
            var bytes = await contentSource.Read(path);

            return await Task.Run(() =>
            {
                using var stream = new MemoryStream(bytes);

                return read(stream);
            });
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            Log.Warning($"{kind} '{path}' rejected", exception);

            return null;
        }
    }

    private async Task<ModelEffectDefinition?> LoadModelEffect(string name)
    {
        var path = ModelEffectFile.ContentPath(name);

        if (await ReadFile(path, "model effect", ModelEffectFile.Read) is not { } file)
        {
            return null;
        }

        var rotationProblem = FindRotationProblem(file.Rotation);

        if (rotationProblem != null)
        {
            Log.Warning($"model effect '{path}' rejected: whole-effect rotation {rotationProblem}");

            return null;
        }

        var subEffects = new List<SubEffectDefinition>();

        for (var i = 0; i < file.SubEffects.Length; i++)
        {
            var problem = FindProblem(file.SubEffects[i]);

            if (problem != null)
            {
                Log.Warning($"model effect '{path}' sub-effect {i} rejected: {problem}");

                continue;
            }

            subEffects.Add(CreateSubEffect(file.SubEffects[i]));
        }

        return new ModelEffectDefinition(subEffects, CreateRotationLoop(file.Rotation));
    }

    private string? FindProblem(SubEffect? subEffect)
    {
        if (subEffect == null)
        {
            return "it is null";
        }

        var isBuiltIn = EffectMesh.Contains(subEffect.Mesh);

        if (!isBuiltIn && !IsContent(subEffect.Mesh))
        {
            return $"mesh '{subEffect.Mesh}' is not a mesh the client makes or an effect mesh in the content";
        }

        return FindKeyframeProblem(subEffect)
               ?? (BuiltInMesh.Shapes.Contains(subEffect.Mesh) ? FindShapeProblem(subEffect) : null)
               ?? (isBuiltIn ? null : FindBillboardOrUvProblem(subEffect))
               ?? (FindRotationProblem(subEffect.RotationLoop) is { } rotationProblem
                   ? $"rotation loop {rotationProblem}"
                   : null)
               ?? FindTextureProblem(subEffect)
               ?? FindUvProblem(subEffect);
    }

    private static string? FindKeyframeProblem(SubEffect subEffect)
    {
        if (subEffect.Keyframes.Length == 0)
        {
            return "it has no keyframes";
        }

        for (var i = 0; i < subEffect.Keyframes.Length; i++)
        {
            var keyframe = subEffect.Keyframes[i];

            if (keyframe == null)
            {
                return $"keyframe {i} is null";
            }

            if (!float.IsFinite(keyframe.Time) || keyframe.Time < 0)
            {
                return $"keyframe {i} time {keyframe.Time} is not 0 or more seconds";
            }

            if (!IsFinite(keyframe.Scale) || !IsFinite(keyframe.Angle) || !IsFinite(keyframe.Position))
            {
                return $"keyframe {i} has a scale, angle or position that is not a number";
            }
        }

        return null;
    }

    private static string? FindShapeProblem(SubEffect subEffect)
    {
        if (subEffect.Segments is not (>= 1 and <= MaxSegments))
        {
            return $"segments {subEffect.Segments} is not 1 to {MaxSegments}";
        }

        if (FindBillboardOrUvProblem(subEffect) is { } problem)
        {
            return problem;
        }

        for (var i = 0; i < subEffect.Keyframes.Length; i++)
        {
            var shape = subEffect.Keyframes[i].Shape;

            if (shape == null)
            {
                return $"keyframe {i} has no shape";
            }

            if (!float.IsFinite(shape.TopRadius) || !float.IsFinite(shape.BottomRadius)
                                                 || !float.IsFinite(shape.Height))
            {
                return $"keyframe {i} has a shape that is not a number";
            }
        }

        return null;
    }

    private static string? FindBillboardOrUvProblem(SubEffect subEffect)
    {
        if (subEffect.Billboard)
        {
            return $"mesh '{subEffect.Mesh}' cannot be a billboard";
        }

        return subEffect.UvSource == UvSource.Mesh
            ? null
            : $"UV source {subEffect.UvSource} is not for mesh '{subEffect.Mesh}'";
    }

    private string? FindTextureProblem(SubEffect subEffect)
    {
        if (subEffect.TextureFrames is not { } frames)
        {
            return IsContent(subEffect.Texture) ? null : $"texture '{subEffect.Texture}' is not in the content";
        }

        if (subEffect.Texture != null)
        {
            return "it has a texture and texture frames";
        }

        if (frames.Textures.Length == 0)
        {
            return "texture frames have no texture";
        }

        foreach (var texture in frames.Textures)
        {
            if (!IsContent(texture))
            {
                return $"texture frame '{texture}' is not in the content";
            }
        }

        return FindFrameTimeProblem("texture frame time", frames.FrameTime, frames.Textures.Length);
    }

    private static string? FindUvProblem(SubEffect subEffect)
    {
        if (subEffect.UvSource == UvSource.Mesh)
        {
            return null;
        }

        if (subEffect.UvFrames is not { Rects.Length: > 0 } frames)
        {
            return $"UV source {subEffect.UvSource} has no UV rect";
        }

        if (frames.Rects.Any(rect => !IsFinite(rect.Position) || !IsFinite(rect.Size)))
        {
            return "a UV rect is not a number";
        }

        return FindFrameTimeProblem("UV frame time", frames.FrameTime, frames.Rects.Length);
    }

    private static string? FindFrameTimeProblem(string name, float frameTime, int frameCount)
    {
        if (!float.IsFinite(frameTime) || frameTime < 0 || (frameCount > 1 && frameTime == 0))
        {
            return $"{name} {frameTime} is not more than 0 seconds";
        }

        return null;
    }

    private static string? FindRotationProblem(RotationLoop? rotation)
    {
        if (rotation == null)
        {
            return null;
        }

        if (!IsFinite(rotation.Axis) || ToVector3(rotation.Axis) == Vector3.Zero)
        {
            return "axis is not a direction";
        }

        return float.IsFinite(rotation.Speed) ? null : "speed is not a number";
    }

    private async Task<ParticleEffectDefinition?> LoadParticleEffect(string name)
    {
        var path = ParticleEffectFile.ContentPath(name);

        if (await ReadFile(path, "particle effect", ParticleEffectFile.Read) is not { } file)
        {
            return null;
        }

        var systems = new List<ParticleSystemDefinition>();

        for (var i = 0; i < file.Systems.Length; i++)
        {
            var system = file.Systems[i];
            var problem = FindProblem(system);
            var modelEffect = problem == null && system.ModelEffect != null
                ? await ReadModelEffect(system.ModelEffect)
                : null;

            if (problem == null && system.ModelEffect != null && modelEffect == null)
            {
                problem = $"model effect '{system.ModelEffect}' did not load";
            }

            if (problem != null)
            {
                Log.Warning($"particle effect '{path}' system {i} rejected: {problem}");

                continue;
            }

            systems.Add(CreateSystem(system, modelEffect));
        }

        var strips = new List<StripDefinition>();
        var fileStrips = file.Strips ?? [];

        for (var i = 0; i < fileStrips.Length; i++)
        {
            var problem = FindProblem(fileStrips[i]);

            if (problem != null)
            {
                Log.Warning($"particle effect '{path}' strip {i} rejected: {problem}");

                continue;
            }

            strips.Add(CreateStrip(fileStrips[i]));
        }

        return new ParticleEffectDefinition(systems, strips);
    }

    private string? FindProblem(Strip? strip)
    {
        if (strip == null)
        {
            return "it is null";
        }

        if (strip.MaxSamples < 1)
        {
            return $"maximum samples {strip.MaxSamples} is not 1 or more";
        }

        if (!IsZeroOrMoreSeconds(strip.Interval) || !float.IsFinite(strip.Life) || strip.Life <= 0)
        {
            return $"interval {strip.Interval} is not 0 or more seconds or life {strip.Life} is not more than 0 "
                   + "seconds";
        }

        return IsContent(strip.Texture) ? null : $"texture '{strip.Texture}' is not in the content";
    }

    private static StripDefinition CreateStrip(Strip strip)
    {
        return new StripDefinition(
            new DrawKey(DrawKey.StripMesh, strip.Texture, strip.Blend, Billboard: false,
                BaseMaterial3D.TextureFilterEnum.Linear),
            strip.StartDummy,
            strip.EndDummy,
            strip.MaxSamples,
            strip.Interval,
            strip.Life,
            Color.Color8(strip.Color.R, strip.Color.G, strip.Color.B, strip.Color.A));
    }

    private string? FindProblem(ParticleSystem? system)
    {
        if (system == null)
        {
            return "it is null";
        }

        if (system.ParticleCount is < 1 or > MaxParticleCount)
        {
            return $"particle count {system.ParticleCount} is not 1 to {MaxParticleCount}";
        }

        if (system.Spawn.Kind == SpawnKind.Single && system.ParticleCount != 1)
        {
            return $"a single spawn has particle count {system.ParticleCount}, not 1";
        }

        if (!IsFinite(system.Offset))
        {
            return "offset is not a number";
        }

        if (!IsZeroOrMoreSeconds(system.Delay) || !IsZeroOrMoreSeconds(system.PlayTime))
        {
            return $"delay {system.Delay} or play time {system.PlayTime} is not 0 or more seconds";
        }

        if (system.AlignToVelocity && system.Billboard)
        {
            return "it aligns to its velocity and is a billboard";
        }

        if (system.BindsToDummy && (system.ModelEffect == null || system.Billboard || system.AlignToVelocity))
        {
            return "it binds to the dummy but shows no model effect, is a billboard or aligns to its velocity";
        }

        if (system.HasModelDirection && (system.ModelEffect == null || system.Billboard || system.BindsToDummy))
        {
            return "it has a model direction but shows no model effect, is a billboard or binds to the dummy";
        }

        if (system.BindsAtSpawn && (system.ModelEffect != null || system.Billboard || system.AlignToVelocity))
        {
            return "it binds at spawn but shows a model effect, is a billboard or aligns to its velocity";
        }

        if (system.Origin.Kind == OriginKind.Segment && system.Spawn.Kind != SpawnKind.Continuous)
        {
            return "a segment origin has no continuous spawn";
        }

        if (system.End?.Kind == EndKind.PathEnd && system.Path == null)
        {
            return "it ends at the end of its path but has no path";
        }

        return FindMeshOrModelEffectProblem(system)
               ?? FindSpawnProblem(system.Spawn)
               ?? FindOriginProblem(system.Origin)
               ?? FindVelocityProblem(system)
               ?? FindMotionProblem(system.Motion)
               ?? FindPathProblem(system.Path)
               ?? FindEndProblem(system.End)
               ?? FindLifetimeProblem(system.Lifetime)
               ?? FindOverLifeProblem(system.OverLife);
    }

    private string? FindMeshOrModelEffectProblem(ParticleSystem system)
    {
        if (system.Decal && (system.Mesh != null || system.ModelEffect != null))
        {
            return "it is a decal and has a mesh or a model effect";
        }

        if (system.Decal && system.Blend is not (BlendClass.Normal or BlendClass.Premultiplied or BlendClass.Additive))
        {
            return $"it is a decal with the blend class {system.Blend}, which a Godot decal does not draw";
        }

        if (system.ModelEffect != null)
        {
            return system.Mesh != null || system.Texture != null || system.Blend != null
                   || system.TextureFilter != null
                ? "it has a model effect and a mesh, texture, blend class or texture filter"
                : null;
        }

        if (system.EndsWithModelEffect)
        {
            return "it ends with its model effect but has none";
        }

        if (!system.Decal && (system.Mesh == null || BuiltInMesh.Shapes.Contains(system.Mesh)
                                                  || (!EffectMesh.Contains(system.Mesh) && !IsContent(system.Mesh))))
        {
            return $"mesh '{system.Mesh}' is not a flat mesh the client makes or an effect mesh in the content";
        }

        if (!IsContent(system.Texture))
        {
            return $"texture '{system.Texture}' is not in the content";
        }

        return system.Blend == null || system.TextureFilter == null ? "it has no blend class or texture filter" : null;
    }

    private static string? FindSpawnProblem(ParticleSpawn spawn)
    {
        return IsZeroOrMoreSeconds(spawn.Interval) && IsZeroOrMoreSeconds(spawn.Duration)
            ? null
            : $"spawn interval {spawn.Interval} or duration {spawn.Duration} is not 0 or more seconds";
    }

    private static string? FindOriginProblem(ParticleOrigin origin)
    {
        if (origin.Kind == OriginKind.Ring)
        {
            return float.IsFinite(origin.Radius) && origin.Radius >= 0
                ? null
                : $"the ring radius {origin.Radius} is not 0 or more metres";
        }

        if (origin.Kind is not (OriginKind.Box or OriginKind.BoxTop))
        {
            return null;
        }

        return origin.Size is { } size && IsFinite(size) && size is { X: >= 0, Y: >= 0, Z: >= 0 }
            ? null
            : "the box size is not 0 or more metres";
    }

    private static string? FindVelocityProblem(ParticleSystem system)
    {
        if (system.Velocity is not { } velocity)
        {
            return null;
        }

        if (system.Motion.Kind == MotionKind.None)
        {
            return "it has a velocity and no motion";
        }

        if (!float.IsFinite(velocity.Speed) || velocity.Speed < 0)
        {
            return $"the velocity speed {velocity.Speed} is not a number of 0 or more";
        }

        if (velocity.Kind != VelocityKind.TowardCenter && !(velocity.Direction is { } direction && IsFinite(direction)))
        {
            return "the velocity direction is not a number";
        }

        return velocity.Kind == VelocityKind.RandomRange && velocity.RangeDivisor < 1
            ? $"the velocity range divisor {velocity.RangeDivisor} is not 1 or more"
            : null;
    }

    private static string? FindMotionProblem(ParticleMotion motion)
    {
        if (motion.Jitter is { } jitter && !IsFinite(jitter))
        {
            return "the jitter is not a number";
        }

        if (!float.IsFinite(motion.OrbitSpeed))
        {
            return "the orbit speed is not a number";
        }

        if (motion.Kind != MotionKind.Ballistic)
        {
            return null;
        }

        return motion.Acceleration is { } acceleration && IsFinite(acceleration)
            ? null
            : "the ballistic acceleration is not a number";
    }

    private static string? FindPathProblem(ParticlePath? path)
    {
        if (path == null)
        {
            return null;
        }

        if (!float.IsFinite(path.Speed) || path.Speed < 0)
        {
            return $"the path speed {path.Speed} is not a number of 0 or more";
        }

        return path.Points is { Length: >= 2 } points && points.All(IsFinite)
            ? null
            : "the path has less than 2 points or a point that is not a number";
    }

    private static string? FindEndProblem(ParticleEnd? end)
    {
        return end == null || (float.IsFinite(end.Distance) && end.Distance >= 0)
            ? null
            : $"the end distance {end.Distance} is not 0 or more metres";
    }

    private static string? FindLifetimeProblem(ParticleLifetime? lifetime)
    {
        if (lifetime == null)
        {
            return null;
        }

        return float.IsFinite(lifetime.Life) && lifetime.Life > 0 && lifetime.RangeDivisor >= 1
            ? null
            : $"life {lifetime.Life} is not more than 0 seconds or range divisor {lifetime.RangeDivisor} is not 1 "
              + "or more";
    }

    private static string? FindOverLifeProblem(ParticleKeyframe[] overLife)
    {
        if (overLife.Length == 0)
        {
            return "it has no over-life keys";
        }

        for (var i = 0; i < overLife.Length; i++)
        {
            if (overLife[i] is not { } key || !float.IsFinite(key.Size) || !IsFinite(key.Angle))
            {
                return $"over-life key {i} is null or has a size or angle that is not a number";
            }
        }

        return null;
    }

    private static bool IsZeroOrMoreSeconds(float seconds)
    {
        return float.IsFinite(seconds) && seconds >= 0;
    }

    private static ParticleSystemDefinition CreateSystem(ParticleSystem system, ModelEffectDefinition? modelEffect)
    {
        var overLife = system.OverLife.Select(key => new ParticleKey(key.Size,
            Color.Color8(key.Color.R, key.Color.G, key.Color.B, key.Color.A),
            ToVector3(key.Angle) * DegreesToRadians)).ToArray();
        var look = modelEffect != null
            ? new ParticleSystemDefinition(modelEffect, system.Billboard, overLife)
            : new ParticleSystemDefinition(new DrawKey(system.Decal ? DrawKey.DecalMesh : system.Mesh!,
                system.Texture!, system.Blend!.Value,
                system.Billboard, system.TextureFilter == TextureFilter.Nearest
                    ? BaseMaterial3D.TextureFilterEnum.Nearest
                    : BaseMaterial3D.TextureFilterEnum.Linear), overLife);

        return look with
        {
            ParticleCount = system.ParticleCount,
            Offset = ToVector3(system.Offset),
            Delay = system.Delay,
            PlayTime = system.PlayTime,
            EndsWithModelEffect = system.EndsWithModelEffect,
            StopBehavior = system.StopBehavior,
            HitEffect = system.HitEffect,
            AlignToVelocity = system.AlignToVelocity,
            BindsToDummy = system.BindsToDummy,
            HasModelDirection = system.HasModelDirection,
            BindsAtSpawn = system.BindsAtSpawn,
            SpawnKind = system.Spawn.Kind,
            SpawnInterval = system.Spawn.Interval,
            SpawnDuration = system.Spawn.Duration,
            SpawnAtStart = system.Spawn.SpawnAtStart,
            OriginKind = system.Origin.Kind,
            BoxSize = system.Origin.Size is { } size ? ToVector3(size) : Vector3.Zero,
            RingRadius = system.Origin.Radius,
            VelocityKind = system.Velocity?.Kind,
            Speed = system.Velocity?.Speed ?? 0,
            Direction = system.Velocity?.Direction is { } direction ? ToVector3(direction) : Vector3.Zero,
            RandomSigns = system.Velocity?.RandomSigns ?? false,
            VelocityRangeDivisor = Math.Max(system.Velocity?.RangeDivisor ?? 1, 1),
            MotionKind = system.Motion.Kind,
            Acceleration = system.Motion.Acceleration is { } acceleration ? ToVector3(acceleration) : Vector3.Zero,
            Jitter = system.Motion.Jitter is { } jitter ? ToVector3(jitter) : null,
            OrbitSpeed = system.Motion.OrbitSpeed * DegreesToRadians,
            PathPoints = system.Path?.Points.Select(ToVector3).ToArray() ?? [],
            PathSpeed = system.Path?.Speed ?? 0,
            EndKind = system.End?.Kind,
            EndDistance = system.End?.Distance ?? 0,
            Life = system.Lifetime?.Life ?? 0,
            RangeDivisor = system.Lifetime?.RangeDivisor ?? 1,
            LifeLoops = system.Lifetime?.Loops ?? false,
        };
    }

    private bool IsContent(string? path)
    {
        try
        {
            return !string.IsNullOrEmpty(path) && contentSource.Exists(path);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool IsFinite(Float3 value)
    {
        return float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
    }

    private static bool IsFinite(Float2 value)
    {
        return float.IsFinite(value.X) && float.IsFinite(value.Y);
    }

    private static SubEffectDefinition CreateSubEffect(SubEffect subEffect)
    {
        var segments = BuiltInMesh.Shapes.Contains(subEffect.Mesh) ? subEffect.Segments!.Value : 0;
        var textures = subEffect.TextureFrames?.Textures ?? new[] { subEffect.Texture };
        var drawKeys = textures.Select(texture => new DrawKey(subEffect.Mesh, texture, subEffect.Blend,
            subEffect.Billboard, ModelEffectFilter, subEffect.Alpha, segments)).ToArray();
        var keys = subEffect.Keyframes.Select(keyframe => new SubEffectKey(
            keyframe.Time,
            ToVector3(keyframe.Scale),
            ToVector3(keyframe.Angle) * DegreesToRadians,
            ToVector3(keyframe.Position),
            Color.Color8(keyframe.Color.R, keyframe.Color.G, keyframe.Color.B, keyframe.Color.A),
            keyframe.Shape is { } shape
                ? new Vector3(shape.TopRadius, shape.BottomRadius, shape.Height)
                : Vector3.Zero)).ToArray();

        return new SubEffectDefinition(drawKeys, keys)
        {
            TextureFrameTime = subEffect.TextureFrames?.FrameTime ?? 0f,
            UvSource = subEffect.UvSource,
            UvRects = subEffect.UvFrames?.Rects
                .Select(rect => new Rect2(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y))
                .ToArray() ?? [],
            UvFrameTime = subEffect.UvFrames?.FrameTime ?? 0f,
            RotationLoop = CreateRotationLoop(subEffect.RotationLoop),
            RotatesToBoard = subEffect.RotateToBoard,
        };
    }

    private static AxisRotation? CreateRotationLoop(RotationLoop? rotation)
    {
        return rotation == null
            ? null
            : new AxisRotation(ToVector3(rotation.Axis).Normalized(), rotation.Speed * DegreesToRadians);
    }

    private static Vector3 ToVector3(Float3 value)
    {
        return new Vector3(value.X, value.Y, value.Z);
    }
}
