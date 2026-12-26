using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Maps.SceneEffects;
using OpenPKO.Client.Features.Maps.SceneObjects;
using OpenPKO.Client.Features.Maps.Terrain;
using OpenPKO.Client.Features.Maps.Water;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Maps;

public partial class Map : Node3D
{
    private const int PathfindingChunkCount = 1100;

    private ServerContent _content = null!;

    private EffectRenderer _effectRenderer = null!;

    private TerrainMaterialCache _terrainMaterials = null!;

    private ShaderMaterial? _waterMaterial;

    private ChunkStreamer? _chunkStreamer;

    private SceneObjectFactory? _preloadFactory;

    private CancellationTokenSource _preloadCancellation = new CancellationTokenSource();

    private MapLoadStage? _stage;

    private long _stageStarted;

    [Export] public float ViewRadius { get; set; } = 96f;

    [Export] public TerrainLoader Terrain { get; set; } = null!;

    [Export] public WaterLoader Water { get; set; } = null!;

    [Export] public SceneObjectLoader SceneObjects { get; set; } = null!;

    [Export] public DirectionalLight3D Sun { get; set; } = null!;

    public MapEntry Entry { get; private set; } = null!;

    public MapGrid Grid { get; private set; } = null!;

    public void Setup(ServerContent content, EffectRenderer effectRenderer)
    {
        _content = content;
        _effectRenderer = effectRenderer;
        _terrainMaterials = new TerrainMaterialCache(content.ContentRoot.Source, content.TableReader);
    }

    public async Task Load(Func<MapLookup, MapEntry> selectMap, Action<MapLoadStage>? showStage = null,
        Action<MapEntry, MapGrid>? showMap = null, CancellationToken cancellationToken = default)
    {
        _stage = null;
        _preloadFactory = null;
        _preloadCancellation.Cancel();

        await EnterStage(MapLoadStage.Tables, string.Empty, showStage, cancellationToken);

        var source = _content.ContentRoot.Source;
        var maps = await _content.TableReader.ReadMaps(cancellationToken);
        var mapEntry = selectMap(new MapLookup(maps, source));
        var sceneObjects = await _content.TableReader.ReadSceneObjects(cancellationToken);

        await EnterStage(MapLoadStage.MapFile, mapEntry.Name, showStage, cancellationToken);

        var mapFile = await new MapReader(source).Open(mapEntry.MapPath, cancellationToken);
        var mapGrid = new MapGrid(mapFile, PathfindingChunkCount + CountStreamedChunks(mapFile.ChunkSize));

        try
        {
            showMap?.Invoke(mapEntry, mapGrid);

            await EnterStage(MapLoadStage.Materials, mapEntry.Name, showStage, cancellationToken);

            var terrainRead = _terrainMaterials.Find(mapFile.TerrainIds, cancellationToken);
            var waterMaterial = _waterMaterial ??= await Task.Run(() => WaterMaterialReader.Read(source,
                cancellationToken), cancellationToken);
            var terrainMaterial = await terrainRead;

            await EnterStage(MapLoadStage.TerrainAndWater, mapEntry.Name, showStage, cancellationToken);

            Clear();

            var sceneObjectFactory = new SceneObjectFactory(sceneObjects, _content.ModelFactory);

            sceneObjectFactory.RemoveModelsExcept(mapFile.ModelIds);

            Terrain.Initialize(mapGrid, terrainMaterial);
            Water.Initialize(mapGrid, waterMaterial);
            SceneObjects.Initialize(mapGrid, sceneObjectFactory);

            _effectRenderer.Manager.Terrain = mapGrid;
            _chunkStreamer = new ChunkStreamer(mapGrid, ViewRadius, Terrain, Water, SceneObjects,
                new SceneEffectLoader(mapGrid, _effectRenderer));
            _preloadCancellation = new CancellationTokenSource();
            _preloadFactory = sceneObjectFactory;
        }
        catch
        {
            mapGrid.Dispose();

            throw;
        }

        var previousGrid = Grid;

        Entry = mapEntry;
        Grid = mapGrid;

        previousGrid?.Dispose();

        ApplySunlight(mapEntry);

        FinishStage(mapEntry.Name);
    }

    public async Task WaitForSceneObjects(Action<MapLoadStage> showStage, Action<double> showStageFraction,
        CancellationToken cancellationToken)
    {
        await EnterStage(MapLoadStage.SceneObjects, Entry.Name, showStage, cancellationToken);
        await WaitUntilPlaced(showStageFraction, cancellationToken);

        FinishStage(Entry.Name);
    }

    public void Clear()
    {
        _chunkStreamer?.UnloadAll();
        _chunkStreamer = null;
    }

