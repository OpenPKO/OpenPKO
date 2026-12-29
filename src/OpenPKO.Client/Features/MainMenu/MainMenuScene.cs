using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Features.MainMenu.Changelog;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Messages;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.MainMenu;

public partial class MainMenuScene : Node
{
    private const double FadeSeconds = 0.15;

    private ServerStore _serverStore = null!;

    private Session _session = null!;

    private IServerConnection _connection = null!;

    private SceneRouter _router = null!;

    private ServerContent _content = null!;

    private MainMenuPayload _payload = null!;

    private Localizer _localizer = null!;

    private AudioSystem _audio = null!;

    private Screen? _screen;

    private Tween? _fade;

    [Export] public Control ScreenSlot { get; set; } = null!;

    [Export] public Control SmallLogo { get; set; } = null!;

    [Export] public MessagePopup MessagePopup { get; set; } = null!;

    [Export] public ConfirmPopup ExitPopup { get; set; } = null!;

    [Export] public SettingsWindow SettingsWindow { get; set; } = null!;

    [Export] public VersionButton VersionButton { get; set; } = null!;

    [Export] public ChangelogWindow ChangelogWindow { get; set; } = null!;

    [Export] public Node3D LoginModel { get; set; } = null!;

    [Export] public PackedScene MainMenuScreen { get; set; } = null!;

    [Export] public PackedScene ServersScreen { get; set; } = null!;

    [Export] public PackedScene AccountsScreen { get; set; } = null!;

    [Export] public PackedScene LoginScreen { get; set; } = null!;

    [Export] public PackedScene MissingContentScreen { get; set; } = null!;

    public void Setup(ServerStore serverStore, Session session, IServerConnection connection,
        SceneRouter router, ServerContent content, MainMenuPayload payload, Localizer localizer,
        ClientSettings settings, MainWindow mainWindow, ActiveTheme activeTheme, AudioSystem audio,
        IReadOnlyList<ChangelogVersion> changelog)
    {
        _serverStore = serverStore;
        _session = session;
        _connection = connection;
        _router = router;
        _content = content;
        _payload = payload;
        _localizer = localizer;
        _audio = audio;

        SettingsWindow.Setup(settings, mainWindow, activeTheme, localizer);
        ChangelogWindow.Setup(changelog);
    }

    public override void _EnterTree()
    {
        MovePositionTracksToPlacedParts(LoginModel);
    }

    public override void _Ready()
    {
        ExitPopup.Confirmed += Quit;
        VersionButton.Pressed += ChangelogWindow.ShowNewestVersion;

        SetRenderPrioritiesInPartOrder(LoginModel);

        if (!_payload.IsContentMissing)
        {
            _audio.PlayMusic(AudioSystem.LoginTrack);
        }

        ShowStart();

        if (_payload.LostConnectionText is { } text)
        {
            MessagePopup.Open(_localizer.Text(Disconnection.TitleKey), text);
        }

        if (_payload.ThemeNotice is { } notice)
        {
            MessagePopup.Open(_localizer.Text("main-menu.theme-notice-title"), notice);
        }
    }

    private static void SetRenderPrioritiesInPartOrder(Node3D model)
    {
        var parts = model.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .Where(mesh => mesh.Mesh != null)
            .SelectMany(mesh => Enumerable.Range(0, mesh.Mesh.GetSurfaceCount())
                .Select(surface => mesh.Mesh.SurfaceGetMaterial(surface)))
            .Select(ReadPartMaterial)
            .OfType<PartMaterial>()
            .OrderBy(part => part.Part)
            .ThenBy(part => part.Subset)
            .ToList();

        for (var order = 0; order < parts.Count; order++)
        {
            parts[order].Material.RenderPriority = Math.Min((int)Material.RenderPriorityMin + order,
                (int)Material.RenderPriorityMax);
        }
    }

    private static void MovePositionTracksToPlacedParts(Node3D model)
    {
        foreach (var player in model.FindChildren("*", nameof(AnimationPlayer), owned: false).Cast<AnimationPlayer>())
        {
            if (player.GetNodeOrNull(player.RootNode) is not { } root)
            {
                continue;
            }

            foreach (var name in player.GetAnimationList())
            {
                var animation = player.GetAnimation(name);

                for (var track = 0; track < animation.GetTrackCount(); track++)
                {
                    MovePositionTrack(animation, track, root);
                }
            }
        }
    }

    private static void MovePositionTrack(Animation animation, int track, Node root)
    {
        var path = animation.TrackGetPath(track);

        if (animation.TrackGetType(track) != Animation.TrackType.Position3D
            || animation.TrackGetKeyCount(track) == 0
            || path.GetSubNameCount() > 0
            || root.GetNodeOrNull<Node3D>(path) is not { } part)
        {
            return;
        }

        var offset = part.Position - animation.TrackGetKeyValue(track, 0).AsVector3();

        if (offset.IsZeroApprox())
        {
            return;
        }

        for (var key = 0; key < animation.TrackGetKeyCount(track); key++)
        {
            animation.TrackSetKeyValue(track, key, animation.TrackGetKeyValue(track, key).AsVector3() + offset);
        }
    }

    private static PartMaterial? ReadPartMaterial(Material? material)
    {
        return material != null && Naming.TryParseMaterial(material.ResourceName, out var part, out var subset)
            ? new PartMaterial(material, part, subset)
            : null;
    }

