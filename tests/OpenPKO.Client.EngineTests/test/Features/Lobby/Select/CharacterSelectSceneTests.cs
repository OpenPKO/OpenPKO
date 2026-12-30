using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Lobby.Create;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Features.MainMenu.Login;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Account.Data;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Lobby.Select;

[TestSuite]
[RequireGodotRuntime]
public class CharacterSelectSceneTests
{
    private const int LanceTypeId = 1;

    private const int CarsiseTypeId = 2;

    private const int SlotCap = 3;

    private const string CreationSceneModelPath = "models/scene/login03.glb";

    private const string CapsuleName = "Capsule";

    private const double LoadSecondsLimit = 120;

    private const int SceneChangeFrames = 2;

    private const string MapName = "garner";

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private FakeServerConnection _connection = null!;

    private Session _session = null!;

    private ServerStore _serverStore = null!;

    private string? _emptyFolder;

    [BeforeTest]
    public void StartFromEmptyScene()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _runnerScene = _tree.CurrentScene;

        var emptyScene = new Node();

        _tree.Root.AddChild(emptyScene);
        _tree.CurrentScene = emptyScene;

        _connection = new FakeServerConnection();
        _session = new Session
        {
            CurrentServer = new ServerEntry { Name = "Test", Host = "127.0.0.1", Port = ServerEntry.DefaultPort },
        };
        _serverStore = new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
            Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));

        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
    }

    [AfterTest]
    public async Task RestoreRunnerScene()
    {
        await WaitForFrames(SceneChangeFrames);

        if (_tree.CurrentScene != _runnerScene)
        {
            _tree.CurrentScene?.Free();
        }

        _tree.CurrentScene = _runnerScene;

        if (_emptyFolder != null)
        {
            Directory.Delete(_emptyFolder, recursive: true);

            _emptyFolder = null;
        }
    }

    [TestCase]
    public async Task Missing_model_shows_the_capsule_and_the_other_stands_are_complete()
    {
        var content = CreateColdContent();
        var missingModelTypeId = await FindCreatureWithMissingModel(content);
        var router = CreateRouter(content);

        var firstFrame = await LogInAndOpenSelect(router, CreateSlot(LanceTypeId), CreateSlot(missingModelTypeId),
            CreateSlot(CarsiseTypeId));

        AssertThat(firstFrame).IsEqual(new[] { StandShows.Body, StandShows.Capsule, StandShows.Body });
    }

    [TestCase]
    public async Task With_shadow_quality_off_the_characters_on_the_stands_cast_no_shadows()
    {
        var settings = CreateSettings();

        settings.ChangeShadowQuality(ShadowQuality.Off);

        var router = CreateRouter(CreateColdContent(), settings);

        await LogInAndOpenSelect(router, CreateSlot(LanceTypeId), CreateSlot(CarsiseTypeId));

        var scene = (CharacterSelectScene)_tree.CurrentScene;
        var stands = scene.Stands.GetChildren().OfType<CharacterStand>().Where(stand => stand.IsOccupied).ToList();

        await WaitUntil(() => stands.All(stand => StandMeshes(stand).Any()));

        AssertThat(stands.SelectMany(StandMeshes).Select(mesh => mesh.CastShadow).Distinct())
            .ContainsExactly(GeometryInstance3D.ShadowCastingSetting.Off);
    }

    [TestCase]
    public async Task Failed_table_read_logs_one_error_and_the_select_screen_shows_placeholders()
    {
        using var log = new CaptureLog();

        _emptyFolder = Directory.CreateTempSubdirectory().FullName;

        var router = CreateRouter(new ServerContent(_emptyFolder));

        var firstFrame = await LogInAndOpenSelect(router, CreateSlot(LanceTypeId), CreateSlot(CarsiseTypeId));

        AssertThat(firstFrame).IsEqual(new[] { StandShows.Placeholder, StandShows.Placeholder, StandShows.Nothing });
        AssertThat(log.Errors.Count).OverrideFailureMessage(string.Join("\n", log.Errors)).IsEqual(1);
    }

    [TestCase]
    public async Task Every_stand_body_shows_in_the_first_frame_after_login_and_after_the_world()
    {
        var content = CreateColdContent();
        var router = CreateRouter(content);
        var slots = new[] { CreateSlot(LanceTypeId), CreateSlot(CarsiseTypeId) };

        var loginFrame = await LogInAndOpenSelect(router, slots);

        AssertThat(loginFrame).IsEqual(new[] { StandShows.Body, StandShows.Body, StandShows.Nothing });
        await AssertDefaultPartsInMemory(content);

        await EnterWorld(router, slots[0]);

        var firstFrame = await OpenSelect(() => _connection.Publish(new PlayEndedEvent(slots, SlotCap)));

        AssertThat(firstFrame).IsEqual(new[] { StandShows.Body, StandShows.Body, StandShows.Nothing });
    }

    [TestCase]
    public async Task Second_login_reply_while_the_files_load_is_ignored()
    {
        using var log = new CaptureLog();
        var router = CreateRouter(CreateColdContent());

        await PressLogIn(router);

        var firstFrame = await OpenSelect(() =>
        {
            _connection.Publish(new LoginSucceededEvent([CreateSlot(LanceTypeId)], SlotCap, hasSecurityCode: false));
            _connection.Publish(new LoginSucceededEvent([CreateSlot(LanceTypeId), CreateSlot(CarsiseTypeId)],
                SlotCap, hasSecurityCode: false));
        });

        AssertThat(firstFrame).IsEqual(new[] { StandShows.Body, StandShows.Nothing, StandShows.Nothing });
        AssertThat(log.Messages.Count(message => message.StartsWith("logged in to"))).IsEqual(1);
    }

    [TestCase]
    public async Task The_creation_scene_loads_into_memory_while_the_select_screen_has_a_free_slot()
    {
        var content = CreateColdContent();
        var router = CreateRouter(content);

        await LogInAndOpenSelect(router, CreateSlot(LanceTypeId));
        await WaitUntil(() => IsCreationSceneInMemory(content));

        AssertThat(IsCreationSceneInMemory(content)).IsTrue();
    }

    [TestCase]
    public async Task Track_1_plays_from_the_login_screen_through_character_select_and_create_character()
    {
        var audio = TestAudioSystem.Create();
        var router = CreateRouter(CreateColdContent(), audio: audio);

        try
        {
            await PressLogIn(router);

            AssertThat(audio.MusicTrack).IsEqual(AudioSystem.LoginTrack);

            var characters = new[] { CreateSlot(LanceTypeId) };

            await OpenSelect(() =>
                _connection.Publish(new LoginSucceededEvent(characters, SlotCap, hasSecurityCode: false)));

            AssertThat(audio.MusicTrack).IsEqual(AudioSystem.LoginTrack);
            AssertThat(audio.MusicFade).IsNotEqual(MusicFade.FadingOut);

            router.GoToCharacterCreation(new CharacterSelectPayload(characters, SlotCap, HasSecurityCode: false));

            await WaitForFrames(SceneChangeFrames);

            AssertThat(_tree.CurrentScene).IsInstanceOf<CharacterCreationScene>();
            AssertThat(audio.MusicTrack).IsEqual(AudioSystem.LoginTrack);
            AssertThat(audio.MusicFade).IsNotEqual(MusicFade.FadingOut);
        }
        finally
        {
            audio.Free();
        }
    }

    private static bool IsCreationSceneInMemory(ServerContent content)
    {
        if (content.ModelFactory.Instantiate(CreationSceneModelPath) is not { } model)
        {
            return false;
        }

        model.Free();

        return true;
    }

    private static async Task AssertDefaultPartsInMemory(ServerContent content)
    {
        var characters = await content.TableReader.ReadCharacters();
        var rigs = await content.TableReader.ReadRigs();
        var items = await content.TableReader.ReadItems();
        var playerEntries = characters.Where(entry => entry is { StartingStats: not null, Body: PlayerBody }).ToList();

        AssertThat(playerEntries).HasSize(4);

        foreach (var entry in playerEntries)
        {
            rigs.TryGetById(entry.Body.RigId, out var rig);

            var partPaths = ((PlayerBody)entry.Body).DefaultItemIds.Values
                .Select(id => items.TryGetById(id, out var item) ? item.ModelPathFor(entry.Body.RigId) : null)
                .OfType<string>()
                .Where(path => File.Exists(Path.Combine(content.ContentRoot.Folder, path)))
                .ToList();

            AssertThat(content.ModelFactory.FindRigBake(rig!)).IsNotNull();
            AssertThat(partPaths).IsNotEmpty();

            foreach (var path in partPaths)
            {
                AssertThat(AutoFree(content.ModelFactory.InstantiateBaked(path, rig!.SkeletonPath)!))
                    .OverrideFailureMessage($"{path} of type {entry.Id} is not in memory").IsNotNull();
            }
        }
    }

    private static ServerContent CreateColdContent()
    {
        return new ServerContent(TestContent.ServerContent.ContentRoot.Folder);
    }

    private SceneRouter CreateRouter(ServerContent content, ClientSettings? settings = null,
        AudioSystem? audio = null)
    {
        settings ??= CreateSettings();

        var mainWindow = AutoFree(new MainWindow())!;
        mainWindow.Setup(settings, _tree.Root, isVsyncDisabledForRun: false, areFpsLimitsIgnored: false);

        return new SceneRouter(_tree, _serverStore, _session, _connection, content,
            new WorldCursorService(new CursorSkin()), new Localizer("en"), settings, mainWindow,
            new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders), audio ?? TestAudioSystem.Shared, []);
    }

    private static ClientSettings CreateSettings()
    {
        return new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
    }

    private static CharacterSlot CreateSlot(int typeId)
    {
        return new CharacterSlot($"Type{typeId}", "Newbie", 1, typeId, new CharacterLook(0, []));
    }

    private static async Task<int> FindCreatureWithMissingModel(ServerContent content)
    {
        var characters = await content.TableReader.ReadCharacters();
        var entry = characters.FirstOrDefault(candidate => candidate.Body is CreatureBody { ModelPath.Length: > 0 } body
                                                           && !File.Exists(Path.Combine(content.ContentRoot.Folder,
                                                               body.ModelPath)));

        AssertThat(entry).OverrideFailureMessage("the converted content has no creature with a missing model")
            .IsNotNull();

        return entry!.Id;
    }

    private async Task<StandShows[]> LogInAndOpenSelect(SceneRouter router, params CharacterSlot[] characters)
    {
        await PressLogIn(router);

        return await OpenSelect(() =>
            _connection.Publish(new LoginSucceededEvent(characters, SlotCap, hasSecurityCode: false)));
    }

    private async Task PressLogIn(SceneRouter router)
    {
        router.GoToMainMenu(new MainMenuPayload());

        await WaitForFrames(SceneChangeFrames);

        var login = _tree.CurrentScene.FindChildren("*", owned: false).OfType<LoginScreen>().Single();

        login.AccountEdit.Text = "tester";
        login.PasswordEdit.Text = "password";
        login.LogInButton.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private async Task EnterWorld(SceneRouter router, CharacterSlot character)
    {
        var state = new CharacterState(1, CharacterControlType.Player, character.TypeId, character.Name,
            System.Numerics.Vector2.Zero, 0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0,
            0, 0, 4.8f, null, null, 1, character.Name);

        router.GoToWorld(new WorldPayload(new MapEnteredEvent(MapName, EnterType.Edge, state, new BagSync(null, []),
            isBagLocked: false, [], [], state.WorldId)));

        await WaitForFrames(SceneChangeFrames);

        var world = (WorldScene)_tree.CurrentScene;

        await WaitUntil(() => !world.LoadingScreen.Visible);

        AssertThat(world.LoadingScreen.Visible).OverrideFailureMessage(
            $"the world did not load in {LoadSecondsLimit} s").IsFalse();
    }

    private async Task<StandShows[]> OpenSelect(Action open)
    {
        StandShows[]? firstFrame = null;

        void WatchReady(Node node)
        {
            if (node is CharacterSelectScene scene)
            {
                scene.Ready += () => firstFrame = ReadStands(scene);
            }
        }

        _tree.NodeAdded += WatchReady;

        try
        {
            open();

            await WaitUntil(() => firstFrame != null);
        }
        finally
        {
            _tree.NodeAdded -= WatchReady;
        }

        AssertThat(firstFrame).OverrideFailureMessage($"the select screen did not open in {LoadSecondsLimit} s")
            .IsNotNull();

        return firstFrame!;
    }

    private static StandShows[] ReadStands(CharacterSelectScene scene)
    {
        return scene.Stands.GetChildren().OfType<CharacterStand>().Select(ReadStand).ToArray();
    }

    private static IEnumerable<GeometryInstance3D> StandMeshes(CharacterStand stand)
    {
        return stand.FindChildren("*", nameof(GeometryInstance3D), owned: false)
            .Cast<GeometryInstance3D>()
            .Where(mesh => mesh != stand.Placeholder);
    }

    private static StandShows ReadStand(CharacterStand stand)
    {
        var meshes = stand.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .Where(mesh => mesh != stand.Placeholder && mesh.IsVisibleInTree())
            .ToList();

        return stand switch
        {
            { IsOccupied: false } => StandShows.Nothing,
            { Placeholder.Visible: true } => StandShows.Placeholder,
            _ when meshes.Any(mesh => mesh.Name == CapsuleName) => StandShows.Capsule,
            _ when meshes.Count > 0 => StandShows.Body,
            _ => StandShows.NameOnly,
        };
    }

    private async Task WaitUntil(Func<bool> isDone)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(LoadSecondsLimit * Stopwatch.Frequency);

        while (!isDone() && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }
    }

    private async Task WaitForFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private enum StandShows
    {
        Nothing,
        NameOnly,
        Placeholder,
        Capsule,
        Body,
    }
}
