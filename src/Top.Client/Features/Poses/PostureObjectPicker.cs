using Godot;
using Top.Client.Features.Characters;
using Top.Client.Features.Maps.SceneObjects;
using Top.Client.Features.World;

namespace Top.Client.Features.Poses;

public class PostureObjectPicker(SceneObjectLoader sceneObjectLoader, CharacterPicker characterPicker)
{
    private const float Reach = 200f;

    public PlacedPostureObject? Pick(Camera3D camera, Vector2 onViewport)
    {
        return characterPicker.Pick(camera, onViewport) == null
            ? BoundsPicker.PickNearest(camera, onViewport, Reach, sceneObjectLoader.PostureObjects,
                placed => sceneObjectLoader.GlobalTransform * placed.Bounds)
            : null;
    }
}
