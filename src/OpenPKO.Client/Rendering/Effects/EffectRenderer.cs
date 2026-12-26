using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BitOperations = System.Numerics.BitOperations;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Rendering.Lights;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Logging;

namespace OpenPKO.Client.Rendering.Effects;

public partial class EffectRenderer : Node3D
{
    private const int WorkerCount = 2;

    // TODO: Find the height that the original shade covers on steep ground. 2 m is a chosen value.
    private const float DecalHeight = 2;

    private const float EffectLightColorScale = 1;

    private const int ShadersPerFrame = 8;

    private static readonly Vector2I ShaderViewSize = new Vector2I(16, 16);

    private readonly List<BatchView> _views = [];

    private readonly List<StripView> _stripViews = [];

    private readonly Dictionary<DrawKey, StripLook> _stripLooks = [];

    private readonly Dictionary<MeshKey, Task<LoadedMesh?>> _meshes = [];

    private readonly HashSet<string> _missingHitEffects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<int> _missingEffectIds = [];

    private readonly HashSet<int> _missingProjectileIds = [];

    private readonly HashSet<int> _missingProjectileGroupIds = [];

    private readonly Dictionary<int, TaskCompletionSource> _impactWaits = [];

    private readonly List<Decal> _decalViews = [];

    private readonly List<EffectLight> _lights = [];

    private readonly HashSet<int> _missingLightIds = [];

    private TextureCache _textures = null!;

    private ModelFactory _models = null!;

    private EffectLibrary _library = null!;

    private TableReader _tables = null!;

    private Task? _shaderWarmUp;

    public EffectManager Manager { get; } = new EffectManager(workerCount: WorkerCount);

    public TimeSpan SimulationTime { get; private set; }

    public TimeSpan ProcessTime { get; private set; }

    public int DrawCount { get; private set; }

    public void Setup(TextureCache textures, ModelFactory models, EffectLibrary library, TableReader tables)
    {
        _textures = textures;
        _models = models;
        _library = library;
        _tables = tables;
    }

    public async Task<EffectEntry?> FindEntry(int effectId)
    {
        var table = await _tables.ReadEffects();

        if (table.TryGetById(effectId, out var entry))
        {
            return entry;
        }

        if (_missingEffectIds.Add(effectId))
        {
            Log.Warning($"effect {effectId} is not in the effect table, it does not play");
        }

        return null;
    }

    public async Task WarmModelCache(int effectId, CancellationToken cancellationToken)
    {
        if (await FindEntry(effectId) is not { } entry || await ReadEffect(entry) is not { } effect)
        {
            return;
        }

        await Task.WhenAll(effect.Systems
            .SelectMany(ListDrawKeys)
            .Where(key => !key.IsBuiltInMesh && !key.IsStrip && !key.IsDecal)
            .Select(key => key.Mesh)
            .Distinct()
            .Select(contentPath => _models.WarmCache(contentPath, cancellationToken)));
    }

    public Task WarmShaders(CancellationToken cancellationToken)
    {
        _shaderWarmUp ??= CompileShaders();

        return _shaderWarmUp.WaitAsync(cancellationToken);
    }

    public async Task<int?> Start(int effectId, Transform3D emitter, bool? loops = null, float? yaw = null)
    {
        if (await FindEntry(effectId) is not { } entry || await ReadEffect(entry) is not { } effect)
        {
            return null;
        }

        var id = Manager.Start(effect, emitter, loops ?? entry.Loops, yaw, entry.RepeatsUntilPlayTime);

        StartLight(id, entry.LightId);

        return id;
    }

    public async Task<int?> Start(EffectEntry entry, IFollowedObject followed, FollowMode follow, uint dummyId,
        bool loops, Vector3? scale = null, float? alpha = null, Basis? direction = null)
    {
        if (await ReadEffect(entry) is not { } effect)
        {
            return null;
        }

        Manager.GlobalToLocal = GlobalTransform.AffineInverse();

        var id = Manager.Start(effect, followed, follow, dummyId, loops, scale, alpha, direction: direction,
            repeatsUntilPlayTime: entry.RepeatsUntilPlayTime);

        StartLight(id, entry.LightId);

        return id;
    }

