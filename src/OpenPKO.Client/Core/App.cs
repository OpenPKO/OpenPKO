using System;
using System.IO;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Features.MainMenu.Changelog;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.LegacyBridge;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Stall.Events;
using OpenPKO.Client.Tools.Debug;
using OpenPKO.Client.Tools.Debug.Crowd;
using OpenPKO.Client.Tools.Debug.Models;
using OpenPKO.Client.Tools.Launch;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Logging;

namespace OpenPKO.Client.Core;

public partial class App : Node
{
    private const string ServerFilePath = "user://servers.json";

    private const string ServerFolderRootPath = "user://servers";

    private const string SettingsFilePath = "user://settings.json";

    private const string LaunchProfileFolderPath = "user://launch_profiles";

    private const string ContentFolderSetting = "top/content/folder";

    private const string UserFolderNameSetting = "application/config/custom_user_dir_name";

    private const string DebugModeArgument = "--debug-mode";

    private const string LaunchProfileArgument = "--launch-profile";

    private const string CrowdBenchmarkArgument = "--crowd-benchmark";

    private const string ModelCacheMeasurementArgument = "--model-cache-measurement";

    private const string DisableVsyncArgument = "--disable-vsync";

    private static readonly Key[] ModifierKeys = [Key.Alt, Key.Shift, Key.Ctrl, Key.Meta];

    private ServerConnection _connection = null!;

    private Session _session = null!;

    private SceneRouter _router = null!;

    private ConnectionWatch _connectionWatch = null!;

    private readonly DebugOverlay _debugOverlay = new DebugOverlay();

    private ProfileLauncher? _profileLauncher;

    private CursorSkin _cursorSkin = null!;

    private WorldCursorService _worldCursorService = null!;

    private ClientSettings _settings = null!;

    private ActiveTheme _activeTheme = null!;

    private Localizer _localizer = null!;

    private AudioSystem _audio = null!;

    private bool _isContentMissing;

    public ServerContent Content { get; private set; } = null!;

    public ServerStore ServerStore { get; private set; } = null!;

    public IServerConnection Connection => _connection;

    public override void _EnterTree()
    {
        Log.Writer ??= new GodotLogWriter();

        _connection = new ServerConnection(_debugOverlay.PacketLog);

        Content = new ServerContent(ReadContentFolder(), ReadModelCacheRoot());

        _isContentMissing = !Content.ContentRoot.Source.Exists(CharacterTable.Path);

        ServerStore = new ServerStore(ProjectSettings.GlobalizePath(ServerFilePath),
            ProjectSettings.GlobalizePath(ServerFolderRootPath));

        _session = new Session();

        _settings = new ClientSettings(ProjectSettings.GlobalizePath(SettingsFilePath));

        var mainWindow = new MainWindow();
        mainWindow.Setup(_settings, GetWindow(),
            isVsyncDisabledForRun: OS.GetCmdlineArgs().Contains(DisableVsyncArgument),
            areFpsLimitsIgnored: OS.GetCmdlineUserArgs().Contains(CrowdBenchmarkArgument));
        AddChild(mainWindow);

        var graphics = new Graphics();
        graphics.Setup(_settings);
        AddChild(graphics);

        _activeTheme = new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders);

        var themeNotice = _activeTheme.Start(_settings.ThemeId);

        _localizer = new Localizer(_settings.LanguageId);

        _audio = new AudioSystem();

        _audio.Setup(Content.ContentRoot, _settings);

        AddChild(_audio);

        GetTree().NodeAdded += _localizer.BindNode;

        _localizer.BindTree(GetTree().Root);

        _cursorSkin = new CursorSkin();

        _cursorSkin.Reload(_activeTheme.Context);

        _activeTheme.Changed += () => _cursorSkin.Reload(_activeTheme.Context);

        _worldCursorService = new WorldCursorService(_cursorSkin);

        _worldCursorService.Start(GetTree());

        var changelog = ChangelogReader.ReadEmbedded();

        _router = new SceneRouter(GetTree(), ServerStore, _session, _connection,
            Content, _worldCursorService, _localizer, _settings, mainWindow, _activeTheme, _audio,
            changelog);

        _connectionWatch = new ConnectionWatch(_session, _router, _localizer);

        _connection.Subscribe<OfflineModeStartedEvent>(_connectionWatch.ReportOfflineMode);
        _connection.Subscribe<DisconnectedEvent>(_connectionWatch.ReportLostConnection);

        if (IsDebugModeOn())
        {
            _profileLauncher = new ProfileLauncher(_connection, _session, Content, _router, ServerStore);
        }

        _router.SetupCurrentScene(new MainMenuPayload(ThemeNotice: themeNotice, IsContentMissing: _isContentMissing));

