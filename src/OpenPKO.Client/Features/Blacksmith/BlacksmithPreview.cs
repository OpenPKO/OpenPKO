using System.Collections.Generic;
using OpenPKO.Client.Features.Inventory.Tooltip;

namespace OpenPKO.Client.Features.Blacksmith;

public record BlacksmithPreview(ItemDescription? Main, IReadOnlyList<BlacksmithPreviewRow> Rows)
{
    public static readonly BlacksmithPreview None = new(null, []);
}