    private void ShowStart()
    {
        if (_payload.IsContentMissing)
        {
            ShowMissingContent();

            return;
        }

        if (_connection.IsLost)
        {
            ShowServers();

            return;
        }

        if (_session.CurrentServer is not { } server)
        {
            ShowMenu();

            return;
        }

        ShowLogin(server, FindAccountNameToFill(server));
    }

    private void ShowMissingContent()
    {
        ShowScreen<MissingContentScreen>(MissingContentScreen, showsLogo: true, screen =>
        {
            screen.Setup(_content.ContentRoot.Folder);

            screen.ExitPressed += AskToQuit;
        });
    }

    private void ShowMenu()
    {
        ShowScreen<Menu.MainMenuScreen>(MainMenuScreen, showsLogo: false, screen =>
        {
            screen.Setup(_serverStore.LastServer);

            screen.ContinuePressed += Continue;
            screen.OnlinePressed += ShowServers;
            screen.SettingsPressed += ShowSettings;
            screen.ExitPressed += AskToQuit;
        });
    }

    private void ShowSettings()
    {
        ChangelogWindow.Hide();
        SettingsWindow.Show();
    }

    private void Continue()
    {
        if (_serverStore.LastServer is not { LastAccount: { } account } server)
        {
            return;
        }

        _session.CurrentServer = server;

        ShowLogin(server, account.Name);
    }

    private void LeaveLogin(ServerEntry server)
    {
        if (HasAccountsStep(server))
        {
            ShowAccounts(server);
        }
        else
        {
            ShowServers();
        }
    }

    private void ShowServers()
    {
        ShowScreen<ServersScreen>(ServersScreen, showsLogo: true, screen =>
        {
            screen.Setup(_serverStore, _localizer);

            screen.Closed += ShowMenu;
            screen.ServerChosen += () => ChooseServer(screen);
        });
    }

    private void ChooseServer(ServersScreen screen)
    {
        if (screen.ChosenServer is not { } server)
        {
            return;
        }

        _session.CurrentServer = server;

        if (HasAccountsStep(server))
        {
            ShowAccounts(server);
        }
        else
        {
            ShowLogin(server, FindAccountNameToFill(server));
        }
    }

    private static bool HasAccountsStep(ServerEntry server)
    {
        return server.Accounts.Count > 1;
    }

    private static string FindAccountNameToFill(ServerEntry server)
    {
        if (server.LastAccount is { } lastAccount)
        {
            return lastAccount.Name;
        }

        return server.Accounts.Count == 1 ? server.Accounts[0].Name : string.Empty;
    }

    private void ShowAccounts(ServerEntry server)
    {
        ShowScreen<Accounts.AccountsScreen>(AccountsScreen, showsLogo: true, screen =>
        {
            screen.Setup(_serverStore, server, _localizer);

            screen.Closed += ShowServers;
            screen.AccountChosen += name => ShowLogin(server, name);
            screen.NewAccountChosen += () => ShowLogin(server, string.Empty);
        });
    }

    private void ShowLogin(ServerEntry server, string accountName)
    {
        ShowScreen<Login.LoginScreen>(LoginScreen, showsLogo: true, screen =>
        {
            screen.Setup(_connection, _content, server, accountName, _localizer);

            screen.Closed += () => LeaveLogin(server);
            screen.LoggedIn += () => CompleteLogin(server, screen);
        });
    }

    private void CompleteLogin(ServerEntry server, Login.LoginScreen screen)
    {
        if (screen.Login is not { } login)
        {
            return;
        }

        _serverStore.RememberLogin(server, screen.AccountName, DateTime.UtcNow);

        _session.CurrentAccountName = screen.AccountName;
        _session.CurrentLogin = login;

        _router.GoToCharacterSelect(new CharacterSelectPayload(login.Characters, login.SlotCap, login.HasSecurityCode));

        _ = CharacterSelectScene.WarmModelCache(_content);
    }

    private void AskToQuit()
    {
        ExitPopup.Open(_localizer.Text("main-menu.exit.title"), _localizer.Text("main-menu.exit.question"),
            _localizer.Text("main-menu.exit.confirm"), isDestructive: false);
    }

    private void Quit()
    {
        GetTree().Quit();
    }

    private void ShowScreen<TScreen>(PackedScene packed, bool showsLogo, Action<TScreen> setup)
        where TScreen : Screen
    {
        if (packed?.Instantiate() is not TScreen screen)
        {
            Log.Error($"the main menu was handed a scene that is not a {typeof(TScreen).Name}");

            return;
        }

        setup(screen);

        GetViewport().GuiReleaseFocus();

        _fade?.Kill();

        FreeLeavingScreens();

        var leaving = _screen;

        _screen = screen;

        screen.Modulate = Colors.Transparent;

        ScreenSlot.AddChild(screen);

        _fade = CreateTween().SetParallel();

        _fade.TweenProperty(screen, "modulate:a", 1f, FadeSeconds);
        _fade.TweenProperty(SmallLogo, "modulate:a", showsLogo ? 1f : 0f, FadeSeconds);

        if (leaving is null)
        {
            return;
        }

        leaving.ProcessMode = ProcessModeEnum.Disabled;

        _fade.TweenProperty(leaving, "modulate:a", 0f, FadeSeconds);
        _fade.Chain().TweenCallback(Callable.From(leaving.QueueFree));
    }

    private void FreeLeavingScreens()
    {
        foreach (var child in ScreenSlot.GetChildren())
        {
            if (child != _screen)
            {
                child.QueueFree();
            }
        }
    }

    private record PartMaterial(Material Material, uint Part, int Subset);
}
