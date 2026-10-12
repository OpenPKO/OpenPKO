using Top.Client.UI.Localization;

namespace Top.Client.Features.Inventory.Tooltip;

public record ItemRow(LocalizedText Label, string Value, ItemRowKind Kind);