    public async Task<int?> StartProjectile(int projectileId, Vector3 start, Vector3 target,
        IFollowedObject? followedTarget, float? speed = null, float? distance = null)
    {
        return await ReadProjectile(projectileId) is { } projectile
            ? StartInTree(() => Manager.Start(projectile, ToLocal(start), ToLocal(target), followedTarget, speed,
                distance))
            : null;
    }

    public async Task<int?> StartProjectileGroup(int groupId, Vector3 start, Vector3 target,
        IFollowedObject? followedTarget, float? speed = null, float? distance = null,
        float fanAngle = ProjectilePlayback.DefaultFanAngle)
    {
        var groups = await _tables.ReadProjectileGroups();

        if (!groups.TryGetById(groupId, out var group))
        {
            if (_missingProjectileGroupIds.Add(groupId))
            {
                Log.Warning($"projectile group {groupId} is not in the projectile group table, it does not play");
            }

            return null;
        }

        var members = new List<ProjectileDefinition>();

        foreach (var member in group.Members)
        {
            if (await ReadProjectile(member.ProjectileId) is not { } projectile)
            {
                return null;
            }

            members.AddRange(Enumerable.Repeat(projectile, member.Count));
        }

        return StartInTree(() => Manager.Start(members, group.Emission, ToLocal(start), ToLocal(target),
            followedTarget, speed, distance, fanAngle));
    }

    public void ShowDamageNumber(string texture, int? amount, Vector3 position, TimeSpan delay)
    {
        StartInTree(() => Manager.StartDamageNumber(texture, amount, ToLocal(position), (float)delay.TotalSeconds));
    }

    private int? StartInTree(Func<int> start)
    {
        if (!IsInsideTree())
        {
            return null;
        }

        Manager.GlobalToLocal = GlobalTransform.AffineInverse();

        return start();
    }

    public Task WaitForImpact(int id)
    {
        var wait = new TaskCompletionSource();

        _impactWaits[id] = wait;

        return wait.Task;
    }

    public override void _Ready()
    {
        Name = nameof(EffectRenderer);
    }

    public override void _ExitTree()
    {
        Manager.Dispose();
    }

    public override void _Process(double delta)
    {
        var processStarted = Stopwatch.GetTimestamp();

        for (var i = 0; i < _views.Count; i++)
        {
            _views[i].Prepare(Manager.Batches[i]);
        }

        if (GetViewport().GetCamera3D() is { } camera)
        {
            Manager.Camera = GlobalBasis.Inverse() * camera.GlobalBasis;
        }

        Manager.GlobalToLocal = GlobalTransform.AffineInverse();

        foreach (var id in Manager.Ended)
        {
            EndImpactWait(id);
        }

        var started = Stopwatch.GetTimestamp();

        Manager.Step((float)delta);

        SimulationTime = Stopwatch.GetElapsedTime(started);

        foreach (var id in Manager.Impacts)
        {
            EndImpactWait(id);
        }

        foreach (var hit in Manager.Hits)
        {
            StartHitEffect(hit);
        }

        var batches = Manager.Batches;

        while (_views.Count < batches.Count)
        {
            _views.Add(CreateView(batches[_views.Count].Key));
        }

        var drawCount = 0;

        for (var i = 0; i < batches.Count; i++)
        {
            if (_views[i].Show(batches[i]))
            {
                drawCount++;
            }
        }

        var strips = Manager.Strips;

        while (_stripViews.Count < strips.Count)
        {
            _stripViews.Add(CreateStripView());
        }

        for (var i = 0; i < _stripViews.Count; i++)
        {
            if (i < strips.Count && FindStripMaterial(strips[i].Definition.Key) is { } material)
            {
                _stripViews[i].Show(strips[i], material);
                drawCount++;
            }
            else
            {
                _stripViews[i].Hide();
            }
        }

        DrawCount = drawCount + ShowDecals();
        MoveLights();

        ProcessTime = Stopwatch.GetElapsedTime(processStarted);
    }

