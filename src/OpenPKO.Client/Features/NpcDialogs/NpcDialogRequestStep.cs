using System.Numerics;
using Top.Client.Messages.NpcDialog.Commands;

namespace Top.Client.Features.NpcDialogs;

public record NpcDialogRequestStep(
    OpenNpcDialogCommand? Request = null,
    Vector2? WalkTarget = null,
    Vector2? FaceTarget = null)
{
    public static readonly NpcDialogRequestStep None = new();
}
