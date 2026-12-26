using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Inventory;

public record ItemSocket(LocalizedText Name, Color Color, IReadOnlyList<ItemRow> Bonuses);
