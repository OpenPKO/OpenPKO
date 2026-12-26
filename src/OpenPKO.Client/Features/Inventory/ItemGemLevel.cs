using System.Collections.Generic;
using OpenPKO.Client.Features.Inventory.Tooltip;

namespace OpenPKO.Client.Features.Inventory;

public record ItemGemLevel(int Level, IReadOnlyList<ItemRow> Bonuses, bool IsCurrent);
