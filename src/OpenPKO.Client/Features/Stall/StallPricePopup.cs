using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Stall;

public partial class StallPricePopup : PopupBase
{
    private const int PriceDigitLimit = 10;

    private int _stack;

    [Signal]
    public delegate void ConfirmedEventHandler(int count, long price);

    [Export] public ItemCell ItemCell { get; set; } = null!;

    [Export] public Label ItemNameLabel { get; set; } = null!;

    [Export] public Control CountBlock { get; set; } = null!;

    [Export] public LineEdit CountEdit { get; set; } = null!;

    [Export] public LineEdit PriceEdit { get; set; } = null!;

    [Export] public Label TotalLabel { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    protected override Control? FirstFocus => _stack > 1 ? CountEdit : PriceEdit;

    public override void _Ready()
    {
        base._Ready();

        CountEdit.TextChanged += text => KeepDigits(CountEdit, text, _stack);
        PriceEdit.TextChanged += text => KeepDigits(PriceEdit, text, null);
        CountEdit.TextSubmitted += _ => Confirm();
        PriceEdit.TextSubmitted += _ => Confirm();
        CountEdit.GuiInput += received => CloseOnCancel(CountEdit, received);
        PriceEdit.GuiInput += received => CloseOnCancel(PriceEdit, received);
        CancelButton.Pressed += Close;
        ConfirmButton.Pressed += Confirm;
    }

    public void Setup(TextureCache textureCache)
    {
        ItemCell.Setup(textureCache);
    }

    public void Open(ItemEntry item, BagItem instance, int? rarity, Color? gemColor)
    {
        _stack = instance.Count;

        ItemCell.ShowItem(item, instance.Count, false);
        ItemCell.SetMark(rarity, gemColor);
        ItemNameLabel.Text = item.Name;
        CountBlock.Visible = _stack > 1;
        CountEdit.Text = _stack > 1 ? _stack.ToString(CultureInfo.InvariantCulture) : "1";
        PriceEdit.Text = string.Empty;

        UpdateTotal();
        OpenCentered();
    }

    protected override void Accept()
    {
        Confirm();
    }

    private void KeepDigits(LineEdit edit, string text, int? maximum)
    {
        var digits = new string(text.Where(char.IsAsciiDigit).Take(PriceDigitLimit).ToArray());

        if (maximum is { } limit && digits.Length > 0 && (!long.TryParse(digits, out var value) || value > limit))
        {
            digits = limit.ToString(CultureInfo.InvariantCulture);
        }

        if (digits != text)
        {
            edit.Text = digits;
            edit.CaretColumn = digits.Length;
        }

        UpdateTotal();
    }

    private void CloseOnCancel(LineEdit edit, InputEvent received)
    {
        if (received.IsActionPressed(InputActionName.Cancel))
        {
            edit.AcceptEvent();
            Close();
        }
    }

    private void Confirm()
    {
        if (IsClosing || !TryRead(CountEdit, out var count) || !TryRead(PriceEdit, out var price))
        {
            return;
        }

        EmitSignal(SignalName.Confirmed, (int)count, price);
    }

    private void UpdateTotal()
    {
        var hasCount = TryRead(CountEdit, out var count);
        var hasPrice = TryRead(PriceEdit, out var price);

        TotalLabel.Text = (count >= 1 && price >= 1 ? count * price : 0).ToString("N0", CultureInfo.InvariantCulture);
        ConfirmButton.Disabled = !hasCount || !hasPrice;
    }

    private static bool TryRead(LineEdit edit, out long value)
    {
        return long.TryParse(edit.Text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
