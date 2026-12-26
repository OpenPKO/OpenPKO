using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI.Buttons;

namespace OpenPKO.Client.UI.Popups;

public partial class TextPopup : PopupBase
{
    [Signal]
    public delegate void ConfirmedEventHandler(string text);

    [Export] public Label MessageLabel { get; set; } = null!;

    [Export] public LineEdit TextEdit { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    protected override Control? FirstFocus => TextEdit;

    public override void _Ready()
    {
        base._Ready();

        TextEdit.TextSubmitted += _ => Confirm();
        TextEdit.GuiInput += CloseOnCancel;
        ConfirmButton.Pressed += Confirm;
        CancelButton.Pressed += Close;
    }

    public void Open(string title, string message, string confirmText, int maximumLength, bool isSecret,
        bool isDestructive, string text = "")
    {
        Frame.Title = title;
        MessageLabel.Text = message;
        ConfirmButton.Text = confirmText;
        ConfirmButton.ThemeTypeVariation = isDestructive ? ButtonStyle.Destructive : ButtonStyle.Primary;
        TextEdit.MaxLength = maximumLength;
        TextEdit.Secret = isSecret;
        TextEdit.Text = text;
        TextEdit.CaretColumn = text.Length;

        OpenFullScreen();
    }

    protected override void Accept()
    {
        Confirm();
    }

    private void Confirm()
    {
        if (IsClosing)
        {
            return;
        }

        var text = TextEdit.Text;

        Close();

        EmitSignal(SignalName.Confirmed, text);
    }

    private void CloseOnCancel(InputEvent received)
    {
        if (received.IsActionPressed(InputActionName.Cancel))
        {
            TextEdit.AcceptEvent();
            Close();
        }
    }
}
