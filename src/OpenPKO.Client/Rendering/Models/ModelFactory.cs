using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Rendering.Models.Animations;
using OpenPKO.Client.Rendering.Models.Cache;
using OpenPKO.Client.Rendering.Models.Gltf;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Logging;

namespace OpenPKO.Client.Rendering.Models;

public class ModelFactory
{
    private const uint NamedSkinBindsFlag = 16;

    private const string WorkerCountSetting = "top/import/worker_count";

    private const string MainThreadBudgetSetting = "top/import/main_thread_budget_ms";

    public const string CacheLoadRequestsSetting = "top/import/cache_load_requests";

    private const string MaterialPlayersMeta = "material_players";

    private const int DefaultWorkerCount = 2;

    private const double DefaultMainThreadBudgetMilliseconds = 4;

    private const int DefaultCacheLoadRequests = 2;

    private static readonly object GltfImportLock = new object();

    private static GltfDocumentExtension[]? _extensions;

    private readonly string _contentFolder;

    private readonly ImportQueue _queue;

    private readonly ModelCache? _cache;

    private readonly SemaphoreSlim _cacheLoadRequests;

    private readonly List<Task> _cacheWrites = [];

    private readonly Dictionary<ModelKey, ImportedModel?> _models = new Dictionary<ModelKey, ImportedModel?>();

    private readonly Dictionary<ModelKey, ModelUnit> _pending = new Dictionary<ModelKey, ModelUnit>();

    private readonly Dictionary<BakeKey, RigBake?> _bakes = new Dictionary<BakeKey, RigBake?>();

    private readonly Dictionary<BakeKey, BakeUnit> _pendingBakes = new Dictionary<BakeKey, BakeUnit>();

    private readonly Dictionary<SkinPair, bool> _bindMatches = new Dictionary<SkinPair, bool>();

    public ModelFactory(string contentFolder, string? cacheRoot = null)
    {
        _contentFolder = contentFolder;
        _cache = cacheRoot == null ? null : new ModelCache(cacheRoot);
        _cacheLoadRequests = new SemaphoreSlim(Math.Max(1,
            ProjectSettings.GetSetting(CacheLoadRequestsSetting, DefaultCacheLoadRequests).AsInt32()));
        _queue = new ImportQueue(
            ProjectSettings.GetSetting(WorkerCountSetting, DefaultWorkerCount).AsInt32(),
            ProjectSettings.GetSetting(MainThreadBudgetSetting, DefaultMainThreadBudgetMilliseconds).AsDouble());

        RegisterExtensions();
    }

    public static void RegisterExtensions()
    {
        if (_extensions != null)
        {
            return;
        }

        _extensions =
        [
            new TopMaterialExtension(),
            new TopNamingExtension(),
            new TopAnimationExtension()
        ];

        foreach (var extension in _extensions)
        {
            GltfDocument.RegisterGltfDocumentExtension(extension);
        }
    }

    public static void UnregisterExtensions()
    {
        if (_extensions == null)
        {
            return;
        }

        foreach (var extension in _extensions)
        {
            GltfDocument.UnregisterGltfDocumentExtension(extension);
        }

        _extensions = null;
    }

    public Node3D? Instantiate(string contentPath)
    {
        return InstantiateModel(new ModelKey(contentPath, Autoplay: true, BakedRigPath: null));
    }

    public Node3D? InstantiateCharacter(string contentPath)
    {
        return InstantiateModel(new ModelKey(contentPath, Autoplay: false, BakedRigPath: null));
    }

    public Node3D? InstantiateBaked(string contentPath, string rigPath)
    {
        return InstantiateModel(new ModelKey(contentPath, Autoplay: false, BakedRigPath: rigPath));
    }

    public RigInstance? InstantiateRig(string contentPath)
    {
        if (_models.GetValueOrDefault(ToRigKey(contentPath)) is not { } model)
        {
            return null;
        }

        if (model.Skins.Count != 1)
        {
            Log.Error($"{contentPath} carries {model.Skins.Count} skins, a rig must carry exactly one");

            return null;
        }

        return new RigInstance(model.Scene.Instantiate<Node3D>(), model.Skins[0]);
    }