        if (ReadArgumentValue(LaunchProfileArgument) is { } profileName)
        {
            StartProfileLaunch(profileName);
        }
    }

    public override void _Ready()
    {
        GetViewport().GuiFocusChanged += PlaceCaretAtEnd;
        AddChild(new TrackpadScroll { Name = nameof(TrackpadScroll) });

        _debugOverlay.Setup(_connection);

        AddChild(_debugOverlay);

        if (ReadArgumentValue(CrowdBenchmarkArgument) is { } benchmarkSettings)
        {
            StartCrowdBenchmark(benchmarkSettings);
        }

        if (OS.GetCmdlineUserArgs().Contains(ModelCacheMeasurementArgument))
        {
            StartModelCacheMeasurement();
        }
    }

    public override void _Process(double delta)
    {
        _connection.Drain();
    }

    public override void _ExitTree()
    {
        _connection.Close();
    }

    public override void _Notification(int what)
    {
        if (what is (int)NotificationApplicationFocusOut or (int)NotificationApplicationFocusIn)
        {
            ReleaseModifierKeys();
        }
    }

    public void StartProfileLaunch(string profileName)
    {
        if (_profileLauncher == null)
        {
            return;
        }

        if (_isContentMissing)
        {
            Log.Error($"launch profile {profileName} needs the content in {Content.ContentRoot}");

            return;
        }

        if (GetTree().CurrentScene is not MainMenuScene)
        {
            Log.Error($"launch profile {profileName} can start only from the main menu");

            return;
        }

        var path = ProjectSettings.GlobalizePath($"{LaunchProfileFolderPath}/{profileName}.json");

        if (LaunchProfile.Read(path) is not { } profile)
        {
            Log.Error($"launch profile {profileName} could not be read from {path}");

            return;
        }

        _profileLauncher.Launch(profile);
    }

    private void StartCrowdBenchmark(string text)
    {
        if (!IsDebugModeOn())
        {
            Log.Error($"{CrowdBenchmarkArgument} needs {DebugModeArgument}");

            GetTree().Quit(1);

            return;
        }

        if (CrowdSettings.ParseScenes(text) is not { } scenes)
        {
            Log.Error($"{CrowdBenchmarkArgument} {text} is not valid, "
                      + "for example: count=300,seed=1,area=circle,radius=20,walkers=50;count=300,effects=true");

            GetTree().Quit(1);

            return;
        }

        _debugOverlay.RunCrowdBenchmarkOnWorldEntry(scenes);
    }

    private void StartModelCacheMeasurement()
    {
        if (!IsDebugModeOn())
        {
            Log.Error($"{ModelCacheMeasurementArgument} needs {DebugModeArgument}");

            GetTree().Quit(1);

            return;
        }

        AddChild(ModelCacheMeasurement.Create(Content));
    }

    private static string? ReadArgumentValue(string argument)
    {
        var arguments = OS.GetCmdlineUserArgs();
        var index = Array.IndexOf(arguments, argument);

        if (index < 0)
        {
            return null;
        }

        if (index + 1 < arguments.Length)
        {
            return arguments[index + 1];
        }

        Log.Error($"{argument} needs a value");

        return null;
    }

    private static bool IsDebugModeOn()
    {
        return OS.IsDebugBuild() || OS.GetCmdlineUserArgs().Contains(DebugModeArgument);
    }

    private static string ReadContentFolder()
    {
        var folder =
            ProjectSettings.GlobalizePath((string)ProjectSettings.GetSettingWithOverride(ContentFolderSetting));

        var baseFolder = OS.HasFeature("macos") ? OS.GetUserDataDir() : OS.GetExecutablePath().GetBaseDir();

        return Path.Combine(baseFolder, folder);
    }

    private static string? ReadModelCacheRoot()
    {
        var name = ProjectSettings.GetSetting(UserFolderNameSetting).AsString();
        var cacheFolder = OS.GetCacheDir();
        var root = cacheFolder.PathJoin(name);

        if (Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)))
            != Path.TrimEndingDirectorySeparator(Path.GetFullPath(cacheFolder)))
        {
            Log.Error($"{UserFolderNameSetting} \"{name}\" does not name a folder in {cacheFolder}, "
                      + "the client runs without the model cache");

            return null;
        }

        return root;
    }

    private static void ReleaseModifierKeys()
    {
        foreach (var key in ModifierKeys)
        {
            if (Input.IsKeyPressed(key))
            {
                Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = false });
            }
        }
    }

    private static void PlaceCaretAtEnd(Control control)
    {
        if (control is LineEdit edit)
        {
            edit.CaretColumn = edit.Text.Length;
        }
    }
}
