using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Maps.SceneEffects;
using Top.Client.Features.Maps.SceneObjects;
using Top.Client.Features.Maps.Terrain;
using Top.Client.Features.Maps.Water;
using Top.Client.Rendering.Effects;
using Top.Contracts.Assets.Maps;
using Top.Contracts.Tables.World;
using Top.Logging;

namespace Top.Client.Features.Maps;

public partial class Map : Node3D
{
    private ServerContent _content = null!;

    private EffectRenderer _effectRenderer = null!;

    private ChunkStreamer? _chunkStreamer;

    [Export] public float StreamingRadius { get; set; } = 96f;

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
    }

    public async Task Load(Func<MapLookup, MapEntry> selectMap, Action<MapLoadStage>? showStage = null,
        Action<MapEntry, MapFileReader>? showMap = null, CancellationToken cancellationToken = default)
    {
        await EnterStage(MapLoadStage.Tables, showStage, cancellationToken);

        var source = _content.ContentRoot.Source;
        var maps = await _content.TableReader.ReadMaps(cancellationToken);
        var mapEntry = selectMap(new MapLookup(maps, source));
        var terrains = await _content.TableReader.ReadTerrains(cancellationToken);
        var sceneObjects = await _content.TableReader.ReadSceneObjects(cancellationToken);

        await EnterStage(MapLoadStage.MapFile, showStage, cancellationToken);

        var mapFile = await new MapReader(source).ReadFile(mapEntry.MapPath, cancellationToken);

        showMap?.Invoke(mapEntry, mapFile);

        var mapGrid = new MapGrid(await Task.Run(mapFile.ReadAll, cancellationToken));

        await EnterStage(MapLoadStage.Materials, showStage, cancellationToken);

        var terrainMaterial = await TerrainMaterialReader.Read(source, terrains, cancellationToken);
        var waterMaterial = await WaterMaterialReader.Read(source, cancellationToken);

        await EnterStage(MapLoadStage.ModelCache, showStage, cancellationToken);

        var sceneObjectFactory = new SceneObjectFactory(sceneObjects, _content.ModelFactory);

        await WarmModelCache(mapGrid, sceneObjectFactory, cancellationToken);

        await EnterStage(MapLoadStage.TerrainAndWater, showStage, cancellationToken);

        Clear();

        Terrain.Initialize(mapGrid, terrainMaterial);
        Water.Initialize(mapGrid, waterMaterial);
        SceneObjects.Initialize(mapGrid, sceneObjectFactory);

        _effectRenderer.Manager.Terrain = mapGrid;
        _chunkStreamer = new ChunkStreamer(mapGrid, StreamingRadius, Terrain, Water, SceneObjects,
            new SceneEffectLoader(mapGrid, _effectRenderer));

        Entry = mapEntry;
        Grid = mapGrid;

        ApplySunlight(mapEntry);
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
        _chunkStreamer?.SetCenter(MapSpace.ToMap(worldPosition));
    }

    public static HashSet<int> CollectModelIds(MapGrid mapGrid)
    {
        var ids = new HashSet<int>();

        for (var chunkY = 0; chunkY < mapGrid.ChunkCountY; chunkY++)
        {
            for (var chunkX = 0; chunkX < mapGrid.ChunkCountX; chunkX++)
            {
                foreach (var placement in mapGrid.PlacementsAt(chunkX, chunkY))
                {
                    if (placement.Kind == PlacementKind.Model)
                    {
                        ids.Add(placement.Id);
                    }
                }
            }
        }

        return ids;
    }

    private async Task EnterStage(MapLoadStage stage, Action<MapLoadStage>? showStage,
        CancellationToken cancellationToken)
    {
        showStage?.Invoke(stage);

        cancellationToken.ThrowIfCancellationRequested();

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        cancellationToken.ThrowIfCancellationRequested();
    }

    public static async Task WarmModelCache(MapGrid mapGrid, SceneObjectFactory sceneObjectFactory,
        CancellationToken cancellationToken)
    {
        var ids = CollectModelIds(mapGrid);
        var started = Time.GetTicksUsec();

        await Task.WhenAll(ids.Select(id => sceneObjectFactory.Preload(id, cancellationToken)));

        Log.Info($"warmed the model cache with {ids.Count} models in {(Time.GetTicksUsec() - started) / 1000} ms");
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