    public void AddChunkLoader(IChunkLoader chunkLoader)
    {
        _chunkStreamer?.AddLoader(chunkLoader);
    }

    public void RemoveChunkLoader(IChunkLoader chunkLoader)
    {
        _chunkStreamer?.RemoveLoader(chunkLoader);
    }

    public void SetStreamingCenter(Vector3 worldPosition)
    {
        if (_chunkStreamer == null)
        {
            return;
        }

        _chunkStreamer.SetCenter(MapSpace.ToMap(worldPosition));

        if (_preloadFactory is { } preloadFactory)
        {
            _preloadFactory = null;
            PreloadModels(preloadFactory, _preloadCancellation.Token);
        }
    }

    public void CreateMeshesInView(Camera3D camera)
    {
        if (_chunkStreamer == null)
        {
            return;
        }

        var started = Stopwatch.GetTimestamp();
        var frustum = camera.GetFrustum();
        var chunks = _chunkStreamer.Chunks.Where(chunk => IsInFrustum(chunk, frustum)).ToList();

        Terrain.CreateMeshes(chunks);
        Water.CreateMeshes(chunks);

        Log.Info($"map {Entry.Name} created the meshes of {chunks.Count} chunks in view in "
                 + $"{Stopwatch.GetElapsedTime(started).TotalMilliseconds:0} ms");
    }

    public override void _ExitTree()
    {
        _preloadCancellation.Cancel();
        Grid?.Dispose();
    }

    private int CountStreamedChunks(int chunkSize)
    {
        var chunksAcross = Mathf.CeilToInt(2f * (ViewRadius + chunkSize) / chunkSize) + 1;

        return chunksAcross * chunksAcross;
    }

    private bool IsInFrustum(Vector2I chunk, Godot.Collections.Array<Plane> frustum)
    {
        var bounds = GlobalTransform * Grid.MeasureChunkBounds(chunk.X, chunk.Y);

        return frustum.All(plane => !plane.IsPointOver(new Vector3(
            plane.Normal.X > 0f ? bounds.Position.X : bounds.End.X,
            plane.Normal.Y > 0f ? bounds.Position.Y : bounds.End.Y,
            plane.Normal.Z > 0f ? bounds.Position.Z : bounds.End.Z)));
    }

    private async Task EnterStage(MapLoadStage stage, string mapName, Action<MapLoadStage>? showStage,
        CancellationToken cancellationToken)
    {
        FinishStage(mapName);

        _stage = stage;
        _stageStarted = Stopwatch.GetTimestamp();

        cancellationToken.ThrowIfCancellationRequested();

        if (showStage == null)
        {
            return;
        }

        showStage(stage);

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        cancellationToken.ThrowIfCancellationRequested();
    }

    private void FinishStage(string mapName)
    {
        if (_stage is not { } stage)
        {
            return;
        }

        Log.Info($"map {mapName} load stage {stage} {Stopwatch.GetElapsedTime(_stageStarted).TotalMilliseconds:0} ms");

        _stage = null;
    }

    private async void PreloadModels(SceneObjectFactory sceneObjectFactory, CancellationToken cancellationToken)
    {
        var mapName = Entry.Name;

        try
        {
            await WaitUntilPlaced(null, cancellationToken);
            await Task.WhenAll(Grid.ModelIds.Select(id => sceneObjectFactory.WarmModelCache(id, cancellationToken))
                .Concat(Grid.EffectIds.Select(id => _effectRenderer.WarmModelCache(id, cancellationToken))));
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            Log.Warning($"the model preload of map {mapName} stopped: {exception.Message}");
        }
    }

    private async Task WaitUntilPlaced(Action<double>? showFraction, CancellationToken cancellationToken)
    {
        var mostUnplaced = 0;

        while (SceneObjects.UnplacedCount > 0)
        {
            mostUnplaced = Math.Max(mostUnplaced, SceneObjects.UnplacedCount);
            showFraction?.Invoke(1 - ((double)SceneObjects.UnplacedCount / mostUnplaced));

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            cancellationToken.ThrowIfCancellationRequested();
        }

        showFraction?.Invoke(1);
    }

    private void ApplySunlight(MapEntry mapEntry)
    {
        if (Sun == null)
        {
            return;
        }

        var direction = MapSpace
            .ToWorld(mapEntry.LightDirection.X, mapEntry.LightDirection.Y, mapEntry.LightDirection.Z);

        if (!direction.IsZeroApprox() && !direction.Cross(Vector3.Up).IsZeroApprox())
        {
            Sun.GlobalBasis = Basis.LookingAt(direction);
        }

        Sun.LightColor = Color.Color8(mapEntry.LightColor.R, mapEntry.LightColor.G, mapEntry.LightColor.B);
    }
}
