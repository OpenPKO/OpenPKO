using System.Collections.Generic;
using OpenPKO.Client.Messages.Account.Data;

namespace OpenPKO.Client.Features.Lobby.Select;

public record CharacterSelectPayload(
    IReadOnlyList<CharacterSlot> Characters,
    int SlotCap,
    bool HasSecurityCode,
    string? EntryFailureText = null,
    int? SelectedIndex = null
);
