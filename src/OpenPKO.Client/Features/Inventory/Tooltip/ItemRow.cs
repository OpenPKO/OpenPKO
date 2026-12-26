using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Inventory.Tooltip;

public record ItemRow(LocalizedText Label, string Value, ItemRowKind Kind);
