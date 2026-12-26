using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Logging;

namespace OpenPKO.Client.Tools.Launch;

public class ProfileLauncher(
    IServerConnection connection,
    Session session,
    ServerContent content,
    SceneRouter router,
    ServerStore serverStore)
{
    private readonly List<IDisposable> _subscriptions = [];

    private LoginSucceededEvent? _loginReply;

    private CancellationTokenSource? _launch;

    private bool IsLaunching => _subscriptions.Count > 0;

    public void Launch(LaunchProfile profile)
    {
        if (IsLaunching || connection.IsOpen)
        {
            Log.Error($"launch profile for {profile.CharacterName} did not start, a connection is already open");

            return;
        }

        _launch = new CancellationTokenSource();

        _subscriptions.Add(connection.Subscribe<LoginSucceededEvent>(login => BeginPlay(profile, login)));
        _subscriptions.Add(connection.Subscribe<LoginFailedEvent>(failed =>
            Fail($"the server refused the log in with code {failed.Code}")));
        _subscriptions.Add(connection.Subscribe<BeginPlayFailedEvent>(failed =>
            Fail($"the server refused to let {profile.CharacterName} enter with code {failed.Code}")));
        _subscriptions.Add(connection.Subscribe<MapEnteredEvent>(entered => GoToWorld(profile, entered)));
        _subscriptions.Add(connection.Subscribe<DisconnectedEvent>(disconnected =>
            Fail($"the connection was lost ({disconnected.Reason})")));

        Log.Info($"launch profile: logging in to {profile.Host}:{profile.Port} as {profile.Account}");

        connection.Connect(profile.Host, profile.Port, isEncrypted: true);
        connection.Send(new LogInCommand(profile.Account, profile.Password));
    }

    private async void BeginPlay(LaunchProfile profile, LoginSucceededEvent login)
    {
        if (_launch is not { } launch)
        {
            return;
        }

        var index = login.Characters.ToList().FindIndex(character => character.Name == profile.CharacterName);

        if (index < 0)
        {
            var names = string.Join(", ", login.Characters.Select(character => character.Name));

            Fail($"the account {profile.Account} has no character named {profile.CharacterName}, only: {names}");

            return;
        }

        _loginReply = login;

        var cancellationToken = launch.Token;

        await CharacterSelectScene.LoadFiles(content, login.Characters, cancellationToken);

        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        connection.Send(new BeginPlayCommand(index));
    }

    private void GoToWorld(LaunchProfile profile, MapEnteredEvent entered)
    {
        var loginReply = _loginReply;

        Stop();

        connection.PauseDrain();

        session.CurrentServer = serverStore.Entries.FirstOrDefault(entry =>
                                    entry.Host == profile.Host && entry.Port == profile.Port)
                                ?? serverStore.Add($"{profile.Host}:{profile.Port}", profile.Host, profile.Port);
        session.CurrentAccountName = profile.Account;
        session.CurrentLogin = loginReply;

        router.GoToWorld(new WorldPayload(entered));
    }

    private void Fail(string reason)
    {
        Stop();

        connection.Close();

        Log.Error($"launch profile failed: {reason}");

        router.GoToMainMenu(new MainMenuPayload());
    }

    private void Stop()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();

        _loginReply = null;

        _launch?.Cancel();
        _launch?.Dispose();
        _launch = null;
    }
}