    public Node3D? InstantiateSceneObject(string contentPath)
    {
        return InstantiateModel(ToSceneObjectKey(contentPath));
    }

    public Task ImportSceneObject(string contentPath, ImportLevel level, CancellationToken cancellationToken = default)
    {
        return Import(ToSceneObjectKey(contentPath), level, cancellationToken);
    }

    public Task Import(string contentPath, ImportLevel level, CancellationToken cancellationToken)
    {
        return Import(new ModelKey(contentPath, Autoplay: true, BakedRigPath: null), level, cancellationToken);
    }

    public Task ImportCharacter(string contentPath, ImportLevel level, CancellationToken cancellationToken)
    {
        return Import(new ModelKey(contentPath, Autoplay: false, BakedRigPath: null), level, cancellationToken);
    }

    public Task ImportBaked(string contentPath, string rigPath, ImportLevel level,
        CancellationToken cancellationToken)
    {
        return Import(new ModelKey(contentPath, Autoplay: false, BakedRigPath: rigPath), level, cancellationToken);
    }

    public Task WarmCache(string contentPath, CancellationToken cancellationToken)
    {
        return WarmCache(new ModelKey(contentPath, Autoplay: true, BakedRigPath: null), cancellationToken);
    }

    public Task WarmCacheBaked(string contentPath, string rigPath, CancellationToken cancellationToken)
    {
        return WarmCache(new ModelKey(contentPath, Autoplay: false, BakedRigPath: rigPath), cancellationToken);
    }

    public Task WarmCacheSceneObject(string contentPath, CancellationToken cancellationToken)
    {
        return WarmCache(ToSceneObjectKey(contentPath), cancellationToken);
    }

    public void RemoveSceneObjectsExcept(IReadOnlySet<string> contentPaths)
    {
        foreach (var key in _models.Keys.Where(key => key.IsSceneObject && !contentPaths.Contains(key.ContentPath))
                     .ToList())
        {
            _models.Remove(key, out var model);
            model?.MaterialHost?.QueueFree();
        }
    }

    public async Task ImportWornPart(RigEntry rigEntry, string contentPath, ImportLevel level,
        CancellationToken cancellationToken)
    {
        var key = new ModelKey(contentPath, Autoplay: false, BakedRigPath: rigEntry.SkeletonPath);
        var rigBake = BakeRig(rigEntry, level, cancellationToken);

        await Task.WhenAll(rigBake, Import(key, level, cancellationToken));

        if (await rigBake is not { } bake || _models.GetValueOrDefault(key) is not { } model)
        {
            return;
        }

        await Task.WhenAll(model.Skins
            .Where(skin => !HasSameBinds(skin, bake.Skin))
            .Select(skin => Bake(ToSkinKey(rigEntry.SkeletonPath, skin), rigEntry, level, cancellationToken)));
    }

    public TimeSpan MainThreadTime => Stopwatch.GetElapsedTime(0, _queue.MainThreadTicks);

    public string? CacheFolder => _cache?.Folder;

    public Task WaitForCacheWrites()
    {
        return Task.WhenAll(_cacheWrites.ToList());
    }

    public void RunInMainThreadBudget(Action action, CancellationToken cancellationToken)
    {
        _queue.AddMainThreadWork(new ActionUnit(action), cancellationToken);
    }

    public RigBake? FindRigBake(RigEntry rigEntry, Skin? skin = null)
    {
        var rigBake = _bakes.GetValueOrDefault(new BakeKey(rigEntry.SkeletonPath, null));

        return skin == null || rigBake == null || HasSameBinds(skin, rigBake.Skin)
            ? rigBake
            : _bakes.GetValueOrDefault(ToSkinKey(rigEntry.SkeletonPath, skin));
    }

    public Task<RigBake?> BakeRig(RigEntry rigEntry, ImportLevel level, CancellationToken cancellationToken)
    {
        return Bake(new BakeKey(rigEntry.SkeletonPath, null), rigEntry, level, cancellationToken);
    }

