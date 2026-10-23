using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Godot;
using Top.Client.Features.Maps;

namespace Top.Client.Features.SceneEvents;

public class SceneEventRegistry(Node3D markerRoot, PackedScene markerScene, MapGrid mapGrid)
{
    private readonly Dictionary<uint, PlacedSceneEvent> _placedEvents = new Dictionary<uint, PlacedSceneEvent>();

    public IEnumerable<PlacedSceneEvent> PlacedEvents => _placedEvents.Values;

    public void Add(SceneEventSpot spot, string name, bool showsRing)
    {
        Remove(spot.WorldId);

        var marker = markerScene.Instantiate<SceneEventMarker>();

        markerRoot.AddChild(marker);
        marker.Setup(mapGrid.GroundPointAt(new Vector2(spot.Position.X, spot.Position.Y)), name, showsRing);

        _placedEvents[spot.WorldId] = new PlacedSceneEvent(spot, marker);
    }

    public bool TryGetById(uint worldId, [NotNullWhen(true)] out SceneEventSpot? spot)
    {
        spot = _placedEvents.TryGetValue(worldId, out var placed) ? placed.Spot : null;

        return spot != null;
    }

    public void Remove(uint worldId)
    {
        if (_placedEvents.Remove(worldId, out var placed))
        {
            RemoveMarker(placed);
        }
    }

    public void RemoveAll()
    {
        foreach (var placed in _placedEvents.Values)
        {
            RemoveMarker(placed);
        }

        _placedEvents.Clear();
    }

    private void RemoveMarker(PlacedSceneEvent placed)
    {
        markerRoot.RemoveChild(placed.Marker);
        placed.Marker.QueueFree();
    }
}
