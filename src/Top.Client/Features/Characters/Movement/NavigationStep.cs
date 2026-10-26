using Godot;

namespace Top.Client.Features.Characters.Movement;

public record NavigationStep(Vector2? Waypoint = null, bool IsReached = false, bool IsStuck = false)
{
    public static readonly NavigationStep None = new();
}