    public RigBake? FindModelBake(string contentPath)
    {
        return _bakes.GetValueOrDefault(new BakeKey(contentPath, null));
    }

    public Task<RigBake?> BakeModel(RigEntry rigEntry, string contentPath, ImportLevel level,
        CancellationToken cancellationToken)
    {
        return Bake(new BakeKey(contentPath, null), rigEntry, level, cancellationToken);
    }

    private bool HasSameBinds(Skin partSkin, Skin rigSkin)
    {
        var pair = new SkinPair(partSkin, rigSkin);

        if (!_bindMatches.TryGetValue(pair, out var matches))
        {
            matches = CompareBinds(partSkin, rigSkin);
            _bindMatches[pair] = matches;
        }

        return matches;
    }

    private static bool CompareBinds(Skin partSkin, Skin rigSkin)
    {
        if (partSkin.GetBindCount() != rigSkin.GetBindCount())
        {
            return false;
        }

        for (var bind = 0; bind < rigSkin.GetBindCount(); bind++)
        {
            if (partSkin.GetBindName(bind) != rigSkin.GetBindName(bind)
                || !partSkin.GetBindPose(bind).IsEqualApprox(rigSkin.GetBindPose(bind)))
            {
                return false;
            }
        }

        return true;
    }

    private static ModelKey ToSceneObjectKey(string contentPath)
    {
        return new ModelKey(contentPath, Autoplay: true, BakedRigPath: null, IsSceneObject: true);
    }

    private static ModelKey ToRigKey(string contentPath)
    {
        return new ModelKey(contentPath, Autoplay: false, BakedRigPath: contentPath);
    }

    private BakeKey ToSkinKey(string rigPath, Skin skin)
    {
        return _bakes.Keys.Concat(_pendingBakes.Keys)
                   .FirstOrDefault(key => key.RigPath == rigPath && key.Skin != null && HasSameBinds(skin, key.Skin))
               ?? new BakeKey(rigPath, skin);
    }

    private static List<AnimationPlayer> TakeMaterialPlayers(Node root)
    {
        var players = root.GetChildren().OfType<AnimationPlayer>()
            .Where(player => player.Name.ToString().StartsWith(MaterialTracks.PlayerName))
            .ToList();

        foreach (var player in players)
        {
            player.Owner = null;
            root.RemoveChild(player);
        }

        return players;
    }

    private static PackedScene? PackMaterialPlayers(List<AnimationPlayer> players, string contentPath)
    {
        var holder = new Node();

        foreach (var player in players)
        {
            holder.AddChild(player);
            player.Owner = holder;
        }

        var scene = new PackedScene();
        var error = scene.Pack(holder);

        holder.Free();

        if (error == Error.Ok)
        {
            return scene;
        }

        Log.Error($"the material players of {contentPath} did not pack: {error}");

        return null;
    }

    private static Node3D? HostMaterialPlayers(PackedScene scene)
    {
        if (ReadRootMeta(scene, MaterialPlayersMeta).As<PackedScene>() is not { } players)
        {
            return null;
        }

        var host = scene.Instantiate<Node3D>();
        var holder = players.Instantiate();

        foreach (var player in holder.GetChildren())
        {
            player.Owner = null;
            holder.RemoveChild(player);
            host.AddChild(player);
        }

        holder.Free();
        host.Visible = false;
        ((SceneTree)Engine.GetMainLoop()).Root.CallDeferred(Node.MethodName.AddChild, host);

        return host;
    }

    private static IReadOnlyList<Skin> ReadSkins(GltfState state)
    {
        return state.GetSkins().Select(skin => skin.GodotSkin).ToList();
    }

    private static IReadOnlyList<Skin> ReadSkins(PackedScene scene)
    {
        return ReadRootMeta(scene, ModelCache.SkinsMeta) is { VariantType: Variant.Type.Array } skins
            ? skins.AsGodotArray<Skin>().ToList()
            : [];
    }

