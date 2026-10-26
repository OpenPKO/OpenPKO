using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Characters;
using Top.Client.Features.MainMenu.Servers;
using Top.Client.Features.World;
using Top.Client.Messages.Inventory.Data;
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

        await SwitchMap(world, EnterOnBoat(StartMapName, StartPlayerId, StartBoatId, SameMapPosition));

        AssertOnlyBoatInWorld(world, StartBoatId, SameMapPosition);
        AssertMainCharacterDiesWithTitle(world, StartBoatId, ShipSunkTitle);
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

        _connection.Publish(new CharacterAttributesChangedEvent(StartBoatId, AttributeChangeReason.Regeneration,
            new ChangedAttributes { Health = 0 }));

        AssertThat(world.CharacterRegistry.Find(StartBoatId)!.IsDead).IsTrue();
        AssertThat(world.Hud.DeathWindow.Center.Visible).IsTrue();
        AssertThat(world.Hud.DeathWindow.Frame.TitleLabel.Text).IsEqual(ShipSunkTitle);
    }

    [TestCase]
    public async Task Initial_attribute_sync_with_zero_health_does_not_kill_the_main_character()
    {
        var world = await EnterWorld(EnterOnBoat(StartMapName, StartPlayerId, StartBoatId, StartPosition));

        _connection.Publish(new CharacterAttributesChangedEvent(StartBoatId, AttributeChangeReason.Initial,
            new ChangedAttributes { Health = 0 }));

        AssertThat(world.CharacterRegistry.Find(StartBoatId)!.IsDead).IsFalse();
        AssertThat(world.Hud.DeathWindow.Center.Visible).IsFalse();
    }

    [TestCase]
    public async Task Attribute_sync_with_zero_health_after_a_killing_hit_does_not_open_the_death_window_again()
    {
        var world = await EnterWorld(EnterOnBoat(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var diedCount = 0;

        world.PlayerDied += () => diedCount++;

        AssertMainCharacterDiesWithTitle(world, StartBoatId, ShipSunkTitle);

        _connection.Publish(new CharacterAttributesChangedEvent(StartBoatId, AttributeChangeReason.Combat,
            new ChangedAttributes { Health = 0 }));

        AssertThat(diedCount).IsEqual(1);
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
