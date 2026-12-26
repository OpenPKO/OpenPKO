using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Assets.Maps;

namespace OpenPKO.Client.Features.Maps.SceneEffects;

public class SceneEffectLoader(MapGrid mapGrid, EffectRenderer effectRenderer) : IChunkLoader
{
    private readonly Dictionary<Vector2I, List<int>> _loadedChunks = new Dictionary<Vector2I, List<int>>();

    public void Load(Vector2I chunk)
    {
        var started = new List<int>();

        _loadedChunks[chunk] = started;

        foreach (var placement in mapGrid.PlacementsAt(chunk.X, chunk.Y))
        {
            if (placement.Kind == PlacementKind.Effect)
            {
                Start(chunk, started, placement);
            }
        }
    }

    public void Unload(Vector2I chunk)
    {
        if (!_loadedChunks.Remove(chunk, out var started))
        {
            return;
        }

        foreach (var id in started)
        {
            effectRenderer.Manager.Stop(id);
        }
    }

    private async void Start(Vector2I chunk, List<int> started, MapPlacement placement)
    {
        var position = MapSpace.ToWorld(placement.X, placement.Y, mapGrid.MeasurePlacementHeight(placement));
        var emitter = new Transform3D(Basis.Identity, position);

        if (await effectRenderer.Start(placement.Id, emitter, yaw: -Mathf.DegToRad(placement.Yaw)) is not { } id)
        {
            return;
        }

        if (_loadedChunks.TryGetValue(chunk, out var loaded) && loaded == started)
        {
            started.Add(id);
        }
        else
        {
            effectRenderer.Manager.Stop(id);
        }
    }
}