    private static Variant ReadRootMeta(PackedScene scene, string name)
    {
        var state = scene.GetState();
        var property = $"metadata/{name}";

        for (var i = 0; state.GetNodeCount() > 0 && i < state.GetNodePropertyCount(0); i++)
        {
            if (state.GetNodePropertyName(0, i) == property)
            {
                return state.GetNodePropertyValue(0, i);
            }
        }

        return default;
    }

    private string ResolveContentFile(string contentPath)
    {
        return Path.Combine(_contentFolder, contentPath.Replace('/', Path.DirectorySeparatorChar));
    }

    private Resource? LoadFromCache(string cachePath)
    {
        _cacheLoadRequests.Wait();

        try
        {
            return ResourceLoader.LoadThreadedRequest(cachePath) == Error.Ok
                ? ResourceLoader.LoadThreadedGet(cachePath)
                : null;
        }
        finally
        {
            _cacheLoadRequests.Release();
        }
    }

    private Node3D? InstantiateModel(ModelKey key)
    {
        return _models.GetValueOrDefault(key)?.Scene.Instantiate<Node3D>();
    }

    private Task WarmCache(ModelKey key, CancellationToken cancellationToken)
    {
        return _cache == null
            ? Task.CompletedTask
            : Import(key, ImportLevel.Preload, cancellationToken, keepsModel: false);
    }

    private Task Import(ModelKey key, ImportLevel level, CancellationToken cancellationToken, bool keepsModel = true)
    {
        if (_models.ContainsKey(key))
        {
            return Task.CompletedTask;
        }

        if (!_pending.TryGetValue(key, out var unit))
        {
            unit = new ModelUnit(this, key);
            _pending[key] = unit;
        }

        if (keepsModel)
        {
            unit.Keep(cancellationToken);
        }

        _queue.Add(unit, level, cancellationToken);

        return unit.Completion;
    }

