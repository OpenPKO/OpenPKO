using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Messages.Stall.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Stall;

public partial class StallBuyPopup : PopupBase
{
    private Localizer _localizer = null!;

    private string _itemName = string.Empty;

    private int _stack;

    private long _price;

    [Signal]
    public delegate void ConfirmedEventHandler(int count);

    [Export] public ItemCell ItemCell { get; set; } = null!;

    [Export] public Label ItemNameLabel { get; set; } = null!;

    [Export] public Label PriceLabel { get; set; } = null!;

    [Export] public Control CountBlock { get; set; } = null!;

    [Export] public LineEdit CountEdit { get; set; } = null!;

    [Export] public Label TotalLabel { get; set; } = null!;

    [Export] public Label PurchaseLabel { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    protected override Control? FirstFocus => _stack > 1 ? CountEdit : ConfirmButton;

    public override void _Ready()
    {
        base._Ready();

        CountEdit.TextChanged += KeepCount;
        CountEdit.TextSubmitted += _ => Confirm();
        CountEdit.GuiInput += CloseOnCancel;
        CancelButton.Pressed += Close;
        ConfirmButton.Pressed += Confirm;
    }

    public void Setup(TextureCache textureCache, Localizer localizer)
    {
        _localizer = localizer;

        ItemCell.Setup(textureCache);
    }

    public void Open(ItemEntry item, StallItem stallItem, int? rarity, Color? gemColor)
    {
        _itemName = item.Name;
        _stack = stallItem.Count;
        _price = stallItem.Price;

        ItemCell.ShowItem(item, stallItem.Count, false);
        ItemCell.SetMark(rarity, gemColor);
        ItemNameLabel.Text = item.Name;
        PriceLabel.Text = stallItem.Price.ToString("N0", CultureInfo.InvariantCulture);
        CountBlock.Visible = _stack > 1;
        CountEdit.Text = "1";

        UpdateTotal();
        OpenCentered();
    }

    protected override void Accept()
    {
        Confirm();
    }

    private void KeepCount(string text)
    {
        var digits = new string(text.Where(char.IsAsciiDigit).ToArray());

        if (digits.Length > 0 && (!int.TryParse(digits, out var count) || count > _stack))
        {
            digits = _stack.ToString(CultureInfo.InvariantCulture);
        }

        if (digits != text)
        {
            CountEdit.Text = digits;
            CountEdit.CaretColumn = digits.Length;
        }

        UpdateTotal();
    }

    private void CloseOnCancel(InputEvent received)
    {
        if (received.IsActionPressed(InputActionName.Cancel))
        {
            CountEdit.AcceptEvent();
            Close();
        }
    }

    private void Confirm()
    {
        if (!IsClosing && TryReadCount(out var count))
        {
            EmitSignal(SignalName.Confirmed, count);
        }
    }

    private void UpdateTotal()
    {
        var hasCount = TryReadCount(out var count);
        var shown = hasCount ? count : 0;
        var item = _stack > 1
            ? _localizer.Text("stall.buy.stack",
                new Dictionary<string, object> { ["count"] = shown, ["name"] = _itemName })
            : _itemName;

        TotalLabel.Text = (shown * _price).ToString("N0", CultureInfo.InvariantCulture);
        PurchaseLabel.Text = _localizer.Text("stall.buy.purchase", new Dictionary<string, object> { ["item"] = item });
        ConfirmButton.Disabled = !hasCount;
    }

    private bool TryReadCount(out int count)
    {
        if (_stack <= 1)
        {
            count = 1;

            return true;
        }

        return int.TryParse(CountEdit.Text, NumberStyles.None, CultureInfo.InvariantCulture, out count);
    }
}
