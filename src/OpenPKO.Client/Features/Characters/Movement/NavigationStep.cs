using Godot;

namespace OpenPKO.Client.Features.Characters.Movement;

public record NavigationStep(Vector2? Waypoint = null, bool HasArrived = false, bool IsStuck = false)
{
    public static readonly NavigationStep None = new();
}