    private int ShowDecals()
    {
        var decals = Manager.Decals;

        while (_decalViews.Count < decals.Count)
        {
            var view = new Decal { CullMask = RenderLayers.DecalTargets };

            AddChild(view);
            _decalViews.Add(view);
        }

        var shownCount = 0;

        for (var i = 0; i < _decalViews.Count; i++)
        {
            var view = _decalViews[i];

            if (i < decals.Count && _textures.Read(decals[i].Key.Texture) is
                    { IsCompletedSuccessfully: true, Result: { } texture })
            {
                var decal = decals[i];
                var isAdditive = decal.Key.Blend == BlendClass.Additive;

                view.Position = decal.Position;
                view.Size = new Vector3(decal.Size, DecalHeight, decal.Size);
                view.Modulate = decal.Color;
                view.TextureAlbedo = texture;
                view.TextureEmission = isAdditive ? texture : null;
                view.AlbedoMix = isAdditive ? 0 : 1;
                view.Visible = true;
                shownCount++;
            }
            else
            {
                view.Visible = false;
            }
        }

        return shownCount;
    }

    private async void StartLight(int effectId, int lightId)
    {
        if (lightId <= 0)
        {
            return;
        }

        var sceneObjects = await _tables.ReadSceneObjects();

        if (!IsInsideTree() || !Manager.TryGetEmitter(effectId, out var emitter))
        {
            return;
        }

        if (!sceneObjects.TryGetById(lightId, out var entry) || entry is not PointLightEntry pointLight)
        {
            if (_missingLightIds.Add(lightId))
            {
                Log.Warning($"effect light {lightId} is not a point light of the scene object table, it does not show");
            }

            return;
        }

        var light = SceneLight.Create(pointLight, EffectLightColorScale);

        light.Position = OnGround(emitter.Origin);
        AddChild(light);
        _lights.Add(new EffectLight(effectId, light));
    }

    private Vector3 OnGround(Vector3 position)
    {
        position.Y = Manager.Terrain?.GroundHeightAt(position.X, position.Z) ?? position.Y;

        return position;
    }

    private void MoveLights()
    {
        for (var i = _lights.Count - 1; i >= 0; i--)
        {
            if (Manager.TryGetEmitter(_lights[i].EffectId, out var emitter))
            {
                _lights[i].Light.Position = OnGround(emitter.Origin);
            }
            else
            {
                _lights[i].Light.QueueFree();
                _lights.RemoveAt(i);
            }
        }
    }

    private record EffectLight(int EffectId, SceneLight Light);

    private StripView CreateStripView()
    {
        var mesh = new ImmediateMesh();

        AddChild(new MeshInstance3D
        {
            Mesh = mesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Layers = RenderLayers.Effects
        });

        return new StripView(mesh);
    }

    private ShaderMaterial? FindStripMaterial(DrawKey key)
    {
        if (!_stripLooks.TryGetValue(key, out var look))
        {
            look = new StripLook(key, _textures.Read(key.Texture));
            _stripLooks[key] = look;
        }

        return look.FindMaterial();
    }

    private async Task<ParticleEffectDefinition?> ReadEffect(EffectEntry entry)
    {
        var effect = await _library.ReadParticleEffect(entry.ParticleEffect);

        if (!IsInsideTree())
        {
            return null;
        }

        if (effect == null && _missingEffectIds.Add(entry.Id))
        {
            Log.Warning($"effect {entry.Id} '{entry.ParticleEffect}' did not load, it does not play");
        }

        return effect;
    }

    private async Task CompileShaders()
    {
        try
        {
            var started = Stopwatch.GetTimestamp();
            var effects = await Task.WhenAll(_library.ListParticleEffects().Select(_library.ReadParticleEffect));
            var shaders = effects
                .OfType<ParticleEffectDefinition>()
                .SelectMany(effect => effect.Systems.SelectMany(ListDrawKeys)
                    .Concat(effect.Strips.Select(strip => strip.Key)))
                .Append(EffectManager.DamageNumberKey(""))
                .Where(key => !key.IsDecal)
                .Distinct()
                .SelectMany(EffectMaterial.ShaderList)
                .Distinct()
                .ToList();
            var listed = Stopwatch.GetElapsedTime(started);

            await DrawShaders(shaders);

            Log.Info($"compiled {shaders.Count} effect shaders of {effects.Length} effects: list "
                     + $"{listed.TotalMilliseconds:0} ms, "
                     + $"total {Stopwatch.GetElapsedTime(started).TotalMilliseconds:0} ms");
        }
        catch (Exception exception)
        {
            Log.Warning("the effect shader warm-up stopped", exception);
        }
    }

