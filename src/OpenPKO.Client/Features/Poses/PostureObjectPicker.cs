using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Maps.SceneObjects;
using OpenPKO.Client.Features.World;

namespace OpenPKO.Client.Features.Poses;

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
