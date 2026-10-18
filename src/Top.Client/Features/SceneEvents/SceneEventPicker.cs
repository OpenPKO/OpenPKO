using Godot;
using Top.Client.Features.World;

namespace Top.Client.Features.SceneEvents;

public class SceneEventPicker(SceneEventRegistry sceneEventRegistry, bool isPlayerOnBoat, float reach = 200f,
    float radius = 1.2f, float height = 2f)
{
    public PickedSceneEvent? Pick(Camera3D camera, Vector2 onViewport)
    {
        return BoundsPicker.PickNearest(camera, onViewport, reach, sceneEventRegistry.PlacedEvents, MeasureBounds)
            is { } placed
            ? new PickedSceneEvent(placed.Spot, placed.Spot.IsClickableBy(isPlayerOnBoat))
            : null;
    }

    private Aabb? MeasureBounds(PlacedSceneEvent placed)
    {
        var foot = placed.Marker.GlobalPosition;

        return new Aabb(new Vector3(foot.X - radius, foot.Y, foot.Z - radius),
            new Vector3(radius * 2f, height, radius * 2f));
    }
}
