using System.Numerics;
using OpenPKO.Client.Messages.NpcDialog.Commands;

namespace OpenPKO.Client.Features.NpcDialogs;

public record NpcDialogRequestStep(
    OpenNpcDialogCommand? Request = null,
    Vector2? WalkTarget = null,
    Vector2? FaceTarget = null)
{
    public static readonly NpcDialogRequestStep None = new();
}
