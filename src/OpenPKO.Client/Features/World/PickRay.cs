using Godot;

namespace OpenPKO.Client.Features.World;

public record PickRay(Vector3 Origin, Vector3 Direction)
{
    public static PickRay From(Camera3D camera, Vector2 onViewport)
    {
        return new PickRay(camera.ProjectRayOrigin(onViewport), camera.ProjectRayNormal(onViewport));
    }
}
