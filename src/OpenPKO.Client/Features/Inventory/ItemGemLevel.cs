using System.Collections.Generic;
using Top.Client.Features.Inventory.Tooltip;

namespace Top.Client.Features.Inventory;

public record ItemGemLevel(int Level, IReadOnlyList<ItemRow> Bonuses, bool IsCurrent);
