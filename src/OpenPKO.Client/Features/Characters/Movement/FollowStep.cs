using Godot;

namespace OpenPKO.Client.Features.Characters.Movement;

public record FollowStep(Vector2? WalkTarget = null, bool StopsWalk = false, string? LostName = null)
{
    public static readonly FollowStep None = new();
}
