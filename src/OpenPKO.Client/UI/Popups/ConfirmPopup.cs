using Godot;
using OpenPKO.Client.UI.Buttons;

namespace OpenPKO.Client.UI.Popups;

public partial class ConfirmPopup : PopupBase
{
    [Signal]
    public delegate void ConfirmedEventHandler();

    [Signal]
    public delegate void ClosedEventHandler();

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

    public void Open(string title, string question, string confirmText, bool isDestructive,
        string? cancelText = null)
    {
        Frame.Title = title;
        MessageLabel.Text = question;

        ConfirmButton.Text = confirmText;

        if (cancelText != null)
        {
            CancelButton.Text = cancelText;
        }

        ConfirmButton.ThemeTypeVariation = isDestructive ? ButtonStyle.Destructive : ButtonStyle.Primary;

        OpenCentered();
    }

    protected override void Accept()
    {
        Confirm();
    }

    protected override void Close()
    {
        CloseWith(SignalName.Closed);
    }

    private void Confirm()
    {
        CloseWith(SignalName.Confirmed);
    }

    private void CloseWith(StringName signal)
    {
        if (IsClosing)
        {
            return;
        }

        base.Close();

        EmitSignal(signal);
    }
}
