using System.Numerics;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.NpcDialog.Commands;

namespace OpenPKO.Client.Features.NpcDialogs;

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
