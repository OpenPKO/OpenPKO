using System.Numerics;
using OpenPKO.Client.Messages.Stall.Commands;

namespace OpenPKO.Client.Features.Stall;

public record StallRequestStep(ViewStallCommand? Request = null, Vector2? WalkTarget = null, Vector2? FaceTarget = null)
{
    public static readonly StallRequestStep None = new();
}
