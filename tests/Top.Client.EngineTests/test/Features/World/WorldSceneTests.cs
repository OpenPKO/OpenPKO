using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Characters;
using Top.Client.Features.Characters.Movement;
using Top.Client.Features.MainMenu.Servers;
using Top.Client.Features.World;
using Top.Client.Messages.Inventory.Data;
using Top.Client.Messages.Play.Commands;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Client.UI.Cursors;
using Top.Client.UI.Localization;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.World;

[TestSuite]
[RequireGodotRuntime]
public class WorldSceneTests
{
    private const int LanceTypeId = 1;

    private const int Ship01TypeId = 301;

    private const int ShipId = 11;

    private const int BowPartId = 115;

    private const string StartMapName = "garner";

    private const string OtherMapName = "magicsea";

    private const string PlayerName = "Sailor";

    private const string BoatName = "Seawind";

    private const uint StartPlayerId = 1;

    private const uint StartBoatId = 2;

    private const uint OtherMapPlayerId = 11;

    private const uint OtherMapBoatId = 12;

    private const uint AttackerId = 99;

    private const uint StrangerId = 21;

    private const string StrangerName = "Drifter";

    private const string RestAction = "rest";

    private const string MoveAction = "move";

    private const double SitIntervalSeconds = 0.6;

    private const float ClickWidthShare = 0.55f;

    private const string ShipSunkTitle = "Ship sunk";

    private const string ReviveTitle = "Revive";

    private const double LoadSecondsLimit = 120;

    private const int SceneChangeFrames = 2;

    private static readonly System.Numerics.Vector2 StartPosition = new System.Numerics.Vector2(2300f, 2900f);

    private static readonly System.Numerics.Vector2 SameMapPosition = new System.Numerics.Vector2(2350f, 2950f);

    private static readonly System.Numerics.Vector2 OtherMapPosition = new System.Numerics.Vector2(60f, 2900f);

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private FakeServerConnection _connection = null!;

    [BeforeTest]
    public void StartFromEmptyScene()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _runnerScene = _tree.CurrentScene;

        var emptyScene = new Node();

        _tree.Root.AddChild(emptyScene);
        _tree.CurrentScene = emptyScene;

