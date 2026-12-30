using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Features.MainMenu.Changelog;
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

    private const string Changelog = """
        # Changelog

        ## v0.2.0 (2027-02-06)

        ### Changes

        - [Conversion tool] Changed the name of the program to `Converter`. Read
          [the guide](https://openpko.org/guide/).

        ### Bugfixes

        - Fixed a crash in the chat.

        ## v0.1.0 (2026-12-24)

        ### Features

        - First public release.
        """;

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
            activeTheme, TestAudioSystem.Shared, ChangelogReader.Parse(Changelog));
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

    [TestCase]
    public async Task The_version_opens_the_changelog_at_the_newest_version()
    {
        var menu = await OpenMainMenu(new MainMenuPayload());
        var window = menu.ChangelogWindow;

        AssertThat(window.Visible).IsFalse();

        menu.VersionButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.Visible).IsTrue();
        AssertThat(ListRows(window).Select(row => row.NameLabel.Text)).ContainsExactly("v0.2.0", "v0.1.0");
        AssertThat(ListRows(window).Select(row => row.ReleaseDateLabel.Text))
            .ContainsExactly("2027-02-06", "2026-12-24");
        AssertThat(ListRows(window).Select(row => row.ButtonPressed)).ContainsExactly(true, false);
        AssertThat(window.VersionView.NameLabel.Text).IsEqual("v0.2.0");
        AssertThat(ListSectionTitles(window)).ContainsExactly("Changes", "Bugfixes");
        AssertThat(ListEntryTexts(window)).ContainsExactly(
            "[Conversion tool] Changed the name of the program to Converter. Read the guide.",
            "Fixed a crash in the chat.");
    }

    [TestCase]
    public async Task A_click_on_another_version_shows_only_the_text_of_that_version()
    {
        var menu = await OpenMainMenu(new MainMenuPayload());
        var window = menu.ChangelogWindow;

        menu.VersionButton.EmitSignal(BaseButton.SignalName.Pressed);
        ListRows(window)[1].EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(ListRows(window).Select(row => row.ButtonPressed)).ContainsExactly(false, true);
        AssertThat(window.VersionView.NameLabel.Text).IsEqual("v0.1.0");
        AssertThat(ListSectionTitles(window)).ContainsExactly("Features");
        AssertThat(ListEntryTexts(window)).ContainsExactly("First public release.");
    }

    [TestCase]
    public async Task The_accept_key_on_the_version_opens_the_changelog_when_the_content_is_missing()
    {
        var menu = await OpenMainMenu(new MainMenuPayload(IsContentMissing: true));

        AssertThat(menu.ScreenSlot.GetChildren().OfType<MissingContentScreen>()).HasSize(1);

        menu.VersionButton.GrabFocus();
        _tree.Root.PushInput(new InputEventKey { Keycode = Key.Enter, PhysicalKeycode = Key.Enter, Pressed = true });

        AssertThat(menu.ChangelogWindow.Visible).IsTrue();
    }

    private async Task<MainMenuScene> OpenMainMenu(MainMenuPayload payload)
    {
        _router.GoToMainMenu(payload);

        await WaitForSceneChange();

        return (MainMenuScene)_tree.CurrentScene;
    }

    private static List<ChangelogRow> ListRows(ChangelogWindow window)
    {
        return window.Rows.GetChildren().OfType<ChangelogRow>().ToList();
    }

    private static IEnumerable<string> ListSectionTitles(ChangelogWindow window)
    {
        return window.VersionView.Sections.GetChildren().OfType<ChangelogSectionView>()
            .Select(section => section.Header.Text);
    }

    private static IEnumerable<string> ListEntryTexts(ChangelogWindow window)
    {
        return window.VersionView.Sections.GetChildren().OfType<ChangelogSectionView>()
            .SelectMany(section => section.Entries.GetChildren().OfType<ChangelogEntryLabel>())
            .Select(entry => entry.GetParsedText());
    }

    private async Task WaitForSceneChange()
    {
        for (var frame = 0; frame < SceneChangeFrames; frame++)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
