using Godot;
using Top.Client.Features.MainMenu.Servers;
using Top.Client.UI;
using Top.Client.UI.Buttons;

namespace Top.Client.Features.MainMenu.Menu;

public partial class MainMenuScreen : Screen
{
    private ServerEntry? _lastServer;

    [Signal]
    public delegate void ContinuePressedEventHandler();

    [Signal]
    public delegate void OnlinePressedEventHandler();

    [Signal]
    public delegate void ExitPressedEventHandler();

    [Export] public ContinueButton ContinueButton { get; set; } = null!;

    [Export] public SceneMenuItem OnlineItem { get; set; } = null!;

    [Export] public SceneMenuItem SettingsItem { get; set; } = null!;

    [Export] public SceneMenuItem ExitItem { get; set; } = null!;

    protected override Control NavigationStart => ContinueButton.Visible ? ContinueButton : OnlineItem;

    public void Setup(ServerEntry? lastServer)
    {
        _lastServer = lastServer;
    }

    public override void _Ready()
    {
        ContinueButton.Pressed += RaiseContinuePressed;
        OnlineItem.Pressed += RaiseOnlinePressed;
        ExitItem.Pressed += RaiseExitPressed;

        if (_lastServer is { LastAccount: { } account } server)
        {
            ContinueButton.ShowLogin(account.Name, server.Name);

            StackFocus(ContinueButton, OnlineItem, SettingsItem, ExitItem);
        }
        else
        {
            ContinueButton.Visible = false;

            StackFocus(OnlineItem, SettingsItem, ExitItem);
        }
    }

    private void RaiseContinuePressed()
    {
        EmitSignal(SignalName.ContinuePressed);
    }

    private void RaiseOnlinePressed()
    {
        EmitSignal(SignalName.OnlinePressed);
    }

    private void RaiseExitPressed()
    {
        EmitSignal(SignalName.ExitPressed);
    }
}
