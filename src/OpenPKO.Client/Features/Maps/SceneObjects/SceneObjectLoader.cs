using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Godot;
using OpenPKO.Client.Features.Poses;
using OpenPKO.Client.Rendering.Lights;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Maps.SceneObjects;

public partial class SceneObjectLoader : Node3D, IChunkLoader
{
    private const ulong BudgetMicroseconds = 4000;

    private readonly Dictionary<Vector2I, LoadedChunk> _loadedChunks = new Dictionary<Vector2I, LoadedChunk>();

    private readonly Queue<ReadyPlacement> _readyPlacements = new Queue<ReadyPlacement>();

    private MapGrid _mapGrid = null!;
    private SceneObjectFactory _sceneObjectFactory = null!;

    public int UnplacedCount { get; private set; }

    public IEnumerable<PlacedPostureObject> PostureObjects =>
        _loadedChunks.Values.SelectMany(loaded => loaded.PostureObjects);

    public IEnumerable<FadingSceneObject> FadingObjects =>
        _loadedChunks.Values.SelectMany(loaded => loaded.FadingObjects);

    public void Initialize(MapGrid mapGrid, SceneObjectFactory sceneObjectFactory)
    {
        _mapGrid = mapGrid;
        _sceneObjectFactory = sceneObjectFactory;
    }

    public void Load(Vector2I chunk)
    {
        var placements = _mapGrid.PlacementsAt(chunk.X, chunk.Y);

        if (placements.Count == 0)
        {
            return;
        }

        var loaded = new LoadedChunk(new Node3D { Name = $"chunk_{chunk.X}_{chunk.Y}" },
            new CancellationTokenSource(), new List<PlacedPostureObject>(), new List<FadingSceneObject>());

        AddChild(loaded.Group);

        _loadedChunks[chunk] = loaded;

        foreach (var sameModel in placements.Where(placement => placement.Kind == PlacementKind.Model)
                     .GroupBy(placement => placement.Id))
        {
            var sameModelPlacements = sameModel.ToList();

            UnplacedCount += sameModelPlacements.Count;
            AddWhenImported(loaded, sameModel.Key, sameModelPlacements);
        }
    }

    public void Unload(Vector2I chunk)
    {
        if (_loadedChunks.Remove(chunk, out var loaded))
        {
            loaded.Cancellation.Cancel();
            loaded.Group.QueueFree();
        }
    }

    public override void _Process(double delta)
    {
        var deadline = Time.GetTicksUsec() + BudgetMicroseconds;

        while (_readyPlacements.Count > 0 && Time.GetTicksUsec() < deadline)
        {
            var ready = _readyPlacements.Dequeue();

            UnplacedCount--;

            if (!ready.Chunk.Cancellation.IsCancellationRequested)
            {
                AddPlacement(ready.Chunk, ready.Placement);
            }
        }
    }

    private async void AddWhenImported(LoadedChunk loaded, int id, List<MapPlacement> placements)
    {
        try
        {
            await _sceneObjectFactory.Import(id, loaded.Cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            UnplacedCount -= placements.Count;

            return;
        }
        catch (Exception exception)
        {
            Log.Error($"the model of scene object {id} broke while loading", exception);
            UnplacedCount -= placements.Count;

            return;
        }

        if (loaded.Cancellation.IsCancellationRequested)
        {
            UnplacedCount -= placements.Count;

            return;
        }

        foreach (var placement in placements)
        {
            _readyPlacements.Enqueue(new ReadyPlacement(loaded, placement));
        }
    }

    private void AddPlacement(LoadedChunk loaded, MapPlacement placement)
    {
        if (_sceneObjectFactory.TryMeasurePosture(placement.Id, out var posture, out var bounds))
        {
            var transform = new Transform3D(new Basis(Vector3.Up, MapSpace.ToWorldYaw(placement.Yaw)),
                MapSpace.ToWorld(placement.X, placement.Y, _mapGrid.MeasurePlacementHeight(placement)));

            loaded.PostureObjects.Add(new PlacedPostureObject(posture, placement, transform, transform * bounds));

            return;
        }

        Node3D? instance;

        try
        {
            instance = _sceneObjectFactory.Instantiate(placement.Id);
        }
        catch (Exception exception)
        {
            Log.Error($"scene object {placement.Id} broke while loading", exception);

            return;
        }

        if (instance == null)
        {
            return;
        }

        var height = instance is SceneLight
            ? _mapGrid.GroundHeightAt(placement.X, placement.Y)
            : _mapGrid.MeasurePlacementHeight(placement);

        instance.Position = MapSpace.ToWorld(placement.X, placement.Y, height);
        instance.Rotation = new Vector3(0f, MapSpace.ToWorldYaw(placement.Yaw), 0f);

        loaded.Group.AddChild(instance);

        if (_sceneObjectFactory.FindFade(placement.Id) is { } fade
            && FadingSceneObject.Create(instance, fade) is { } fading)
        {
            loaded.FadingObjects.Add(fading);
        }
    }

    private record LoadedChunk(Node3D Group, CancellationTokenSource Cancellation,
        List<PlacedPostureObject> PostureObjects, List<FadingSceneObject> FadingObjects);

    private record ReadyPlacement(LoadedChunk Chunk, MapPlacement Placement);
}
