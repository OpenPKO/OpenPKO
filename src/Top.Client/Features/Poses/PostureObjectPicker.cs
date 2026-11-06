using Godot;
using Top.Client.Features.Characters;
using Top.Client.Features.Maps.SceneObjects;
using Top.Client.Features.World;

namespace Top.Client.Features.Poses;

public class PostureObjectPicker(SceneObjectLoader sceneObjectLoader, CharacterPicker characterPicker)
{
    private const float RayLength = 200f;

    public PlacedPostureObject? Pick(PickRay ray)
    {
        return characterPicker.Pick(ray) == null
            ? BoundsPicker.PickNearest(ray, RayLength, sceneObjectLoader.PostureObjects,
                placed => sceneObjectLoader.GlobalTransform * placed.Bounds)
            : null;
    }
}
