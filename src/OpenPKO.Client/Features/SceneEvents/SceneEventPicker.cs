using Godot;
using OpenPKO.Client.Features.World;

namespace OpenPKO.Client.Features.SceneEvents;

public class SceneEventPicker(SceneEventRegistry sceneEventRegistry, bool isPlayerOnShip, float rayLength = 200f,
    float radius = 1.2f, float height = 2f)
{
    public PickedSceneEvent? Pick(PickRay ray)
    {
        return BoundsPicker.PickNearest(ray, rayLength, sceneEventRegistry.PlacedEvents, MeasureBounds)
            is { } placed
            ? new PickedSceneEvent(placed.Spot, placed.Spot.IsClickableBy(isPlayerOnShip))
            : null;
    }

    private Aabb? MeasureBounds(PlacedSceneEvent placed)
    {
        var foot = placed.Marker.GlobalPosition;

        return new Aabb(new Vector3(foot.X - radius, foot.Y, foot.Z - radius),
            new Vector3(radius * 2f, height, radius * 2f));
    }
}
