using Godot;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Buttons;

namespace OpenPKO.Client.Features.MainMenu.Menu;

public partial class MainMenuScreen : Screen
{
    private ServerEntry? _lastServer;

    [Signal]
    public delegate void ContinuePressedEventHandler();

    [Signal]
    public delegate void OnlinePressedEventHandler();

    [Signal]
    public delegate void SettingsPressedEventHandler();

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
        SettingsItem.Pressed += RaiseSettingsPressed;
        ExitItem.Pressed += RaiseExitPressed;

        if (_lastServer is { LastAccount: { } account } server)
        {
            ContinueButton.SetLogin(account.Name, server.Name);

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

    private void RaiseSettingsPressed()
    {
        EmitSignal(SignalName.SettingsPressed);
    }

    private void RaiseExitPressed()
    {
        EmitSignal(SignalName.ExitPressed);
    }
}
