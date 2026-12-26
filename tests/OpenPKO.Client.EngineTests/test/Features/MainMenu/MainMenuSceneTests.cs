using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Features.MainMenu.Menu;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.MainMenu;

[TestSuite]
[RequireGodotRuntime]
public class MainMenuSceneTests
{
    private const int SceneChangeFrames = 2;

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private SceneRouter _router = null!;

    [BeforeTest]
    public void StartFromEmptyScene()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _runnerScene = _tree.CurrentScene;

        var emptyScene = new Node();

        _tree.Root.AddChild(emptyScene);
        _tree.CurrentScene = emptyScene;

        var activeTheme = new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders);

        activeTheme.Start(ThemeLibrary.NavyId);

        var settings = new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        var mainWindow = AutoFree(new MainWindow())!;
        mainWindow.Setup(settings, _tree.Root, isVsyncDisabledForRun: false, areFpsLimitsIgnored: false);
        _router = new SceneRouter(_tree,
            new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
                Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())), new Session(), new FakeServerConnection(),
            TestContent.ServerContent, new WorldCursorService(new CursorSkin()), new Localizer("en"),
            settings, mainWindow,
            activeTheme, TestAudioSystem.Shared);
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
    public async Task The_settings_item_opens_the_settings_window()
    {
        _router.GoToMainMenu(new MainMenuPayload());

        await WaitForSceneChange();

        var menu = (MainMenuScene)_tree.CurrentScene;
        var screen = menu.ScreenSlot.GetChildren().OfType<MainMenuScreen>().Single();

        AssertThat(menu.SettingsWindow.Visible).IsFalse();

        screen.SettingsItem.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(menu.SettingsWindow.Visible).IsTrue();
    }

    private async Task WaitForSceneChange()
    {
        for (var frame = 0; frame < SceneChangeFrames; frame++)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
