using Godot;
using Top.Client.UI.Buttons;

namespace Top.Client.UI;

public partial class ConfirmPopup : PopupBase
{
    [Signal]
    public delegate void ConfirmedEventHandler();

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Label MessageLabel { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    protected override Control? NavigationStart => ConfirmButton;

    public override void _Ready()
    {
        base._Ready();

        ConfirmButton.Pressed += Confirm;
        CancelButton.Pressed += Close;

        ConfirmButton.FocusNeighborLeft = ConfirmButton.GetPathTo(CancelButton);
        ConfirmButton.FocusPrevious = ConfirmButton.GetPathTo(CancelButton);
        CancelButton.FocusNeighborRight = CancelButton.GetPathTo(ConfirmButton);
        CancelButton.FocusNext = CancelButton.GetPathTo(ConfirmButton);
    }

    public void Open(string title, string question, string confirmText, string cancelText, bool isDestructive)
    {
        TitleLabel.Text = title;
        MessageLabel.Text = question;

        ConfirmButton.Text = confirmText;
        CancelButton.Text = cancelText;

        ConfirmButton.ThemeTypeVariation = isDestructive ? ButtonStyle.Destructive : ButtonStyle.Primary;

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

        Close();

        EmitSignal(SignalName.Confirmed);
    }
}
