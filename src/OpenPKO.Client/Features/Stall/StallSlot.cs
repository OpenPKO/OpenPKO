using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Inventory;

namespace OpenPKO.Client.Features.Stall;

public partial class StallSlot : VBoxContainer
{
    [Export] public ItemCell Cell { get; set; } = null!;

    [Export] public Control PriceRow { get; set; } = null!;

    [Export] public Label PriceLabel { get; set; } = null!;

    public void ShowPrice(long? price)
    {
        PriceRow.Visible = price != null;
        PriceLabel.Text = price?.ToString("N0", CultureInfo.InvariantCulture) ?? string.Empty;
    }
}
