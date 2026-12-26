using Godot;

namespace Top.Client.Rendering.Effects;

public interface IFollowedObject
{
    Transform3D GetBodyTransform();

    Transform3D? GetDummyTransform(uint dummyId);

    bool BindsFollowingEffects => false;
}
