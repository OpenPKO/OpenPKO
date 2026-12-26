using System.Collections.Generic;
using Godot;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Inventory;

public record ItemSocket(LocalizedText Name, Color Color, IReadOnlyList<ItemRow> Bonuses);
