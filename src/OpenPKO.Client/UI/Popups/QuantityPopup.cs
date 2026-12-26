using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI.Buttons;

namespace OpenPKO.Client.UI.Popups;

public partial class QuantityPopup : PopupBase
{
    private int _minimum = 1;

    private int _maximum;

    [Signal]
    public delegate void ConfirmedEventHandler(int quantity);

    [Export] public Label MessageLabel { get; set; } = null!;

    [Export] public LineEdit QuantityEdit { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    protected override Control? FirstFocus => QuantityEdit;

    public override void _Ready()
    {
        base._Ready();

        QuantityEdit.TextChanged += KeepQuantity;
        QuantityEdit.TextSubmitted += _ => Confirm();
        QuantityEdit.GuiInput += CloseOnCancel;
        ConfirmButton.Pressed += Confirm;
        CancelButton.Pressed += Close;
    }

    public void Open(string title, string message, string confirmText, int initial, int maximum, bool isDestructive,
        int minimum = 1)
    {
        Frame.Title = title;
        MessageLabel.Text = message;
        ConfirmButton.Text = confirmText;
        ConfirmButton.ThemeTypeVariation = isDestructive ? ButtonStyle.Destructive : ButtonStyle.Primary;

        _minimum = minimum;
        _maximum = maximum;
        QuantityEdit.Text = initial.ToString(CultureInfo.InvariantCulture);

        UpdateConfirmButton();
        OpenCentered();
    }

    public void ChangeMaximum(string message, int maximum)
    {
        MessageLabel.Text = message;
        _maximum = maximum;

        KeepQuantity(QuantityEdit.Text);
    }

    protected override void Accept()
    {
        Confirm();
    }

    private void KeepQuantity(string text)
    {
        var digits = new string(text.Where(char.IsAsciiDigit).ToArray());

        if (digits.Length > 0 && (!TryParse(digits, out var quantity) || quantity > _maximum))
        {
            digits = _maximum.ToString(CultureInfo.InvariantCulture);
        }

        if (digits != text)
        {
            QuantityEdit.Text = digits;
            QuantityEdit.CaretColumn = digits.Length;
        }

        UpdateConfirmButton();
    }

    private void CloseOnCancel(InputEvent received)
    {
        if (received.IsActionPressed(InputActionName.Cancel))
        {
            QuantityEdit.AcceptEvent();
            Close();
        }
    }

    private void Confirm()
    {
        if (IsClosing || !TryReadQuantity(out var quantity))
        {
            return;
        }

        Close();

        EmitSignal(SignalName.Confirmed, quantity);
    }

    private void UpdateConfirmButton()
    {
        ConfirmButton.Disabled = !TryReadQuantity(out _);
    }

    private bool TryReadQuantity(out int quantity)
    {
        return TryParse(QuantityEdit.Text, out quantity) && quantity >= _minimum && quantity <= _maximum;
    }

    private static bool TryParse(string text, out int quantity)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out quantity);
    }
}