    private async Task DrawShaders(IReadOnlyList<Shader> shaders)
    {
        var view = new SubViewport
        {
            Size = ShaderViewSize,
            OwnWorld3D = true,
            TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };
        var quad = new QuadMesh();

        view.AddChild(new Camera3D { Current = true, Position = Vector3.Back });
        AddChild(view);

        try
        {
            foreach (var batch in shaders.Chunk(ShadersPerFrame))
            {
                var instances = batch.Select(shader => new MeshInstance3D
                {
                    Mesh = quad,
                    MaterialOverride = new ShaderMaterial { Shader = shader },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                }).ToList();

                instances.ForEach(instance => view.AddChild(instance));

                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

                instances.ForEach(instance => instance.QueueFree());
            }
        }
        finally
        {
            view.QueueFree();
        }
    }

    private static IEnumerable<DrawKey> ListDrawKeys(ParticleSystemDefinition system)
    {
        return system.ModelEffect is { } modelEffect
            ? modelEffect.SubEffects.SelectMany(subEffect => subEffect.DrawKeys)
            : [system.DrawKey!.Value];
    }

    private async Task<ProjectileDefinition?> ReadProjectile(int projectileId)
    {
        var table = await _tables.ReadProjectiles();

        if (!table.TryGetById(projectileId, out var entry))
        {
            if (_missingProjectileIds.Add(projectileId))
            {
                Log.Warning($"projectile {projectileId} is not in the projectile table, it does not play");
            }

            return null;
        }

        var modelEffects = new List<ModelEffectDefinition>();
        var particleEffects = new List<ParticleEffectDefinition>();

        foreach (var name in entry.ModelEffects)
        {
            if (await _library.ReadModelEffect(name) is { } modelEffect)
            {
                modelEffects.Add(modelEffect);
            }
        }

        foreach (var name in entry.ParticleEffects)
        {
            if (await _library.ReadParticleEffect(name) is { } particleEffect)
            {
                particleEffects.Add(particleEffect);
            }
        }

        var result = entry.ResultParticleEffect is { } resultName
            ? await _library.ReadParticleEffect(resultName)
            : null;

        if (modelEffects.Count < entry.ModelEffects.Length || particleEffects.Count < entry.ParticleEffects.Length
                                                           || (entry.ResultParticleEffect != null && result == null))
        {
            if (_missingProjectileIds.Add(projectileId))
            {
                Log.Warning($"projectile {projectileId} has an effect that did not load, it does not play");
            }

            return null;
        }

        return new ProjectileDefinition(entry.Motion, entry.Speed, modelEffects, particleEffects, result);
    }

    private void EndImpactWait(int id)
    {
        if (_impactWaits.Remove(id, out var wait))
        {
            wait.SetResult();
        }
    }

    private async void StartHitEffect(HitEffectEvent hit)
    {
        var effect = await _library.ReadParticleEffect(hit.Name);

        if (!IsInsideTree())
        {
            return;
        }

        if (effect == null)
        {
            if (_missingHitEffects.Add(hit.Name))
            {
                Log.Warning($"hit effect '{hit.Name}' did not load, it does not play");
            }

            return;
        }

        Manager.Start(effect, new Transform3D(Basis.Identity, hit.Point), loops: false);
    }

    private BatchView CreateView(DrawKey key)
    {
        var meshKey = new MeshKey(key.Mesh, key.Segments);

        if (!_meshes.TryGetValue(meshKey, out var mesh))
        {
            mesh = key.IsBuiltInMesh
                ? Task.FromResult<LoadedMesh?>(new LoadedMesh(EffectMesh.Create(key.Mesh, key.Segments),
                    EffectMesh.BoundsOf(key.Mesh)))
                : ReadEffectMesh(key.Mesh);
            _meshes[meshKey] = mesh;
        }

        var multiMesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            UseCustomData = true
        };
        var instance = new MultiMeshInstance3D
        {
            Multimesh = multiMesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Layers = RenderLayers.Effects
        };

        AddChild(instance);

