using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Client.Messages.Account.Data;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Tools.Launch;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Tools.Launch;

[TestSuite]
[RequireGodotRuntime]
public class ProfileLauncherTests
{
    private const string Host = "127.0.0.1";

    private const int Port = 1973;

    private const string Account = "tester";

    private const string Password = "password";

    private const string CharacterName = "Hero";

    private const string MapName = "garner";

    private const int SceneChangeFrames = 2;

    private const double LoadSecondsLimit = 120;

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private FakeServerConnection _connection = null!;

    private Session _session = null!;

    private readonly LaunchProfile _profile = new LaunchProfile
    {
        Host = Host,
        Port = Port,
        Account = Account,
        Password = Password,
        CharacterName = CharacterName
    };

    private ServerStore _serverStore = null!;

    private SceneRouter _router = null!;

    private ProfileLauncher _launcher = null!;

    [BeforeTest]
    public void StartFromEmptyScene()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _runnerScene = _tree.CurrentScene;

        var emptyScene = new Node();

        _tree.Root.AddChild(emptyScene);
        _tree.CurrentScene = emptyScene;

        _connection = new FakeServerConnection();

        _session = new Session();
        _serverStore = new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
            Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));

        StartNavy();

        var settings = new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        var mainWindow = AutoFree(new MainWindow())!;
        mainWindow.Setup(settings, _tree.Root, isVsyncDisabledForRun: false, areFpsLimitsIgnored: false);
        _router = new SceneRouter(_tree, _serverStore, _session, _connection,
            TestContent.ServerContent, new WorldCursorService(new CursorSkin()), new Localizer("en"),
            settings, mainWindow,
            new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders), TestAudioSystem.Shared, []);

        _launcher = new ProfileLauncher(_connection, _session, TestContent.ServerContent, _router, _serverStore);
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
    public void Launch_connects_and_logs_in()
    {
        _launcher.Launch(_profile);

        AssertThat(_connection.Host).IsEqual(Host);
        AssertThat(_connection.Port).IsEqual(Port);

        var logIn = _connection.Sent.OfType<LogInCommand>().Single();

        AssertThat(logIn.Account).IsEqual(Account);
        AssertThat(logIn.Password).IsEqual(Password);
    }

    [TestCase]
    public async Task Login_reply_begins_play_with_index_of_named_character_once_the_listed_bodies_are_loaded()
    {
        var content = new ServerContent(TestContent.ServerContent.ContentRoot.Folder);
        var launcher = new ProfileLauncher(_connection, _session, content, _router, _serverStore);
        var loginReply = CreateLoginReply("Alpha", "Beta", CharacterName);
        var character = loginReply.Characters.Last();

        launcher.Launch(_profile);

        _connection.Publish(loginReply);

        await WaitUntil(() => _connection.Sent.OfType<BeginPlayCommand>().Any());

        AssertThat(_connection.Sent.OfType<BeginPlayCommand>().Single().CharacterIndex).IsEqual(2);

        var characterTable = await content.TableReader.ReadCharacters();
        var rigTable = await content.TableReader.ReadRigs();
        var itemTable = await content.TableReader.ReadItems();

        AssertThat(characterTable.TryGetById(character.TypeId, out var entry)).IsTrue();

        var body = CharacterBody.Load(entry!, character.Look, content.ModelFactory, rigTable, itemTable,
            usesMainThreadBudget: false);

        AssertThat(body.IsShown).IsTrue();

        body.Root.Free();
    }

    [TestCase]
    public async Task Entered_map_makes_world_scene_current_with_login_in_session()
    {
        var loginReply = CreateLoginReply(CharacterName);

        _launcher.Launch(_profile);

        _connection.Publish(loginReply);
        _connection.Publish(CreateEnteredMap());

        await WaitForSceneChange();

        AssertThat(_tree.CurrentScene).IsInstanceOf<WorldScene>();
        AssertThat(_session.CurrentAccountName).IsEqual(Account);
        AssertThat(_session.CurrentLogin).IsSame(loginReply);
    }

    [TestCase]
    public async Task Entered_map_puts_the_stored_server_with_the_host_and_port_of_the_profile_in_session()
    {
        _serverStore.Add("Other", Host, Port + 1);
        var stored = _serverStore.Add("Testing", Host, Port);

        await EnterWorldByProfile();

        AssertThat(_session.CurrentServer).IsSame(stored);
        AssertThat(_serverStore.Entries.Count).IsEqual(2);
    }

    [TestCase]
    public async Task Entered_map_stores_the_server_of_the_profile_when_no_stored_server_has_its_host_and_port()
    {
        await EnterWorldByProfile();

        AssertThat(_serverStore.Entries.Select(entry => entry.Address)).ContainsExactly($"{Host}:{Port}");
        AssertThat(_session.CurrentServer).IsSame(_serverStore.Entries[0]);
    }

    private async Task EnterWorldByProfile()
    {
        _launcher.Launch(_profile);
        _connection.Publish(CreateLoginReply(CharacterName));
        _connection.Publish(CreateEnteredMap());

        await WaitForSceneChange();
    }

    [TestCase]
    public async Task Refused_login_shows_main_menu()
    {
        _launcher.Launch(_profile);

        _connection.Publish(new LoginFailedEvent(ServerErrorCode.WrongPassword));

        await AssertShowsMainMenu();
    }

    [TestCase]
    public async Task Missing_character_shows_main_menu()
    {
        _launcher.Launch(_profile);

        _connection.Publish(CreateLoginReply("Alpha", "Beta"));

        AssertThat(_connection.Sent.OfType<BeginPlayCommand>()).IsEmpty();

        await AssertShowsMainMenu();
    }

    [TestCase]
    public async Task Refused_begin_play_shows_main_menu()
    {
        _launcher.Launch(_profile);

        _connection.Publish(CreateLoginReply(CharacterName));
        _connection.Publish(new BeginPlayFailedEvent(ServerErrorCode.InvalidCharacter));

        await AssertShowsMainMenu();
    }

    [TestCase]
    public async Task Lost_connection_shows_main_menu()
    {
        _launcher.Launch(_profile);

        _connection.Publish(new DisconnectedEvent(DisconnectReason.Unreachable));

        await AssertShowsMainMenu();
    }

    [TestCase]
    public void Launch_while_launching_sends_nothing()
    {
        _launcher.Launch(_profile);
        _launcher.Launch(_profile);

        AssertThat(_connection.Sent.OfType<LogInCommand>().Count()).IsEqual(1);
    }

    [TestCase]
    public async Task Launch_after_failure_logs_in_again()
    {
        _launcher.Launch(_profile);

        _connection.Publish(new LoginFailedEvent(ServerErrorCode.WrongPassword));

        await WaitForSceneChange();

        _launcher.Launch(_profile);

        AssertThat(_connection.Sent.OfType<LogInCommand>().Count()).IsEqual(2);
    }

    private static void StartNavy()
    {
        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
    }

    private static LoginSucceededEvent CreateLoginReply(params string[] characterNames)
    {
        var characters = characterNames
            .Select(name => new CharacterSlot(name, "Newbie", 1, 1, new CharacterLook(0, [])));

        return new LoginSucceededEvent(characters, 3, hasSecurityCode: false);
    }

    private static MapEnteredEvent CreateEnteredMap()
    {
        var character = new CharacterState(1, CharacterControlType.Player, 1, CharacterName, System.Numerics.Vector2.Zero, 0, 0, 0,
            0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, 1, CharacterName);

        return new MapEnteredEvent(MapName, EnterType.Edge, character, new BagSync(null, []), isBagLocked: false, [], [],
            character.WorldId);
    }

    private async Task AssertShowsMainMenu()
    {
        await WaitForSceneChange();

        AssertThat(_tree.CurrentScene).IsInstanceOf<MainMenuScene>();
        AssertThat(_connection.IsOpen).IsFalse();
    }

    private async Task WaitUntil(Func<bool> isDone)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(LoadSecondsLimit * Stopwatch.Frequency);

        while (!isDone() && Stopwatch.GetTimestamp() < deadline)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task WaitForSceneChange()
    {
        for (var frame = 0; frame < SceneChangeFrames; frame++)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
