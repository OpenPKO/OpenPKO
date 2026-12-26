using Godot;

namespace OpenPKO.Client.Features.Characters.Movement;

public record FollowTarget(Vector2 Position, Vector2 Velocity, bool IsDead)
{
    public bool IsMoving => Velocity != Vector2.Zero;
}