        return new BatchView(key, multiMesh, instance, _textures.Read(key.Texture), mesh);
    }

    private async Task<LoadedMesh?> ReadEffectMesh(string contentPath)
    {
        await _models.Import(contentPath, ImportLevel.Needed, CancellationToken.None);

        if (_models.Instantiate(contentPath) is not { } model)
        {
            return null;
        }

        var mesh = EffectMesh.Create(model, contentPath);

        model.Free();

        return mesh;
    }

    private record MeshKey(string Name, int Segments);

    private class StripView(ImmediateMesh mesh)
    {
        private bool _isShown;

        public void Show(StripPlayback strip, ShaderMaterial material)
        {
            var samples = strip.Samples;

            mesh.ClearSurfaces();
            mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip, material);

            for (var i = 0; i < samples.Length; i++)
            {
                mesh.SurfaceSetColor(samples[i].Color);
                mesh.SurfaceSetUV(new Vector2(i, 1));
                mesh.SurfaceAddVertex(samples[i].Start);
                mesh.SurfaceSetColor(samples[i].Color);
                mesh.SurfaceSetUV(new Vector2(i, 0));
                mesh.SurfaceAddVertex(samples[i].End);
            }

            mesh.SurfaceEnd();
            _isShown = true;
        }

        public void Hide()
        {
            if (!_isShown)
            {
                return;
            }

            mesh.ClearSurfaces();
            _isShown = false;
        }
    }

    private class StripLook(DrawKey key, Task<Texture2D?> texture)
    {
        private ShaderMaterial? _material;

        private bool _isBroken;

        public ShaderMaterial? FindMaterial()
        {
            if (_material != null || _isBroken || !texture.IsCompleted)
            {
                return _material;
            }

            if (texture is not { IsCompletedSuccessfully: true, Result: { } loadedTexture })
            {
                Log.Warning($"effect texture '{key.Texture}' did not load, its strips do not draw");
                _isBroken = true;

                return null;
            }

            _material = EffectMaterial.Create(key, loadedTexture);

            return _material;
        }
    }

    private class BatchView(DrawKey key, MultiMesh multiMesh, MultiMeshInstance3D instance,
        Task<Texture2D?> texture, Task<LoadedMesh?> mesh)
    {
        private readonly Rid _multiMesh = multiMesh.GetRid();

        private bool _isReady;

        private bool _isBroken;

        private int _instanceCount;

        private int _shownCount;

        public bool Show(EffectBatch batch)
        {
            if (batch.Count == 0 || !_isReady)
            {
                Hide();

                return false;
            }

            if (batch.Count > _instanceCount || batch.Count <= _instanceCount / 4)
            {
                _instanceCount = Math.Min((int)BitOperations.RoundUpToPowerOf2((uint)batch.Count), batch.Capacity);
                multiMesh.InstanceCount = _instanceCount;
            }

            RenderingServer.MultimeshSetBuffer(_multiMesh, batch.SliceInstances(_instanceCount));
            multiMesh.VisibleInstanceCount = batch.Count;
            multiMesh.CustomAabb = batch.Bounds;
            _shownCount = batch.Count;

            return true;
        }

        private void Hide()
        {
            if (_shownCount == 0)
            {
                return;
            }

            multiMesh.VisibleInstanceCount = 0;
            _shownCount = 0;
        }

        public void Prepare(EffectBatch batch)
        {
            if (_isReady || _isBroken || !texture.IsCompleted || !mesh.IsCompleted)
            {
                return;
            }

            if (texture is not { IsCompletedSuccessfully: true, Result: { } loadedTexture })
            {
                Log.Warning($"effect texture '{key.Texture}' did not load, its batch does not draw");
                _isBroken = true;

                return;
            }

            if (mesh is not { IsCompletedSuccessfully: true, Result: { } loadedMesh })
            {
                Log.Warning($"effect mesh '{key.Mesh}' did not load, its batch does not draw");
                _isBroken = true;

                return;
            }

            batch.MeshBounds = loadedMesh.Bounds;
            batch.IsAnimated = loadedMesh.Clip != null;
            multiMesh.Mesh = loadedMesh.Mesh;
            instance.MaterialOverride = EffectMaterial.Create(key, loadedTexture, loadedMesh.Clip,
                loadedMesh.IsDoubleSided);
            _isReady = true;
        }
    }
}
