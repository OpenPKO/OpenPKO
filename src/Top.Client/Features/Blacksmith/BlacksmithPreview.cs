using System.Collections.Generic;
using Top.Client.Features.Inventory.Tooltip;

namespace Top.Client.Features.Blacksmith;

public record BlacksmithPreview(ItemDescription? Main, IReadOnlyList<BlacksmithPreviewRow> Rows)
{
    public static readonly BlacksmithPreview None = new(null, []);
}
