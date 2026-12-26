using System.Numerics;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Features.Poses;

public record MainCharacterPoseStep(RestCommand? Rest = null, PostureCommand? Posture = null,
    Vector2? ReturnPoint = null, Vector2? WalkTarget = null)
{
    public static readonly MainCharacterPoseStep None = new();
}
