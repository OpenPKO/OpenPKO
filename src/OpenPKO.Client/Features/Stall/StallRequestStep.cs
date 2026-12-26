using System.Numerics;
using Top.Client.Messages.Stall.Commands;

namespace Top.Client.Features.Stall;

public record StallRequestStep(ViewStallCommand? Request = null, Vector2? WalkTarget = null, Vector2? FaceTarget = null)
{
    public static readonly StallRequestStep None = new();
}