    private async Task<RigBake?> Bake(BakeKey key, RigEntry rigEntry, ImportLevel level,
        CancellationToken cancellationToken)
    {
        if (!_bakes.ContainsKey(key) && !_pendingBakes.ContainsKey(key))
        {
            await Import(ToRigKey(key.RigPath), level, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
        }

        if (_bakes.TryGetValue(key, out var known))
        {
            return known;
        }

        if (FindOrCreateBakeUnit(key, rigEntry) is not { } unit)
        {
            return null;
        }

        _queue.Add(unit, level, cancellationToken);

        await unit.Completion;

        return _bakes.GetValueOrDefault(key);
    }

    private BakeUnit? FindOrCreateBakeUnit(BakeKey key, RigEntry rigEntry)
    {
        if (_pendingBakes.TryGetValue(key, out var pending))
        {
            return pending;
        }

        var unit = CreateBakeUnit(key, rigEntry);

        if (unit == null)
        {
            _bakes[key] = null;
        }
        else
        {
            _pendingBakes[key] = unit;
        }

        return unit;
    }

    private BakeUnit? CreateBakeUnit(BakeKey key, RigEntry rigEntry)
    {
        if (InstantiateRig(key.RigPath) is not { } rig)
        {
            return null;
        }

        var skeleton = RigSkeleton.Read(rig.Root);
        var bindSkin = key.Skin ?? rig.Skin;
        var rigAnimations = ReadAnimations(rig.Root);

        rig.Root.Free();

        return skeleton == null
            ? null
            : new BakeUnit(this, key, rigEntry, skeleton, skeleton.ReadBinds(bindSkin), bindSkin, rigAnimations);
    }

    private Dictionary<string, Animation> ImportClips(RigEntry rigEntry, string rigPath,
        AnimationLibrary rigAnimations)
    {
        var libraries = new Dictionary<string, AnimationLibrary?> { [rigPath] = rigAnimations };
        var clips = new Dictionary<string, Animation>();

        foreach (var clip in rigEntry.Clips ?? [])
        {
            var animationName = clip.Animation ?? clip.Name;
            var filePath = clip.FilePath ?? rigPath;

            if (!libraries.TryGetValue(filePath, out var library))
            {
                library = ImportAnimations(filePath);
                libraries[filePath] = library;
            }

            if (library != null && library.HasAnimation(animationName))
            {
                clips[clip.Name] = library.GetAnimation(animationName);
            }
            else
            {
                Log.Warning($"the clip {clip.Name} of rig {rigEntry.Id} has no animation {animationName} " +
                            $"in {filePath} and is not baked");
            }
        }

        return clips;
    }

    private AnimationLibrary? ImportAnimations(string contentPath)
    {
        var state = new GltfState();

        TopAnimationExtension.SetAutoplay(state, false);

        try
        {
            if (GenerateScene(contentPath, state) is not { } root)
            {
                return null;
            }

            var library = ReadAnimations(root);

            root.Free();

            return library;
        }
        finally
        {
            MaterialDescriptions.Release(state);
            TopMaterialExtension.TakeImages(state);
            state.Dispose();
        }
    }

    private static AnimationLibrary ReadAnimations(Node root)
    {
        var library = new AnimationLibrary();

        foreach (var player in root.GetChildren().OfType<AnimationPlayer>())
        {
            foreach (var animationName in player.GetAnimationList())
            {
                library.AddAnimation(animationName, player.GetAnimation(animationName));
            }
        }

        return library;
    }

    private Node3D? GenerateScene(string contentPath, GltfState state)
    {
        var path = ResolveContentFile(contentPath);

        lock (GltfImportLock)
        {
            // Without using, the garbage collector can free the document while GenerateScene still runs in the engine.
            using var document = new GltfDocument();
            var error = document.AppendFromFile(path, state, NamedSkinBindsFlag);

            if (error != Error.Ok)
            {
                Log.Error($"{path} did not parse: {error}");

                return null;
            }

            if (document.GenerateScene(state, removeImmutableTracks: false) is not Node3D root)
            {
                Log.Error($"{path} did not instantiate");

                return null;
            }

            return root;
        }
    }

    private record SkinPair(Skin Part, Skin Rig);

    private record BakeKey(string RigPath, Skin? Skin);

    private record ModelKey(string ContentPath, bool Autoplay, string? BakedRigPath, bool IsSceneObject = false);

    private record ImportedModel(PackedScene Scene, IReadOnlyList<Skin> Skins, Node3D? MaterialHost);

    private class ModelUnit(ModelFactory factory, ModelKey key) : ImportUnit
    {
        private Node3D? _root;

        private IReadOnlyList<Skin> _skins = [];

        private string? _cachePath;

        private bool _isCacheLoad;

        private bool _isCacheRejected;

        private bool _isSkipped;

        private bool _isLooped;

        private Dictionary<ArrayMesh, ImporterMesh> _meshSources = new Dictionary<ArrayMesh, ImporterMesh>();

        private IReadOnlyDictionary<Texture2D, Image>? _images;

        private Resource? _cacheScene;

        private readonly List<CancellationToken> _keepTokens = [];

        public bool KeepsModel
        {
            get
            {
                lock (_keepTokens)
                {
                    return _keepTokens.Exists(token => !token.IsCancellationRequested);
                }
            }
        }

        public void Keep(CancellationToken cancellationToken)
        {
            lock (_keepTokens)
            {
                _keepTokens.Add(cancellationToken);
            }
        }

        public override void Generate()
        {
            if (!KeepsModel && (FindCachePath() is not { } warmPath || ModelCache.Contains(warmPath)))
            {
                _isSkipped = true;

                return;
            }

            if (FindCachePath() is { } cachePath && !_isCacheRejected && ModelCache.Contains(cachePath))
            {
                _isCacheLoad = true;
                _cacheScene = factory.LoadFromCache(cachePath);

                return;
            }

            var state = new GltfState();
            BakedLoop? loop = null;

            TopAnimationExtension.SetAutoplay(state, key.Autoplay);
            TopMaterialExtension.SetBaked(state, key.BakedRigPath != null);

            try
            {
                if (factory.GenerateScene(key.ContentPath, state) is not { } root)
                {
                    return;
                }

                _skins = ReadSkins(state);

                var meshSources = state.GetMeshes()
                    .Select(mesh => mesh.Mesh)
                    .Where(mesh => mesh != null && mesh.GetSurfaceCount() > 0)
                    .ToDictionary(mesh => mesh.GetMesh());

                if (_cachePath != null)
                {
                    _meshSources = meshSources;
                }

                if (key.IsSceneObject)
                {
                    loop = SceneObjectBaker.Bake(root, key.ContentPath, meshSources);
                }

                _root = root;
            }
            finally
            {
                MaterialDescriptions.Release(state);

                var images = TopMaterialExtension.TakeImages(state);

                _images = _cachePath != null ? images : null;
                state.Dispose();
            }

            if (loop != null)
            {
                _isLooped = true;
                AddLoopSources(loop);
            }
        }

        public override void Pack()
        {
            if (_isCacheLoad)
            {
                PackCacheLoad();

                return;
            }

            if (_isSkipped)
            {
                _isSkipped = false;
                IsGenerated = !KeepsModel;

                if (IsGenerated)
                {
                    factory._pending.Remove(key);
                }

                return;
            }

            factory._pending.Remove(key);

            if (_root is not { } root)
            {
                factory._models[key] = null;

                return;
            }

            if (_isLooped)
            {
                _isLooped = false;
                AnimationClock.Start();
            }

            if (key.IsSceneObject && TakeMaterialPlayers(root) is { Count: > 0 } materialPlayers
                && PackMaterialPlayers(materialPlayers, key.ContentPath) is { } players)
            {
                root.SetMeta(MaterialPlayersMeta, players);
            }

            var packed = new PackedScene();

            if (_cachePath != null)
            {
                root.SetMeta(ModelCache.SkinsMeta, new Godot.Collections.Array<Skin>(_skins));
            }

            var packError = packed.Pack(root);

            root.Free();

            if (packError != Error.Ok)
            {
                Log.Error($"{key.ContentPath} did not pack: {packError}");
                factory._models[key] = null;

                return;
            }

            if (_cachePath != null && _images != null)
            {
                factory._cacheWrites.RemoveAll(write => write.IsCompleted);
                factory._cacheWrites.Add(factory._cache!.SaveScene(_cachePath, packed, _meshSources, _images,
                    _isCacheRejected));
                _meshSources = new Dictionary<ArrayMesh, ImporterMesh>();
                _images = null;
            }

            if (!KeepsModel)
            {
                return;
            }

            factory._models[key] = new ImportedModel(packed, _skins, HostMaterialPlayers(packed));
        }

        private void AddLoopSources(BakedLoop loop)
        {
            if (_cachePath == null)
            {
                return;
            }

            foreach (var (mesh, source) in loop.MeshSources)
            {
                _meshSources[mesh] = source;
            }

            _images = _images?.Append(KeyValuePair.Create(loop.Frames, loop.FrameImage)).ToDictionary();
        }

        private string? FindCachePath()
        {
            if (_cachePath == null && factory._cache is { } cache
                && factory.ResolveContentFile(key.ContentPath) is var file && File.Exists(file))
            {
                _cachePath = cache.ResolveScenePath(file,
                    $"{key.Autoplay}:{key.BakedRigPath != null}:{key.IsSceneObject}");
            }

            return _cachePath;
        }

        private void PackCacheLoad()
        {
            _isCacheLoad = false;

            var loaded = _cacheScene;

            _cacheScene = null;

            if (loaded is PackedScene scene)
            {
                factory._pending.Remove(key);

                if (!KeepsModel)
                {
                    return;
                }

                if (key.IsSceneObject)
                {
                    AnimationClock.Start();
                }

                factory._models[key] = new ImportedModel(scene, ReadSkins(scene),
                    key.IsSceneObject ? HostMaterialPlayers(scene) : null);

                return;
            }

            Log.Warning($"the cache file {_cachePath} of {key.ContentPath} did not load, the model imports again");
            _isCacheRejected = true;
            IsGenerated = false;
        }

        public override void Drop()
        {
            factory._pending.Remove(key);
        }

        public override string ToString()
        {
            return key.ContentPath;
        }
    }

    private class ActionUnit(Action action) : ImportUnit
    {
        public override void Generate()
        {
        }

        public override void Pack()
        {
            if (IsWanted)
            {
                action();
            }
        }

        public override void Drop()
        {
        }
    }

    private class BakeUnit(ModelFactory factory, BakeKey key, RigEntry rigEntry, RigSkeleton skeleton,
        IReadOnlyList<RigSkeleton.Bind> binds, Skin bindSkin, AnimationLibrary rigAnimations) : ImportUnit
    {
        private RigFrames? _frames;

        private int _clipCount;

        private TimeSpan _parseTime;

        private TimeSpan _sampleTime;

        private bool _isCached;

        public override void Generate()
        {
            var cachePath = factory._cache?.ResolveBakePath(ListFiles(), Describe());

            if (cachePath != null && factory._cache!.ReadFrames(cachePath) is { } cached)
            {
                _frames = cached;
                _isCached = true;

                return;
            }

            var started = Stopwatch.GetTimestamp();
            var clips = factory.ImportClips(rigEntry, key.RigPath, rigAnimations);
            var parsed = Stopwatch.GetTimestamp();

            _frames = RigBaker.Bake(skeleton, binds, clips,
                (rigEntry.Clips ?? []).ToDictionary(clip => clip.Name));
            _clipCount = clips.Count;
            _parseTime = Stopwatch.GetElapsedTime(started, parsed);
            _sampleTime = Stopwatch.GetElapsedTime(parsed);

            if (cachePath != null)
            {
                factory._cache!.WriteFrames(cachePath, _frames);
            }
        }

        private IEnumerable<string> ListFiles()
        {
            return (rigEntry.Clips ?? [])
                .Select(clip => clip.FilePath ?? key.RigPath)
                .Prepend(key.RigPath)
                .Distinct()
                .Select(factory.ResolveContentFile)
                .Where(File.Exists);
        }

        private string Describe()
        {
            var clips = (rigEntry.Clips ?? []).Select(clip =>
                $"{clip.Name}={clip.Animation}@{clip.FilePath}~{clip.TurnTime?.ToString(CultureInfo.InvariantCulture)}");
            var bindPoses = Enumerable.Range(0, bindSkin.GetBindCount())
                .Select(bind => $"{bindSkin.GetBindName(bind)}={bindSkin.GetBindPose(bind)}");

            return string.Join('|', clips.Prepend(key.RigPath).Concat(bindPoses));
        }

        public override void Pack()
        {
            factory._pendingBakes.Remove(key);

            if (_frames is not { } frames)
            {
                factory._bakes[key] = null;

                return;
            }

            var started = Stopwatch.GetTimestamp();
            var texture = ImageTexture.CreateFromImage(Image.CreateFromData(frames.Width, frames.Height, false,
                Image.Format.Rgbah, MemoryMarshal.AsBytes(frames.Texels.AsSpan())));

            Log.Info(_isCached
                ? $"loaded the bake of rig {rigEntry.Id} ({key.RigPath}) for {binds.Count} binds from the model " +
                  $"cache: texture {Stopwatch.GetElapsedTime(started).TotalMilliseconds:0} ms"
                : $"baked {_clipCount} clips of rig {rigEntry.Id} ({key.RigPath}) for {binds.Count} binds: " +
                  $"parse {_parseTime.TotalMilliseconds:0} ms, sample {_sampleTime.TotalMilliseconds:0} ms, " +
                  $"texture {Stopwatch.GetElapsedTime(started).TotalMilliseconds:0} ms");

            factory._bakes[key] = new RigBake(bindSkin, texture, frames.Clips, frames.Dummies, skeleton.Transform,
                frames.RestBounds, frames.Bounds);
        }

        public override void Drop()
        {
            factory._pendingBakes.Remove(key);
        }

        public override string ToString()
        {
            return $"the bake of {key.RigPath}";
        }
    }
}
