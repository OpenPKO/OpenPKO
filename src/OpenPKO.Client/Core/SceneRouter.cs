using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Features.Lobby.Create;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Features.MainMenu.Changelog;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Tools;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Logging;

namespace OpenPKO.Client.Core;

public class SceneRouter(
    SceneTree tree,
    ServerStore serverStore,
    Session session,
    IServerConnection connection,
    ServerContent content,
    WorldCursorService worldCursorService,
    Localizer localizer,
    ClientSettings settings,
    MainWindow mainWindow,
    ActiveTheme activeTheme,
    AudioSystem audio,
    IReadOnlyList<ChangelogVersion> changelog)
{
    private const string MainMenuScenePath = "res://Features/MainMenu/MainMenuScene.tscn";

    private const string CharacterSelectScenePath = "res://Features/Lobby/Select/CharacterSelectScene.tscn";

    private const string CharacterCreationScenePath = "res://Features/Lobby/Create/CharacterCreationScene.tscn";

    private const string WorldScenePath = "res://Features/World/WorldScene.tscn";

    public void SetupCurrentScene(MainMenuPayload payload)
    {
        Node? scene = tree.CurrentScene;

        if (scene == null)
        {
            return;
        }

        switch (scene)
        {
            case MainMenuScene mainMenu:
                SetupMainMenu(mainMenu, payload);
                break;
            case MapViewer viewer:
                viewer.Setup(content);
                break;
        }
    }

    public void GoToMainMenu(MainMenuPayload payload)
    {
        GoTo<MainMenuScene>(MainMenuScenePath, scene => SetupMainMenu(scene, payload));
    }

    public void GoToCharacterSelect(CharacterSelectPayload payload)
    {
        GoTo<CharacterSelectScene>(CharacterSelectScenePath,
            scene => scene.Setup(session, connection, content, this, payload, localizer, settings, audio));
    }

    public void GoToCharacterCreation(CharacterSelectPayload returnPayload)
    {
        GoTo<CharacterCreationScene>(CharacterCreationScenePath,
            scene => scene.Setup(session, connection, content, this, returnPayload, localizer));
    }

    public void GoToWorld(WorldPayload payload)
    {
        var server = session.CurrentServer
                     ?? throw new InvalidOperationException("the world needs the server of the session");

        GoTo<WorldScene>(WorldScenePath,
            scene => scene.Setup(session, connection, content, this, payload, worldCursorService, localizer,
                settings, mainWindow, activeTheme, new SharedRandomSource(), serverStore.FindFolderPath(server),
                audio));
    }

    public void LeaveServer()
    {
        ForgetLogin();

        connection.Close();

        GoToMainMenu(new MainMenuPayload());
    }

    public void LeaveServer(string lostConnectionText)
    {
        ForgetLogin();

        connection.CloseAsLost();

        Callable.From(() => GoToMainMenu(new MainMenuPayload(lostConnectionText))).CallDeferred();
    }

    private void ForgetLogin()
    {
        session.CurrentAccountName = null;
        session.CurrentLogin = null;
    }

    private void SetupMainMenu(MainMenuScene scene, MainMenuPayload payload)
    {
        scene.Setup(serverStore, session, connection, this, content, payload, localizer, settings, mainWindow,
            activeTheme, audio, changelog);
    }

    private void GoTo<TScene>(string path, Action<TScene> setup, PackedScene? loaded = null) where TScene : Node
    {
        var packed = loaded ?? GD.Load<PackedScene>(path);
        var instance = packed?.Instantiate();

        // Without this, the garbage collector can free the packed scene while Instantiate still runs in the engine.
        GC.KeepAlive(packed);

        if (instance is not TScene scene)
        {
            Log.Error($"the scene at {path} did not open as a {typeof(TScene).Name}");

            return;
        }

        setup(scene);

        Error error = tree.ChangeSceneToNode(scene);

        if (error != Error.Ok)
        {
            Log.Error($"the scene at {path} did not become the current scene ({error})");

            scene.QueueFree();
        }
    }
}
