using Godot;

namespace OpenPKO.Client.UI.Popups;

public partial class MessagePopup : PopupBase
{
    [Export] public Label MessageLabel { get; set; } = null!;

    [Export] public Button OkButton { get; set; } = null!;

    protected override Control? NavigationStart => OkButton;

    public override void _Ready()
    {
        base._Ready();

        OkButton.Pressed += Close;
    }

    public void Open(string title, string message)
    {
        Frame.Title = title;
        MessageLabel.Text = message;

        OpenFullScreen();
    }

    protected override void Accept()
    {
        Close();
    }
}
