using System.IO;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.MainMenu;
using Top.Client.Features.MainMenu.Servers;
using Top.Client.Features.Settings;
using Top.Client.Messages.Account.Events;
using Top.Client.Messages.Events;
using Top.Client.Messages.Stall.Events;
using Top.Client.UI;
using Top.Client.UI.Cursors;
using Top.Client.UI.Localization;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Core;

[TestSuite]
[RequireGodotRuntime]
public class ConnectionWatchTests
{
    private const int SceneChangeFrames = 2;

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private ConnectionWatch _watch = null!;

    [BeforeTest]
    public void StartFromEmptyScene()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _runnerScene = _tree.CurrentScene;

        var emptyScene = new Node();

        _tree.Root.AddChild(emptyScene);
        _tree.CurrentScene = emptyScene;

        var session = new Session
        {
            CurrentServer = new ServerEntry { Name = "Test", Host = "127.0.0.1", Port = ServerEntry.DefaultPort },
            CurrentLogin = new LoginSucceededEvent([], 3, hasSecurityCode: false),
        };
        var localizer = new Localizer("en");
        var settings = new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        var mainWindow = AutoFree(new MainWindow())!;
        mainWindow.Setup(settings, _tree.Root, isVsyncDisabledForRun: false, areFpsLimitsIgnored: false);
        var router = new SceneRouter(_tree,
            new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
                Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())), session, new FakeServerConnection(),
            TestContent.ServerContent, new WorldCursorService(new CursorSkin()), localizer,
            settings, mainWindow,
            new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders), TestAudioSystem.Shared);

        _watch = new ConnectionWatch(session, router, localizer);
    }

    [AfterTest]
    public async Task RestoreRunnerScene()
    {
        await WaitForSceneChange();

        if (_tree.CurrentScene != _runnerScene)
        {
            _tree.CurrentScene?.Free();
        }

        _tree.CurrentScene = _runnerScene;
    }

    [TestCase]
    public async Task A_close_after_the_offline_mode_start_shows_that_offline_mode_is_on()
    {
        _watch.ReportOfflineMode(new OfflineModeStartedEvent());
        _watch.ReportLostConnection(new DisconnectedEvent(DisconnectReason.ServerClosed));

        await WaitForSceneChange();

        AssertThat(ShownMessage()).IsEqual("Offline mode is on. Your stall stays open. You can close the client now.");
    }

    [TestCase]
    public async Task A_close_with_no_offline_mode_start_shows_the_close_reason()
    {
        _watch.ReportLostConnection(new DisconnectedEvent(DisconnectReason.ServerClosed));

        await WaitForSceneChange();

        AssertThat(ShownMessage()).IsEqual("The server closed the connection.");
    }

    private string ShownMessage()
    {
        var menu = (MainMenuScene)_tree.CurrentScene;

        return menu.MessagePopup.Visible ? menu.MessagePopup.MessageLabel.Text : string.Empty;
    }

    private async Task WaitForSceneChange()
    {
        for (var frame = 0; frame < SceneChangeFrames; frame++)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
