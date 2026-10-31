using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Characters;
using Top.Client.Features.Characters.Movement;
using Top.Client.Features.Combat;
using Top.Client.Features.Hud;
using Top.Client.Features.MainMenu.Servers;
using Top.Client.Features.World;
using Top.Client.Messages.Boats.Commands;
using Top.Client.Messages.Boats.Data;
using Top.Client.Messages.Boats.Events;
using Top.Client.Messages.Inventory.Commands;
using Top.Client.Messages.Inventory.Data;
using Top.Client.Messages.Inventory.Events;
using Top.Client.Messages.NpcDialog.Commands;
using Top.Client.Messages.Play.Commands;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Client.Rendering.Models.Animations;
using Top.Client.UI.Cursors;
using Top.Client.UI.Localization;
using Top.Client.UI.Theming;
using Top.Contracts;
using Top.Contracts.Tables.Rigs;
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

    private const uint BanditId = 31;

    private const int BanditTypeId = 93;

    private const int BanditHandle = 7;

    private const uint RaiderId = 32;

    private const int RaiderHandle = 8;

    private const int SwampChampionTypeId = 707;

    private const uint NearBossId = 33;

    private const int NearBossHandle = 9;

    private const uint FarBossId = 34;

    private const int FarBossHandle = 10;

    private const int BareHandSkillId = 25;

    private const int FightId = 1;

    private const int WaitingAction = 1;

    private const int FightWaitingAction = 4;

    private const double SwingTimeTolerance = 0.1;

    private const float BareHandSkillDistance = 1f;

    private const float ServerStepLength = 1.5f;

    private const float PathCellSize = 0.5f;

    private const string RestAction = "rest";

    private const string MoveAction = "move";

    private const double SitIntervalSeconds = 0.6;

    private const float ClickWidthShare = 0.55f;

    private const string ShipSunkTitle = "Ship sunk";

    private const string ReviveTitle = "Revive";

    private const int CargoCapacity = 4;

    private const int RumItemId = 3100;

    private const double LoadSecondsLimit = 120;

    private const int SceneChangeFrames = 2;

    private const int HoverFrames = 3;

    private static readonly System.Numerics.Vector2 StartPosition = new System.Numerics.Vector2(2300f, 2900f);

    private static readonly System.Numerics.Vector2 SameMapPosition = new System.Numerics.Vector2(2350f, 2950f);

    private static readonly System.Numerics.Vector2 OtherMapPosition = new System.Numerics.Vector2(60f, 2900f);

    private static readonly int[] BareHandActions = [7, 8, 9];

    private static readonly TimeSpan AttackTime = TimeSpan.FromMilliseconds(1000);

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private FakeServerConnection _connection = null!;

    private WorldCursorService _cursorService = null!;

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
    public async Task A_boat_that_the_server_sends_as_dead_is_alive_when_it_becomes_the_main_character()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var sunkBoat = Enter(StartMapName, StartPlayerId, StartBoatId, StartPosition, StartBoatId).Boats[0] with
        {
            LifeState = CharacterLifeState.Dying
        };

        _connection.Publish(new CharacterAppearedEvent(sunkBoat, SeeType.Switch, null));
        _connection.Publish(new MainCharacterChangedEvent(StartPlayerId, StartBoatId));
        _connection.Publish(new CharacterDisappearedEvent(StartPlayerId, SeeType.Switch));

        AssertThat(world.CharacterRegistry.Find(StartBoatId)!.IsDead).IsFalse();
    }

    [TestCase]
    public async Task A_repair_list_selection_sends_the_select_command_and_a_launch_list_selection_sends_the_launch()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));

        _connection.Publish(new DockListShownEvent(StrangerId, DockListType.Repair,
            [new DockBoat(BoatName, DockBoatState.Damaged)]));
        world.Hud.LaunchListWindow.LaunchButton.EmitSignal(BaseButton.SignalName.Pressed);
        _connection.Publish(new DockListShownEvent(StrangerId, DockListType.Launch,
            [new DockBoat(BoatName, DockBoatState.Ready)]));
        world.Hud.LaunchListWindow.LaunchButton.EmitSignal(BaseButton.SignalName.Pressed);

        var select = _connection.Sent.OfType<SelectDockBoatCommand>().Single();

        AssertThat(select.NpcId).IsEqual(StrangerId);
        AssertThat(select.ListType).IsEqual(DockListType.Repair);
        AssertThat(select.BoatIndex).IsEqual(0);
        AssertThat(_connection.Sent.OfType<LaunchBoatCommand>().Single().BoatIndex).IsEqual(0);
    }

    [TestCase]
    public async Task Cancel_of_a_harbor_list_asks_the_server_for_the_first_page_of_the_npc_dialog()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));

        _connection.Publish(new DockListShownEvent(StrangerId, DockListType.Supply,
            [new DockBoat(BoatName, DockBoatState.LowFuel)]));
        world.Hud.LaunchListWindow.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_connection.Sent.OfType<OpenNpcDialogCommand>().Single().NpcId).IsEqual(StrangerId);
        AssertThat(world.Hud.LaunchListWindow.IsOpen).IsFalse();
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

    [TestCase]
    public async Task Click_on_a_live_monster_sends_the_attack_and_swings_until_the_kill_shows_at_a_hit_event()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var banditPosition = StartPosition + new System.Numerics.Vector2(1.5f, 0f);
        var bandit = world.Player!.State with
        {
            WorldId = BanditId, ControlType = CharacterControlType.Monster, TypeId = BanditTypeId, Name = "Bandit",
            Position = banditPosition, Handle = BanditHandle, OwnerId = 0,
        };
        var startedActions = new List<StartedAction>();

        _connection.Publish(new CharacterAppearedEvent(bandit, SeeType.New, null));

        var banditCharacter = world.CharacterRegistry.Find(BanditId)!;

        await WaitUntil(() => banditCharacter.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.Player.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin)
            {
                startedActions.Add(new StartedAction(action, AnimationClock.Now));
            }
        };

        var clickPoint = world.Camera.UnprojectPosition(banditCharacter.GlobalPosition
                                                        + (Vector3.Up * banditCharacter.Entry.Size.Height * 0.5f));

        ClickMouse(world, clickPoint, isPressed: true);
        ClickMouse(world, clickPoint, isPressed: false);

        await WaitForFrames(SceneChangeFrames);

        var attack = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(attack.SkillId).IsEqual(BareHandSkillId);
        AssertThat(attack.TargetId).IsEqual(BanditId);
        AssertThat(attack.TargetHandle).IsEqual(BanditHandle);
        AssertThat(attack.Path[0]).IsEqual(StartPosition);
        AssertThat(System.Numerics.Vector2.Distance(attack.Path[^1], banditPosition)).IsLess(PathCellSize);
        AssertThat(world.Player.Motion.IsMoving).IsFalse();
        AssertThat(world.PlayerAttack.Target).IsSame(banditCharacter);
        AssertThat(BareHandActions).Contains(startedActions[^1].Action);

        await WaitUntil(() => startedActions.Count(started => BareHandActions.Contains(started.Action)) >= 2);

        var swings = startedActions.Where(started => BareHandActions.Contains(started.Action)).ToList();

        AssertThat(swings[1].Seconds - swings[0].Seconds).IsBetween(AttackTime.TotalSeconds - SwingTimeTolerance,
            AttackTime.TotalSeconds + SwingTimeTolerance);

        var health = banditCharacter.State.Health;
        var isKillSent = false;
        var healthAtKeyFrame = -1;

        world.Player.AnimationEvent += (_, name) =>
        {
            if (name == AnimationEvent.Hit && isKillSent && healthAtKeyFrame < 0)
            {
                healthAtKeyFrame = banditCharacter.State.Health;
            }
        };

        isKillSent = true;
        _connection.Publish(new CharacterHitEvent(BanditId, StartPlayerId, BareHandSkillId,
            new HitResult(IsDead: true, new ChangedAttributes { Health = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null));
        _connection.Publish(new CharacterCastEvent(StartPlayerId, 1, BareHandSkillId, AttackTime, null, null,
            FightStates.TargetDead, new ChangedAttributes(), []));

        AssertThat(banditCharacter.IsDead).IsFalse();

        await WaitUntil(() => world.PlayerAttack.Target == null);

        AssertThat(healthAtKeyFrame).IsEqual(health);
        AssertThat(banditCharacter.State.Health).IsEqual(0);
        AssertThat(banditCharacter.IsDead).IsTrue();
        AssertThat(new[] { WaitingAction, FightWaitingAction }).Contains(startedActions[^1].Action);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task Click_on_a_far_monster_walks_into_range_swings_and_sends_again_after_the_server_arrive()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var banditPosition = StartPosition + new System.Numerics.Vector2(6f, 0f);
        var bandit = world.Player!.State with
        {
            WorldId = BanditId, ControlType = CharacterControlType.Monster, TypeId = BanditTypeId, Name = "Bandit",
            Position = banditPosition, Handle = BanditHandle, OwnerId = 0,
        };
        var startedActions = new List<StartedAction>();

        _connection.Publish(new CharacterAppearedEvent(bandit, SeeType.New, null));

        var banditCharacter = world.CharacterRegistry.Find(BanditId)!;

        await WaitUntil(() => banditCharacter.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.Player.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin)
            {
                startedActions.Add(new StartedAction(action, AnimationClock.Now));
            }
        };

        var clickPoint = world.Camera.UnprojectPosition(banditCharacter.GlobalPosition
                                                        + (Vector3.Up * banditCharacter.Entry.Size.Height * 0.5f));

        ClickMouse(world, clickPoint, isPressed: true);
        ClickMouse(world, clickPoint, isPressed: false);

        await WaitForFrames(SceneChangeFrames);

        var attack = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(attack.Path[0]).IsEqual(StartPosition);
        AssertThat(System.Numerics.Vector2.Distance(attack.Path[^1], banditPosition)).IsLess(PathCellSize);
        AssertThat(world.Player.Motion.IsMoving).IsTrue();

        await WaitUntil(() => !world.Player.Motion.IsMoving
                              && BareHandActions.Contains(startedActions.LastOrDefault()?.Action ?? 0));

        var stopPoint = world.Player.Motion.MapPosition;
        var range = world.Player.Entry.Size.Radius + banditCharacter.Entry.Size.Radius + BareHandSkillDistance;
        var stopDistance = stopPoint.DistanceTo(new Vector2(banditPosition.X, banditPosition.Y));

        AssertThat(stopDistance).IsLess(range);
        AssertThat(stopDistance).IsGreater(range - ServerStepLength);
        AssertThat(BareHandActions).Contains(startedActions[^1].Action);

        var serverStop = new System.Numerics.Vector2(stopPoint.X, stopPoint.Y);

        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [StartPosition, serverStop], MoveStates.Arrive,
            null));

        await WaitUntil(() => _connection.Sent.OfType<CastSkillCommand>().Count() >= 2);

        var attackAgain = _connection.Sent.OfType<CastSkillCommand>().Last();

        AssertThat(attackAgain.Path[0]).IsEqual(serverStop);
        AssertThat(attackAgain.TargetId).IsEqual(BanditId);
        AssertThat(world.PlayerAttack.Target).IsSame(banditCharacter);
    }

    [TestCase]
    public async Task A_kill_that_comes_during_the_walk_into_range_shows_at_the_hit_event_of_the_first_swing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var banditPosition = StartPosition + new System.Numerics.Vector2(6f, 0f);
        var bandit = world.Player!.State with
        {
            WorldId = BanditId, ControlType = CharacterControlType.Monster, TypeId = BanditTypeId, Name = "Bandit",
            Position = banditPosition, Handle = BanditHandle, OwnerId = 0,
        };
        var swingCount = 0;

        _connection.Publish(new CharacterAppearedEvent(bandit, SeeType.New, null));

        var banditCharacter = world.CharacterRegistry.Find(BanditId)!;

        await WaitUntil(() => banditCharacter.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        var health = banditCharacter.State.Health;
        var healthAtHitEvent = -1;

        world.Player.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin && BareHandActions.Contains(action))
            {
                swingCount++;
            }
            else if (name == AnimationEvent.Hit && healthAtHitEvent < 0)
            {
                healthAtHitEvent = banditCharacter.State.Health;
            }
        };

        var clickPoint = world.Camera.UnprojectPosition(banditCharacter.GlobalPosition
                                                        + (Vector3.Up * banditCharacter.Entry.Size.Height * 0.5f));

        ClickMouse(world, clickPoint, isPressed: true);
        ClickMouse(world, clickPoint, isPressed: false);

        var range = world.Player.Entry.Size.Radius + banditCharacter.Entry.Size.Radius + BareHandSkillDistance;
        var banditMapPosition = new Vector2(banditPosition.X, banditPosition.Y);

        await WaitUntil(() => world.Player.Motion.MapPosition.DistanceTo(banditMapPosition) < range + 1f);

        AssertThat(world.Player.Motion.IsMoving).IsTrue();
        AssertThat(swingCount).IsEqual(0);

        _connection.Publish(new CharacterCastEvent(StartPlayerId, FightId, BareHandSkillId, AttackTime, BanditId,
            banditPosition, FightStates.None, new ChangedAttributes(), []));
        _connection.Publish(new CharacterHitEvent(BanditId, StartPlayerId, BareHandSkillId,
            new HitResult(IsDead: true, new ChangedAttributes { Health = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = FightId });
        _connection.Publish(new CharacterCastEvent(StartPlayerId, FightId, BareHandSkillId, AttackTime, null, null,
            FightStates.TargetDead, new ChangedAttributes(), []));

        await WaitUntil(() => world.PlayerAttack.Target == null);

        AssertThat(swingCount).IsEqual(1);
        AssertThat(healthAtHitEvent).IsEqual(health);
        AssertThat(banditCharacter.IsDead).IsTrue();
    }

    [TestCase]
    public async Task A_monster_attack_on_the_main_character_changes_the_hp_at_the_hit_event_of_the_monster_swing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var bandit = world.Player!.State with
        {
            WorldId = BanditId, ControlType = CharacterControlType.Monster, TypeId = BanditTypeId, Name = "Bandit",
            Position = StartPosition + new System.Numerics.Vector2(1.5f, 0f), Handle = BanditHandle, OwnerId = 0,
        };

        _connection.Publish(new CharacterAppearedEvent(bandit, SeeType.New, null));

        var banditCharacter = world.CharacterRegistry.Find(BanditId)!;

        await WaitUntil(() => banditCharacter.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        var health = world.Player.State.Health;
        var healthAtHitEvent = -1;
        var hitEventFrame = 0UL;
        var swingActions = new List<int>();

        banditCharacter.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin && BareHandActions.Contains(action))
            {
                swingActions.Add(action);
            }
            else if (name == AnimationEvent.Hit && healthAtHitEvent < 0)
            {
                healthAtHitEvent = world.Player.State.Health;
                hitEventFrame = Engine.GetProcessFrames();
            }
        };

        _connection.Publish(new CharacterCastEvent(BanditId, FightId, BareHandSkillId, AttackTime, StartPlayerId,
            StartPosition, FightStates.None, new ChangedAttributes(), []));
        _connection.Publish(new CharacterHitEvent(StartPlayerId, BanditId, BareHandSkillId,
            new HitResult(IsDead: false, new ChangedAttributes { Health = health - 30 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = FightId });

        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.Player.State.Health).IsEqual(health);

        await WaitUntil(() => world.Player.State.Health != health);

        AssertThat(swingActions).IsNotEmpty();
        AssertThat(healthAtHitEvent).IsEqual(health);
        AssertThat(Engine.GetProcessFrames() - hitEventFrame).IsLessEqual(1UL);
        AssertThat(world.Player.State.Health).IsEqual(health - 30);
    }

    [TestCase]
    public async Task A_kill_by_another_player_after_its_walk_into_range_shows_at_the_hit_event_of_its_swing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var banditPosition = StartPosition + new System.Numerics.Vector2(0f, 4f);
        var strangerStop = banditPosition + new System.Numerics.Vector2(1.5f, 0f);
        var stranger = world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId,
            Position = banditPosition + new System.Numerics.Vector2(3f, 0f),
        };
        var bandit = world.Player.State with
        {
            WorldId = BanditId, ControlType = CharacterControlType.Monster, TypeId = BanditTypeId, Name = "Bandit",
            Position = banditPosition, Handle = BanditHandle, OwnerId = 0,
        };

        _connection.Publish(new CharacterAppearedEvent(stranger, SeeType.New, null));
        _connection.Publish(new CharacterAppearedEvent(bandit, SeeType.New, null));

        var strangerCharacter = world.CharacterRegistry.Find(StrangerId)!;
        var banditCharacter = world.CharacterRegistry.Find(BanditId)!;

        await WaitUntil(() => banditCharacter.IsBodyShown && strangerCharacter.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        var isDeadAtHitEvent = (bool?)null;

        strangerCharacter.AnimationEvent += (_, name) =>
        {
            if (name == AnimationEvent.Hit && isDeadAtHitEvent == null)
            {
                isDeadAtHitEvent = banditCharacter.IsDead;
            }
        };

        _connection.Publish(new CharacterMovedEvent(StrangerId, [stranger.Position, strangerStop], MoveStates.InRange,
            null));
        _connection.Publish(new CharacterCastEvent(StrangerId, FightId, BareHandSkillId, AttackTime, BanditId,
            banditPosition, FightStates.None, new ChangedAttributes(), []));
        _connection.Publish(new CharacterHitEvent(BanditId, StrangerId, BareHandSkillId,
            new HitResult(IsDead: true, new ChangedAttributes { Health = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = FightId });
        _connection.Publish(new CharacterCastEvent(StrangerId, FightId, BareHandSkillId, AttackTime, null, null,
            FightStates.TargetDead, new ChangedAttributes(), []));

        await WaitUntil(() => banditCharacter.IsDead);

        AssertThat(isDeadAtHitEvent).IsEqual(false);
        AssertThat(banditCharacter.IsDead).IsTrue();
    }

    [TestCase]
    public async Task A_hit_on_a_target_out_of_view_is_ignored_also_when_it_kills_the_main_character()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var health = world.Player!.State.Health;

        _connection.Publish(new CharacterHitEvent(StrangerId, StartPlayerId, BareHandSkillId,
            new HitResult(IsDead: true, new ChangedAttributes { Health = 0 }),
            new HitResult(IsDead: true, new ChangedAttributes { Health = 0 }), isCritical: false, isMissed: false,
            knockBackPosition: null));

        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.Player.IsDead).IsFalse();
        AssertThat(world.Player.State.Health).IsEqual(health);
    }

    [TestCase]
    public async Task The_nameplate_follows_the_pointer_out_of_a_fight_and_stays_on_the_attacked_monster_in_a_fight()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var raider = AddMonster(world, RaiderId, RaiderHandle, "Raider",
            StartPosition + new System.Numerics.Vector2(-1f, 2f));

        await WaitUntil(() => bandit.IsBodyShown && raider.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        await MoveMouse(world, PointAt(world, bandit));

        AssertThat(bandit.Nameplate.NameLabel.Visible).IsTrue();
        AssertThat(raider.Nameplate.NameLabel.Visible).IsFalse();

        await MoveMouse(world, PointAt(world, raider));

        AssertThat(bandit.Nameplate.NameLabel.Visible).IsFalse();
        AssertThat(raider.Nameplate.NameLabel.Visible).IsTrue();

        await MoveMouse(world, (PointAt(world, world.Player!) * 2f) - PointAt(world, bandit));

        AssertThat(raider.Nameplate.NameLabel.Visible).IsFalse();

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        await MoveMouse(world, PointAt(world, raider));

        AssertThat(world.PlayerAttack.Target).IsSame(bandit);
        AssertThat(world.PlayerController.AttackSign.Visible).IsTrue();
        AssertThat(world.PlayerController.AttackSign.GlobalPosition).IsEqual(bandit.GlobalPosition);
        AssertThat(bandit.Nameplate.NameLabel.Visible).IsTrue();
        AssertThat(raider.Nameplate.NameLabel.Visible).IsTrue();
    }

    [TestCase]
    public async Task Boss_panel_shows_the_attacked_boss_before_the_nearest_boss_and_no_regular_monster()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(-1f, 2f));
        var panel = world.Hud.BossPanel;

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        await MoveMouse(world, PointAt(world, bandit));

        AssertThat(panel.Visible).IsFalse();
        AssertThat(bandit.Nameplate.NameLabel.Text).IsEqual($"LV {bandit.State.Level} Bandit");

        var nearBoss = AddMonster(world, NearBossId, NearBossHandle, "Near Champion",
            StartPosition + new System.Numerics.Vector2(0.5f, 0.8f), SwampChampionTypeId);
        var farBoss = AddMonster(world, FarBossId, FarBossHandle, "Far Champion",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f), SwampChampionTypeId);

        AssertThat(panel.Visible).IsTrue();
        AssertThat(panel.NameLabel.Text).IsEqual("Near Champion");

        await WaitUntil(() => nearBoss.IsBodyShown && farBoss.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ClickMouse(world, PointAt(world, farBoss), isPressed: true);
        ClickMouse(world, PointAt(world, farBoss), isPressed: false);

        AssertThat(world.PlayerAttack.Target).IsSame(farBoss);
        AssertThat(panel.NameLabel.Text).IsEqual("Far Champion");

        farBoss.Die();

        AssertThat(panel.NameLabel.Text).IsEqual("Near Champion");

        nearBoss.Die();

        AssertThat(panel.Visible).IsFalse();
    }

    [TestCase]
    public async Task Another_player_under_the_pointer_shows_its_nameplate_and_no_boss_panel()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var state = world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId,
            Position = StartPosition + new System.Numerics.Vector2(1.5f, 0f),
        };

        _connection.Publish(new CharacterAppearedEvent(state, SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => stranger.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(stranger.Nameplate.NameLabel.Visible).IsFalse();

        await MoveMouse(world, PointAt(world, stranger));

        AssertThat(stranger.Nameplate.NameLabel.Visible).IsTrue();
        AssertThat(stranger.Nameplate.BarGroup.Visible).IsTrue();
        AssertThat(world.Hud.BossPanel.Visible).IsFalse();

        await MoveMouse(world, (PointAt(world, world.Player) * 2f) - PointAt(world, stranger));

        AssertThat(stranger.Nameplate.NameLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task Alt_click_on_a_monster_opens_its_info_with_the_server_rates_and_does_not_attack()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, StartPosition));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var raider = AddMonster(world, RaiderId, RaiderHandle, "Raider",
            StartPosition + new System.Numerics.Vector2(-1f, 2f));
        var window = world.Hud.MonsterInfoWindow;

        await WaitUntil(() => bandit.IsBodyShown && raider.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        await MoveMouse(world, PointAt(world, bandit));

        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Attack);

        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Alt, Pressed = true });
        await WaitForFrames(1);
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Search);

        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Alt, Pressed = false });

        ClickMouse(world, PointAt(world, bandit), isPressed: true, isAltPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false, isAltPressed: true);

        await WaitForFrames(SceneChangeFrames);

        AssertThat(window.Visible).IsTrue();
        AssertThat(window.Title).IsEqual("Bandit");
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<RequestDropRateCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<RequestExperienceRateCommand>()).HasSize(1);
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(window.LootCells.GetChildCount()).IsEqual(8);
        AssertThat(FirstChanceText(window)).IsEqual("72.46%");

        _connection.Publish(new DropRateReportedEvent(2f));

        await WaitForFrames(SceneChangeFrames);

        AssertThat(FirstChanceText(window)).IsEqual("100.00%");

        await MoveMouse(world, PointAt(world, raider));

        AssertThat(window.Title).IsEqual("Bandit");
    }

    private static string FirstChanceText(MonsterInfoWindow window)
    {
        return window.LootCells.GetChild(0).GetChild<Label>(1).Text;
    }

    private static Vector2 PointAt(WorldScene world, Character character)
    {
        return world.Camera.UnprojectPosition(character.GlobalPosition
                                              + (Vector3.Up * character.Entry.Size.Height * 0.5f));
    }

    private async Task MoveMouse(WorldScene world, Vector2 position)
    {
        var screenPosition = world.GetViewport().GetScreenTransform() * position;

        Input.ParseInputEvent(new InputEventMouseMotion { Position = screenPosition, GlobalPosition = screenPosition });

        await WaitForFrames(HoverFrames);
    }

    private Character AddMonster(WorldScene world, uint worldId, int handle, string name,
        System.Numerics.Vector2 position, int typeId = BanditTypeId)
    {
        var monster = world.Player!.State with
        {
            WorldId = worldId, ControlType = CharacterControlType.Monster, TypeId = typeId, Name = name,
            Position = position, Handle = handle, OwnerId = 0,
        };

        _connection.Publish(new CharacterAppearedEvent(monster, SeeType.New, null));

        return world.CharacterRegistry.Find(worldId)!;
    }

    private static void ClickMouse(WorldScene world, Vector2 position, bool isPressed, bool isAltPressed = false)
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
            ButtonIndex = MouseButton.Left, Pressed = isPressed, Position = position, GlobalPosition = position,
            AltPressed = isAltPressed
        });
    }

    private static void PressRestKey(WorldScene world)
    {
        world.GetViewport().PushInput(new InputEventAction { Action = RestAction, Pressed = true });
    }

    [TestCase]
    public async Task A_click_on_the_boat_portrait_asks_for_the_boat_info_and_the_reply_opens_the_ship_info_window()

    {
        var world = await EnterWorld(EnterOnBoatWithCargo());

        world.Hud.BoatFrame.EmitSignal(BoatFrame.SignalName.InfoRequested);

        AssertThat(_connection.Sent.OfType<RequestBoatInfoCommand>().Count()).IsEqual(1);
        AssertThat(world.Hud.IsShipInfoOpen).IsFalse();

        _connection.Publish(new BoatInfoReceivedEvent(BuildBoatInfo(StartBoatId)));

        AssertThat(world.Hud.IsShipInfoOpen).IsTrue();
        AssertThat(world.Hud.ShipInfoWindow.Title).IsEqual(BoatName);
        AssertThat(world.Hud.ShipInfoWindow.CargoCount.Text).IsEqual($"1 / {CargoCapacity}");
    }

    [TestCase]

    public async Task A_second_click_on_the_boat_portrait_closes_the_ship_info_window_with_no_request()

    {
        var world = await EnterWorld(EnterOnBoatWithCargo());

        world.Hud.BoatFrame.EmitSignal(BoatFrame.SignalName.InfoRequested);
        _connection.Publish(new BoatInfoReceivedEvent(BuildBoatInfo(StartBoatId)));
        world.Hud.BoatFrame.EmitSignal(BoatFrame.SignalName.InfoRequested);

        AssertThat(world.Hud.IsShipInfoOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<RequestBoatInfoCommand>().Count()).IsEqual(1);
    }

    [TestCase]

    public async Task A_boat_info_of_another_boat_does_not_open_the_ship_info_window()

    {
        var world = await EnterWorld(EnterOnBoatWithCargo());

        _connection.Publish(new BoatInfoReceivedEvent(BuildBoatInfo(OtherMapBoatId)));

        AssertThat(world.Hud.IsShipInfoOpen).IsFalse();
    }

    [TestCase]

    public async Task A_change_of_the_main_character_closes_the_ship_info_window()

    {
        var world = await EnterWorld(EnterOnBoatWithCargo());

        world.Hud.BoatFrame.EmitSignal(BoatFrame.SignalName.InfoRequested);
        _connection.Publish(new BoatInfoReceivedEvent(BuildBoatInfo(StartBoatId)));

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartBoatId, SameMapPosition));

        AssertThat(world.Hud.IsShipInfoOpen).IsFalse();
    }

    [TestCase]

    public async Task A_bag_change_of_the_boat_updates_the_cargo_of_the_open_ship_info_window()

    {
        var world = await EnterWorld(EnterOnBoatWithCargo());

        world.Hud.BoatFrame.EmitSignal(BoatFrame.SignalName.InfoRequested);
        _connection.Publish(new BoatInfoReceivedEvent(BuildBoatInfo(StartBoatId)));
        _connection.Publish(new BagChangedEvent(StartBoatId, new BagSync(null, [new BagSlot(2, BuildRum(3))])));

        AssertThat(world.Hud.ShipInfoWindow.CargoCount.Text).IsEqual($"2 / {CargoCapacity}");
    }

    [TestCase]

    public async Task A_cargo_move_is_sent_for_the_boat()

    {
        var world = await EnterWorld(EnterOnBoatWithCargo());

        world.Hud.EmitSignal(HudScreen.SignalName.CargoItemMoveRequested, 0, 3);

        var move = _connection.Sent.OfType<MoveBagItemCommand>().Single();

        AssertThat(move.WorldId).IsEqual(StartBoatId);
        AssertThat(move.SourceSlot).IsEqual(0);
        AssertThat(move.DestinationSlot).IsEqual(3);
        AssertThat(move.Count).IsEqual(5);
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

    private static MapEnteredEvent EnterOnBoatWithCargo()
    {
        var entered = Enter(StartMapName, StartPlayerId, StartBoatId, StartPosition, StartBoatId);

        return new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character, entered.Bag,
            entered.IsBagLocked, entered.Equipment, entered.Boats, entered.MainCharacterId,
            new Dictionary<uint, BagSync>
            {
                [StartBoatId] = new BagSync(CargoCapacity, [new BagSlot(0, BuildRum(5))]),
            });
    }

    private static BagItem BuildRum(int count)
    {
        return new BagItem(RumItemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static BoatInfo BuildBoatInfo(uint boatId)
    {
        return new BoatInfo(boatId, BoatName, "Galley", 10, 20, 50, 60, 70, 100, CargoCapacity);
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
            PlayerName) { AttackTime = AttackTime };
        var boat = new CharacterState(boatId, CharacterControlType.Player, Ship01TypeId, BoatName, position, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 2400, 2400, 900, 900, 0, 0, 0, 0, 0, 4.8f, null,
            new ShipLook(ShipId, BowPartId, 0), playerId, PlayerName);

        return new MapEnteredEvent(mapName, EnterType.Edge, player, new BagSync(null, []), isBagLocked: false, [],
            [boat], mainCharacterId) { DefaultSkillId = BareHandSkillId };
    }

    private async Task<WorldScene> EnterWorld(MapEnteredEvent entered)
    {
        _cursorService = new WorldCursorService(new CursorSkin());

        var session = new Session
        {
            CurrentServer = new ServerEntry { Name = "Test", Host = "127.0.0.1", Port = ServerEntry.DefaultPort },
        };
        var router = new SceneRouter(_tree,
            new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())), session, _connection,
            TestContent.ServerContent, _cursorService, new Localizer("en"),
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

    private record StartedAction(int Action, double Seconds);
}