        _connection = new FakeServerConnection();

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
    }

    [TestCase]
    public async Task Map_entry_on_a_boat_on_the_same_map_keeps_the_boat_as_the_main_character()
    {
        var world = await EnterWorld(EnterOnBoat(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var diedCount = 0;

        await SwitchMap(world, EnterOnBoat(StartMapName, StartPlayerId, StartBoatId, SameMapPosition));

        world.PlayerDied += () => diedCount++;

        AssertOnlyBoatInWorld(world, StartBoatId, SameMapPosition);
        AssertMainCharacterDiesWithTitle(world, StartBoatId, ShipSunkTitle);

        _connection.Publish(new CharacterAttributesChangedEvent(StartBoatId, AttributeChangeReason.Combat,
            new ChangedAttributes { Health = 0 }));

        AssertThat(diedCount).IsEqual(1);
    }

    [TestCase]
    public async Task Map_entry_on_a_boat_on_a_different_map_makes_the_new_boat_the_main_character()
    {
        var world = await EnterWorld(EnterOnBoat(StartMapName, StartPlayerId, StartBoatId, StartPosition));

        await SwitchMap(world, EnterOnBoat(OtherMapName, OtherMapPlayerId, OtherMapBoatId, OtherMapPosition));

        AssertThat(world.Map.Entry.Name).IsEqual(OtherMapName);
        AssertThat(world.CharacterRegistry.Find(StartPlayerId)).IsNull();
        AssertThat(world.CharacterRegistry.Find(StartBoatId)).IsNull();
        AssertOnlyBoatInWorld(world, OtherMapBoatId, OtherMapPosition);
        AssertMainCharacterDiesWithTitle(world, OtherMapBoatId, ShipSunkTitle);
    }

    [TestCase]
    public async Task Map_entry_that_names_the_player_after_a_boat_makes_the_player_the_main_character()
    {
        var world = await EnterWorld(EnterOnBoat(StartMapName, StartPlayerId, StartBoatId, StartPosition));

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, SameMapPosition));

        AssertCharactersInWorld(world, StartPlayerId);
        AssertThat(world.Hud.BoatFrame.Visible).IsFalse();
        AssertThat(world.Hud.PlayerFrame.NameLabel.Text).IsEqual(PlayerName);
        AssertMainCharacterDiesWithTitle(world, StartPlayerId, ReviveTitle);
    }

    [TestCase]
    public async Task Attribute_sync_that_sets_the_boat_health_to_zero_sinks_the_boat_and_opens_the_death_window()
    {
        var world = await EnterWorld(EnterOnBoat(StartMapName, StartPlayerId, StartBoatId, StartPosition));

        _connection.Publish(new CharacterAttributesChangedEvent(StartBoatId, AttributeChangeReason.Initial,
            new ChangedAttributes { Health = 0 }));

        AssertThat(world.CharacterRegistry.Find(StartBoatId)!.IsDead).IsFalse();
        AssertThat(world.Hud.DeathWindow.Center.Visible).IsFalse();

        _connection.Publish(new CharacterAttributesChangedEvent(StartBoatId, AttributeChangeReason.Regeneration,
            new ChangedAttributes { Health = 0 }));

        AssertThat(world.CharacterRegistry.Find(StartBoatId)!.IsDead).IsTrue();
        AssertThat(world.Hud.DeathWindow.Center.Visible).IsTrue();
        AssertThat(world.Hud.DeathWindow.Frame.TitleLabel.Text).IsEqual(ShipSunkTitle);
    }

    [TestCase]
    public async Task Rest_key_on_foot_sends_the_sit_and_the_rest_key_again_sends_the_stand()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));

        PressRestKey(world);

        AssertThat(world.Player!.State.IsResting).IsTrue();

        PressRestKey(world);

        AssertThat(world.Player.State.IsResting).IsFalse();
        AssertThat(_connection.Sent.OfType<RestCommand>().Select(rest => rest.IsResting)).ContainsExactly(true,
            false);
        AssertThat(_connection.Sent.OfType<RestCommand>().Select(rest => rest.WorldId))
            .ContainsExactly(StartPlayerId, StartPlayerId);
    }

    [TestCase]
    public async Task Click_during_rest_sits_again_and_a_press_after_a_held_click_stands_up()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var size = world.GetViewport().GetVisibleRect().Size;
        var point = new Vector2(size.X * ClickWidthShare, size.Y / 2f);

        PressRestKey(world);
        await WaitForSeconds(SitIntervalSeconds);

        ClickMouse(world, point, isPressed: true);
        await WaitForSeconds(world.PlayerController.HoldDuration + world.PlayerController.FollowInterval * 2);

        AssertThat(world.Player!.State.IsResting).IsTrue();
        AssertThat(_connection.Sent.OfType<RestCommand>().Select(rest => rest.IsResting)).ContainsExactly(true,
            true);

        ClickMouse(world, point, isPressed: false);
        ClickMouse(world, point, isPressed: true);
        ClickMouse(world, point, isPressed: false);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.Player.State.IsResting).IsFalse();
        AssertThat(_connection.Sent.OfType<RestCommand>().Select(rest => rest.IsResting)).ContainsExactly(true,
            true, false);
    }

    [TestCase]
    public async Task Rest_key_on_a_boat_sends_nothing()
    {
        var world = await EnterWorld(EnterOnBoat(StartMapName, StartPlayerId, StartBoatId, StartPosition));

        PressRestKey(world);

        AssertThat(_connection.Sent.OfType<RestCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task Rest_notice_of_another_player_seats_and_stands_that_player()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var stranger = world.Player!.State with { WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId };

        _connection.Publish(new CharacterAppearedEvent(stranger, SeeType.New, null));
        _connection.Publish(new CharacterRestChangedEvent(StrangerId, 90, isResting: true));

        AssertThat(world.CharacterRegistry.Find(StrangerId)!.State.IsResting).IsTrue();

        _connection.Publish(new CharacterRestChangedEvent(StrangerId, 90, isResting: false));

        AssertThat(world.CharacterRegistry.Find(StrangerId)!.State.IsResting).IsFalse();
    }

    [TestCase]
    public async Task Move_notice_of_another_player_in_rest_stands_that_player_up()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var stranger = world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId, IsResting = true
        };

        _connection.Publish(new CharacterAppearedEvent(stranger, SeeType.New, null));
        _connection.Publish(new CharacterMovedEvent(StrangerId, [StartPosition, StartPosition + new System.Numerics.Vector2(4f, 0f)],
            MoveStates.None, null));

        AssertThat(world.CharacterRegistry.Find(StrangerId)!.State.IsResting).IsFalse();
    }

    [TestCase]
    public async Task Posture_notice_of_another_player_puts_that_player_in_the_posture_until_its_next_move()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var stranger = world.Player!.State with { WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId };
        var anchor = StartPosition + new System.Numerics.Vector2(1f, 0f);
        var posture = new CharacterPosture(30, 90, anchor, 50f);

        _connection.Publish(new CharacterAppearedEvent(stranger, SeeType.New, null));
        _connection.Publish(new CharacterPostureChangedEvent(StrangerId, posture));

        var character = world.CharacterRegistry.Find(StrangerId)!;

        AssertThat(character.State.Posture).IsNull();

        await WaitUntil(() => character.State.Posture != null);

        AssertThat(character.State.Posture).IsEqual(posture);
        AssertThat(character.Motion.MapPosition).IsEqual(new Vector2(anchor.X, anchor.Y));
        AssertThat(character.Position.Y).IsEqualApprox(50f, 0.001f);

        _connection.Publish(new CharacterMovedEvent(StrangerId, [StartPosition, StartPosition + new System.Numerics.Vector2(4f, 0f)],
            MoveStates.None, null));

        AssertThat(character.State.Posture).IsNull();
        AssertThat(_connection.Sent.OfType<PostureCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task Player_that_comes_into_view_in_a_posture_shows_in_it()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var posture = new CharacterPosture(31, 180, StartPosition + new System.Numerics.Vector2(0f, 1f), 50f);
        var stranger = world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId, Posture = posture
        };

        _connection.Publish(new CharacterAppearedEvent(stranger, SeeType.New, null));

        var character = world.CharacterRegistry.Find(StrangerId)!;
        AssertThat(character.Motion.MapPosition).IsEqual(new Vector2(posture.Position.X, posture.Position.Y));
        AssertThat(character.Position.Y).IsEqualApprox(50f, 0.001f);
    }

    private static void ClickMouse(WorldScene world, Vector2 position, bool isPressed)
    {
        if (isPressed)
        {
            Input.ActionPress(MoveAction);
        }
        else
        {
            Input.ActionRelease(MoveAction);
        }

        world.PlayerController._UnhandledInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = isPressed, Position = position, GlobalPosition = position
        });
    }

    private async Task WaitForSeconds(double seconds)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(seconds * Stopwatch.Frequency);

        await WaitUntil(() => Stopwatch.GetTimestamp() >= deadline);
    }

    private static void PressRestKey(WorldScene world)
    {
        world.GetViewport().PushInput(new InputEventAction { Action = RestAction, Pressed = true });
    }

    private static void AssertOnlyBoatInWorld(WorldScene world, uint boatId, System.Numerics.Vector2 position)
    {
        var boat = world.CharacterRegistry.Find(boatId)!;

        AssertCharactersInWorld(world, boatId);
        AssertThat(world.Nameplates.GetChildren().OfType<Nameplate>()).ContainsExactly(boat.Nameplate);
        AssertThat(world.Player!.IsInsideTree()).IsFalse();
        AssertThat(boat.Motion.MapPosition).IsEqual(new Vector2(position.X, position.Y));
        AssertThat(boat.Motion.IsMoving).IsFalse();
        AssertThat(world.Hud.BoatFrame.Visible).IsTrue();
        AssertThat(world.Hud.BoatFrame.NameLabel.Text).IsEqual(BoatName);
        AssertThat(world.Hud.PlayerFrame.NameLabel.Text).IsEqual(PlayerName);
    }

    private static void AssertCharactersInWorld(WorldScene world, params uint[] worldIds)
    {
        AssertThat(world.Characters.GetChildren().OfType<Character>().Select(character => character.State.WorldId))
            .ContainsExactly(worldIds);
    }

    private void AssertMainCharacterDiesWithTitle(WorldScene world, uint worldId, string title)
    {
        _connection.Publish(new CharacterHitEvent(worldId, AttackerId, 0,
            new HitResult(IsDead: true, new ChangedAttributes { Health = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null));

        AssertThat(world.Hud.DeathWindow.Center.Visible).IsTrue();
        AssertThat(world.Hud.DeathWindow.Frame.TitleLabel.Text).IsEqual(title);
    }

    private static MapEnteredEvent EnterOnBoat(string mapName, uint playerId, uint boatId,
        System.Numerics.Vector2 position)
    {
        return Enter(mapName, playerId, boatId, position, boatId);
    }

    private static MapEnteredEvent EnterOnFoot(string mapName, uint playerId, uint boatId,
        System.Numerics.Vector2 position)
    {
        return Enter(mapName, playerId, boatId, position, playerId);
    }

    private static MapEnteredEvent Enter(string mapName, uint playerId, uint boatId, System.Numerics.Vector2 position,
        uint mainCharacterId)
    {
        var player = new CharacterState(playerId, CharacterControlType.Player, LanceTypeId, PlayerName, position, 0, 0,
            0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, 1,
            PlayerName);
        var boat = new CharacterState(boatId, CharacterControlType.Player, Ship01TypeId, BoatName, position, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 2400, 2400, 900, 900, 0, 0, 0, 0, 0, 4.8f, null,
            new ShipLook(ShipId, BowPartId, 0), playerId, PlayerName);

        return new MapEnteredEvent(mapName, EnterType.Edge, player, new BagSync(null, []), isBagLocked: false, [],
            [boat], mainCharacterId);
    }

    private async Task<WorldScene> EnterWorld(MapEnteredEvent entered)
    {
        var session = new Session
        {
            CurrentServer = new ServerEntry { Name = "Test", Host = "127.0.0.1", Port = ServerEntry.DefaultPort },
        };
        var router = new SceneRouter(_tree,
            new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())), session, _connection,
            TestContent.ServerContent, new WorldCursorService(new CursorSkin()), new Localizer("en"),
            new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())));

        router.GoToWorld(new WorldPayload(entered));

        await WaitForFrames(SceneChangeFrames);

        var world = (WorldScene)_tree.CurrentScene;

        await WaitForPlacement(world, null, entered.MapName);

        return world;
    }

    private async Task SwitchMap(WorldScene world, MapEnteredEvent entered)
    {
        var previousPlayer = world.Player;

        _connection.Publish(entered);

        await WaitForPlacement(world, previousPlayer, entered.MapName);
    }

    private async Task WaitForPlacement(WorldScene world, Character? previousPlayer, string mapName)
    {
        bool IsPlaced() => world.Player != null && world.Player != previousPlayer && world.Hud.Visible;

        await WaitUntil(IsPlaced);

        AssertThat(IsPlaced()).OverrideFailureMessage(
            $"the world did not place the player on {mapName} in {LoadSecondsLimit} s").IsTrue();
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
}
