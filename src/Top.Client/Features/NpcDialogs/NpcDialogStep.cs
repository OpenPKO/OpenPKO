using System.Numerics;
using Top.Client.Messages.NpcDialog.Commands;

namespace Top.Client.Features.NpcDialogs;

public record NpcDialogStep(
    SelectNpcDialogOptionCommand? Command = null,
    string? AddressToConfirm = null,
    bool IsDialogChanged = false,
    Vector2? WalkTarget = null)
{
    public static readonly NpcDialogStep None = new();
}
