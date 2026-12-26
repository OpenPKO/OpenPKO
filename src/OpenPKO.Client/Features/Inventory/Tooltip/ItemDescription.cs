using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Inventory.Tooltip;

public record ItemDescription(
    string Name,
    int? Rarity,
    bool IsQuestItem,
    Color? GemColor,
    int? Level,
    LocalizedText? ApparelSlotLine,
    string? TypeLine,
    string? Text,
    IReadOnlyList<string> ItemTypes,
    IReadOnlyList<ItemGemLevel> GemLevels,
    IReadOnlyList<ItemRow> Rows,
    IReadOnlyList<ItemSocket?> Sockets,
    ItemRestrictions Restrictions,
    string? Stack,
    long? TradeValue,
    bool IsLocked,
    ItemExpiry? Expiry);
