using System.Numerics;
using Top.Client.Messages;
using Top.Client.Messages.NpcDialog.Commands;

namespace Top.Client.Features.NpcDialogs;

public record NpcDialogStep(
    IServerCommand? Command = null,
    OpenNpcDialogCommand? PageRequest = null,
    string? AddressToConfirm = null,
    bool IsDialogChanged = false,
    Vector2? WalkTarget = null,
    bool IsTargetOnOtherMap = false)
{
    public static readonly NpcDialogStep None = new();
}
