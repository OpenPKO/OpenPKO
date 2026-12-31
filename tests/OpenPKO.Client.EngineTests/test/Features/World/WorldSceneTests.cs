using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.EngineTests.Test.UI;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.Chat;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Features.SceneEvents;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Features.NpcShop;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Hotbars;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Stall;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Chat;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Client.Messages.Chat.Events;
using OpenPKO.Client.Messages.Craft.Data;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.Messages.Forge.Events;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Ships.Commands;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Ships.Events;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Bank.Commands;
using OpenPKO.Client.Messages.Bank.Events;
using OpenPKO.Client.Messages.BlackMarket.Data;
using OpenPKO.Client.Messages.BlackMarket.Events;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Client.Messages.NpcShop.Commands;
using OpenPKO.Client.Messages.NpcShop.Data;
using OpenPKO.Client.Messages.NpcShop.Events;
using OpenPKO.Client.Messages.SeaTrade.Commands;
using OpenPKO.Client.Messages.SeaTrade.Data;
using OpenPKO.Client.Messages.SeaTrade.Events;
using OpenPKO.Client.Messages.Party.Commands;
using OpenPKO.Client.Messages.Party.Data;
using OpenPKO.Client.Messages.Party.Events;
using PartyMemberMessage = OpenPKO.Client.Messages.Party.Data.PartyMember;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Quests.Commands;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Client.Messages.Repair.Commands;
using OpenPKO.Client.Messages.Repair.Events;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.Messages.Stall.Data;
using OpenPKO.Client.Messages.Stall.Events;
using OpenPKO.Client.Messages.Storage.Data;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models.Animations;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.World;

[TestSuite]
[RequireGodotRuntime]
public class WorldSceneTests
{
    private const GuildPermissions EachVaultPermission =
        GuildPermissions.ViewVault | GuildPermissions.Deposit | GuildPermissions.Take;

    private const int LanceTypeId = 1;

    private const int Ship01TypeId = 301;

    private const int ShipId = 11;

    private const int BowPartId = 115;

    private const string ShipTypeName = "Phantom Galley";

    private const int LastBowIndex = 3;

    private const int BuildCost = 30000;

    private const int BowPrice = 1000;

    private const string StartMapName = "garner";

    private const string OtherMapName = "magicsea";

    private const string PlayerKillingMapName = "teampk";

    private const string NoMusicMapName = "07xmas";

    private const string NoAreaNamesMapName = "darkswamp";

    private const string ArgentCityTrack = "music/02.ogg";

    private const string BelmontPlainsTrack = "music/12.ogg";

    private const string PlayerName = "Sailor";

    private const string ShipName = "Seawind";

    private const uint StartPlayerId = 1;

    private const uint StartShipId = 2;

    private const uint OtherMapPlayerId = 11;

    private const uint OtherMapShipId = 12;

    private const uint AttackerId = 99;

    private const uint StrangerId = 21;

    private const uint MissingCharacterId = 22;

    private const string StrangerName = "Drifter";

    private const int CuddlyLambMountItemId = 9501;

    private const int EquipmentSlotCount = 34;

    private const string MountName = "Mount";

    private const float SunShadowDistance = 70;

    private const int TradeLevel = 6;

    private const uint UnseenSenderId = 9999;

    private const int StrangerHandle = 12;

    private const uint NpcId = 36;

    private const float PlayerMenuMinimumWidth = 150f;

    private const float FightInviteWindowWidth = 420f;

    private const string LowLevelInviteText = "Characters below Lv 8 are not allowed to send party invitation";

    private const uint BanditId = 31;

    private const int BanditTypeId = 93;

    private const int BanditHandle = 7;

    private const uint RaiderId = 32;

    private const string RaiderName = "Corsair";

    private const string RaiderCaptainName = "Blackbeard";

    private const int RaiderHandle = 8;

    private const int SwampChampionTypeId = 707;

    private const uint NearBossId = 33;

    private const int NearBossHandle = 9;

    private const uint FarBossId = 34;

    private const int FarBossHandle = 10;

    private const int BareHandSkillId = 25;

    private const int SlashSkillId = 28;

    private const int FightId = 1;

    private const int WaitingAction = 1;

    private const int FightWaitingAction = 4;

    private const double SwingTimeTolerance = 0.1;

    private const float BareHandSkillDistance = 1f;

    private const float ServerStepLength = 1.5f;

    private const float PathCellSize = 0.5f;

    private const string RestAction = "rest";

    private const string SkillWindowAction = "skill_window";

    private const string CharacterInfoAction = "character_info";

    private const int TempestBladeSkillId = 240;

    private const int WillOfSteelSkillId = 63;

    private const int TigerRoarSkillId = 127;

    private const int TempestSlashSkillId = 43;

    private const int BreakArmorSkillId = 222;

    private const int HealSkillId = 97;

    private const int FallenPharaohSkillId = 22;

    private const int HealSpCost = 50;

    private const int AbovePlayerSp = 101;

    private const int BreakArmorAction = 15;

    private const float BreakArmorDistance = 8f;

    private const int TrueSightSkillId = 116;

    private const int TrueSightAction = 12;

    private const float TrueSightDistance = 6f;

    private const int GreaterHealSkillId = 117;

    private const float GreaterHealRadius = 3f;

    private const float RepeatCooldown = 1f;

    private const int RepeatedCastCount = 3;

    private const float GroundPickTolerance = 1f;

    private const float RangeTolerance = 0.01f;

    private const float BreakArmorCooldown = 10f;

    private const double ServerAnswerDelay = 0.5;

    private const float ClockTolerance = 0.1f;

    private const float WillOfSteelCooldown = 600f;

    private const int CastFightId = 2;

    private const double LongRepeatWindow = 60;

    private const string CancelAction = "ui_cancel";

    private const string MoveAction = "move";

    private const double SitIntervalSeconds = 0.6;

    private const float ClickWidthShare = 0.55f;

    private const string ShipSunkTitle = "Ship sunk";

    private const string ReviveTitle = "Revive";

    private const int CargoCapacity = 4;

    private const int RumItemId = 3100;

    private const int GrenadeItemId = 1135;

    private const int GrenadeSkillId = 329;

    private const int AppleItemId = 1847;

    private const int ShortSwordItemId = 1;

    private const string InventoryAction = "inventory";

    private const string NpcListAction = "npc_list";

    private const uint GroundAppleWorldId = 900;

    private const int GroundAppleHandle = 1900;

    private const double LoadSecondsLimit = 120;

    private const int SceneChangeFrames = 2;

    private const int HoverFrames = 3;

    private const int LayoutFrames = 2;

    private const int MissingSkillId = 999;

    private const int SecondBarFirstSlot = 24;

    private const int DragSteps = 6;

    private const int StealthStateId = 43;

    private const int ShadowSlashStateId = 45;

    private const int TempestBoostStateId = 29;

    private const int AngelicShieldStateId = 37;

    private const int CrippleStateId = 39;

    private const int EnergyShieldStateId = 83;

    private const float StateIconsOverHotbar = 8f;

    private const int SkillForbiddenStateId = 26;

    private const int AttackForbiddenStateId = 65;

    private const int WaterMineStateId = 16;

    private const string AttackStoppedText = "Unable to use normal attack";

    private const string SkillStoppedText = "Unable to use skill";

    private const string SkillUnusableText = "Unable to use skill!";

    private const string ItemUseStoppedText = "Unable to use item";

    private const string WalkStoppedText = "You are unable to move";

    private const string ToggledOnText = "Active. Use again to turn off.";

    private const int StealthSkillId = 123;

    private const int ReplicateSkillId = 244;

    private const int ThunderstormStateId = 9;

    private const int ThunderCoralItemId = 498;

    private const int Ring1Cell = 3;

    private const int CannonShotSkillId = 27;

    private const int CannonShotAction = 7;

    private const float CannonShotDistance = 10f;

    private const float CannonShotCooldown = 1f;

    private const float ShortSkillTime = 0.001f;

    private const double NormalCannonPoseSeconds = 0.1;

    private const float SlowTurnRate = 1f;

    private const float HalfTurn = 180f;

    private const uint WreckId = 35;

    private const int WreckHandle = 11;

    private const uint OreId = 42;

    private const int OreHandle = 15;

    private const int CrystalOreTypeId = 208;

    private const int ResourceMaxHp = 10;

    private const int TreeShakeAction = 7;

    private const int OreMiddlePoseAction = 10;

    private const int OreLowPoseAction = 11;

    private const float ClickGroundTolerance = 2f;

    // GroundPicker can miss a point that is exactly on the edge of a tile triangle.
    private static readonly Vector2 InsideTileOffset = new Vector2(0.02f, 0.01f);

    private const string FontColorName = "font_color";

    private const int WoodcuttingSkillId = 200;

    private const int ManufacturingSkillId = 338;

    private const int MiningSkillId = 201;

    private const int RepairSkillId = 254;

    private const int SalvageSkillId = 232;

    private const int SitSkillId = 202;

    private const int SetStallSkillId = 241;

    private const int ReadSkillId = 461;

    private const int AboveSetStallJobMaximum = 4;

    private const string NotAvailableText = "This feature is not available yet";

    private const int SetStallStateId = 99;

    private const string StallSignsAction = "stall_signs";

    private const int PineTreeTypeId = 207;

    private const int BlueBaseTypeId = 728;

    private const uint TreeId = 37;

    private const int TreeHandle = 13;

    private const uint BuildingId = 38;

    private const int BuildingHandle = 14;

    private const string BanditFootstepSound = "music/sound/monster/205.wav";

    private const string BanditBreathSound = "music/sound/monster/206.wav";

    private const string BanditDeathSound = "music/sound/monster/207.wav";

    private const uint PortalWorldId = 910;

    private const int PortalHandle = 1910;

    private const int PortalSceneEventId = 1;

    private const int SurveySceneEventId = 3;

    private const int SeaPortalSceneEventId = 4;

    private const int PortalItemId = 193;

    private const string LandPortalBornEffect = "zone";

    private const string SeaPortalBornEffect = "seazone";

    private const string PortalSound = "music/sound/combat/108.wav";

    private const string PortalEffect = "born";

    private const double OneShotEffectSeconds = 1.5;

    private const int CuddlyLambMountId = 9501;

    private const int LookSlotCount = 34;

    private const string BareHandCastSound = "music/sound/combat/79.wav";

    private const string BareHandHitSound = "music/sound/combat/80.wav";

    private const string CuddlyLambFootstepSound = "music/sound/monster/30.wav";

    private static readonly System.Numerics.Vector2 StartPosition = new System.Numerics.Vector2(2300f, 2900f);

    private static readonly System.Numerics.Vector2 LandPosition = new System.Numerics.Vector2(2100f, 2600f);

    private static readonly System.Numerics.Vector2 LandPortalPosition = new System.Numerics.Vector2(2101.5f, 2600f);

    private static readonly System.Numerics.Vector2 SameMapPosition = new System.Numerics.Vector2(2350f, 2950f);

    private static readonly string[] ZoneNotices = ["Entered Battle Zone", "Entered Safe Zone"];

    private static readonly System.Numerics.Vector2 OtherMapPosition = new System.Numerics.Vector2(60f, 2900f);

    private static readonly System.Numerics.Vector2 PlayerKillingMapPosition = new System.Numerics.Vector2(44f, 21f);

    private static readonly System.Numerics.Vector2 ArgentCityPosition = new System.Numerics.Vector2(2239f, 2768f);

    private static readonly System.Numerics.Vector2 XmasVillagePosition = new System.Numerics.Vector2(142f, 151f);

    private static readonly System.Numerics.Vector2 DarkSwampPosition = new System.Numerics.Vector2(206f, 205f);

    private static readonly int[] BareHandActions = [7, 8, 9];

    private static readonly TimeSpan AttackTime = TimeSpan.FromMilliseconds(1000);

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private FakeServerConnection _connection = null!;

    private WorldCursorService _cursorService = null!;

    private SceneRouter _router = null!;

    private Localizer _localizer = null!;

    private AudioSystem? _audio;

    private string _settingsPath = null!;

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

        if (_audio != null && GodotObject.IsInstanceValid(_audio))
        {
            _audio.Free();
        }

        _audio = null;
    }

    [TestCase]
    public async Task Map_entry_on_a_ship_on_the_same_map_keeps_the_ship_as_the_main_character()
    {
        var world = await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var diedCount = 0;

        await SwitchMap(world, EnterOnShip(StartMapName, StartPlayerId, StartShipId, SameMapPosition));

        world.PlayerDied += () => diedCount++;

        AssertOnlyShipInWorld(world, StartShipId, SameMapPosition);
        AssertMainCharacterDiesWithTitle(world, StartShipId, ShipSunkTitle);

        _connection.Publish(new CharacterAttributesChangedEvent(StartShipId, AttributeChangeReason.Combat,
            new ChangedAttributes { Hp = 0 }));

        AssertThat(diedCount).IsEqual(1);
    }

    [TestCase]
    public async Task Map_entry_on_a_ship_on_a_different_map_makes_the_new_ship_the_main_character()
    {
        var world = await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await SwitchMap(world, EnterOnShip(OtherMapName, OtherMapPlayerId, OtherMapShipId, OtherMapPosition));

        AssertThat(world.Map.Entry.Name).IsEqual(OtherMapName);
        AssertThat(world.CharacterRegistry.Find(StartPlayerId)).IsNull();
        AssertThat(world.CharacterRegistry.Find(StartShipId)).IsNull();
        AssertOnlyShipInWorld(world, OtherMapShipId, OtherMapPosition);
        AssertMainCharacterDiesWithTitle(world, OtherMapShipId, ShipSunkTitle);
    }

    [TestCase]
    public async Task Map_entry_that_names_the_player_after_a_ship_makes_the_player_the_main_character()
    {
        var world = await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, SameMapPosition));

        AssertCharactersInWorld(world, StartPlayerId);
        AssertThat(world.Hud.ShipFrame.Visible).IsFalse();
        AssertThat(world.Hud.PlayerFrame.NameLabel.Text).IsEqual(PlayerName);
        AssertMainCharacterDiesWithTitle(world, StartPlayerId, ReviveTitle);
    }

    [TestCase]
    public async Task Attribute_sync_that_sets_the_ship_hp_to_zero_sinks_the_ship_and_opens_the_death_window()
    {
        var world = await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAttributesChangedEvent(StartShipId, AttributeChangeReason.Initial,
            new ChangedAttributes { Hp = 0 }));

        AssertThat(world.CharacterRegistry.Find(StartShipId)!.IsDead).IsFalse();
        AssertThat(world.Hud.DeathWindow.Frame.Visible).IsFalse();

        _connection.Publish(new CharacterAttributesChangedEvent(StartShipId, AttributeChangeReason.Regeneration,
            new ChangedAttributes { Hp = 0 }));

        AssertThat(world.CharacterRegistry.Find(StartShipId)!.IsDead).IsTrue();
        AssertThat(world.Hud.DeathWindow.Frame.Visible).IsTrue();
        AssertThat(world.Hud.DeathWindow.Frame.TitleLabel.Text).IsEqual(ShipSunkTitle);
    }

    [TestCase]
    public async Task Rest_key_on_foot_sends_the_sit_and_the_rest_key_again_sends_the_stand()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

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
    public async Task A_ship_that_the_server_sends_as_dead_is_alive_when_it_becomes_the_main_character()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var sunkShip = Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartShipId).Ships[0] with
        {
            LifeState = CharacterLifeState.Dying
        };

        PublishSwitch(StartPlayerId, sunkShip);

        AssertThat(world.CharacterRegistry.Find(StartShipId)!.IsDead).IsFalse();
    }

    [TestCase]
    public async Task A_player_who_joins_a_party_at_sea_and_lands_sees_the_member_as_a_party_member()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var player = world.Player!.State;
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        await Board(world);
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartShipId, StrangerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StrangerId));

        AssertThat(stranger.Nameplate.Relation).OverrideFailureMessage("relation at sea")
            .IsEqual(NameplateRelation.Team);

        PublishSwitch(StartShipId, player with { TeamLeaderId = StrangerId, PlayerKilling = PlayerKillingFlags.Map });
        await WaitUntil(() => world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.Player.State.PlayerKilling).IsEqual(PlayerKillingFlags.Map);
        AssertThat(stranger.Nameplate.Relation).IsEqual(NameplateRelation.Team);
        await AssertPlayerHover(world, stranger);

        ClickMouse(world, PointAt(world, stranger), isPressed: true);
        ClickMouse(world, PointAt(world, stranger), isPressed: false);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.Target).IsNull();
    }

    [TestCase]
    public async Task A_party_member_who_enters_the_map_on_a_ship_and_lands_sees_the_member_as_a_party_member()
    {
        var world = await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var player = world.Player!.State;

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartShipId, StrangerId));

        AssertThat(player.TeamLeaderId).IsEqual(0u);

        PublishSwitch(StartShipId, player with { TeamLeaderId = StrangerId });
        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));

        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StrangerId));

        AssertThat(world.Player.State.TeamLeaderId).IsEqual(StrangerId);
        AssertThat(stranger.Nameplate.Relation).IsEqual(NameplateRelation.Team);
        await AssertPlayerHover(world, stranger);
    }

    [TestCase]
    public async Task A_player_who_leaves_the_party_at_sea_and_lands_sees_the_old_member_as_a_pk_enemy()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var player = world.Player!.State;
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, StrangerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StrangerId));
        await Board(world);
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartShipId, StrangerId));

        AssertThat(stranger.Nameplate.Relation).OverrideFailureMessage("relation in the party at sea")
            .IsEqual(NameplateRelation.Team);

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartShipId, 0));

        AssertThat(stranger.Nameplate.Relation).OverrideFailureMessage("relation after the leave at sea")
            .IsEqual(NameplateRelation.Player);

        PublishSwitch(StartShipId, player with { TeamLeaderId = 0, PlayerKilling = PlayerKillingFlags.Map });
        await WaitUntil(() => world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        await MoveMouse(world, PointAt(world, stranger));
        _cursorService.EndFrame();
        world.PlayerController._Process(0);

        AssertThat(stranger.Nameplate.Relation).IsEqual(NameplateRelation.Enemy);
        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Attack);
    }

    [TestCase]
    public async Task A_kept_character_takes_the_party_side_guild_and_player_killing_flags_of_each_switch()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var player = world.Player!.State;
        var ship = (await Board(world)).State;

        PublishSwitch(StartShipId, player with
        {
            TeamLeaderId = StrangerId, Side = 1, PlayerKilling = PlayerKillingFlags.Map,
            GuildId = 5, GuildName = "Crew", GuildMotto = "Yarr", GuildPermission = 2,
        });

        AssertSwitchedState(world.Player.State, StrangerId, 1, PlayerKillingFlags.Map, 5, "Crew", "Yarr", 2);
        AssertThat(ChatTabTexts(world)).Contains("Guild");

        PublishSwitch(StartPlayerId, ship with
        {
            TeamLeaderId = AttackerId, Side = 2, PlayerKilling = PlayerKillingFlags.Own,
            GuildId = 6, GuildName = "Fleet", GuildMotto = "Ahoy", GuildPermission = 4,
        });

        AssertSwitchedState(world.CharacterRegistry.Find(StartShipId)!.State, AttackerId, 2, PlayerKillingFlags.Own, 6,
            "Fleet", "Ahoy", 4);

        PublishSwitch(StartShipId, player);

        AssertSwitchedState(world.Player.State, 0, 0, PlayerKillingFlags.None, 0, string.Empty, string.Empty, 0);
        AssertThat(ChatTabTexts(world)).NotContains("Guild");
    }

    private static void AssertSwitchedState(CharacterState state, uint teamLeaderId, int side,
        PlayerKillingFlags playerKilling, int guildId, string guildName, string guildMotto, int guildPermission)
    {
        AssertThat(state.TeamLeaderId).IsEqual(teamLeaderId);
        AssertThat(state.Side).IsEqual(side);
        AssertThat(state.PlayerKilling).IsEqual(playerKilling);
        AssertThat(state.GuildId).IsEqual(guildId);
        AssertThat(state.GuildName).IsEqual(guildName);
        AssertThat(state.GuildMotto).IsEqual(guildMotto);
        AssertThat(state.GuildPermission).IsEqual(guildPermission);
    }

    [TestCase]
    public async Task A_repair_list_selection_sends_the_select_command_and_a_launch_list_selection_sends_the_launch()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new DockListShownEvent(StrangerId, DockListType.Repair,
            [new DockShip(ShipName, DockShipState.Damaged)]));
        world.Hud.LaunchListWindow.LaunchButton.EmitSignal(BaseButton.SignalName.Pressed);
        _connection.Publish(new DockListShownEvent(StrangerId, DockListType.Launch,
            [new DockShip(ShipName, DockShipState.Ready)]));
        world.Hud.LaunchListWindow.LaunchButton.EmitSignal(BaseButton.SignalName.Pressed);

        var select = _connection.Sent.OfType<SelectDockShipCommand>().Single();

        AssertThat(select.NpcId).IsEqual(StrangerId);
        AssertThat(select.ListType).IsEqual(DockListType.Repair);
        AssertThat(select.ShipIndex).IsEqual(0);
        AssertThat(_connection.Sent.OfType<LaunchShipCommand>().Single().ShipIndex).IsEqual(0);
    }

    [TestCase]
    public async Task A_trade_page_opens_the_npc_shop_at_the_left_of_the_inventory_and_turns_on_sale_by_right_click()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new NpcShopOpenedEvent(StrangerId, [new NpcShopPage(NpcShopPageKind.Other, [1])]));

        AssertThat(world.Hud.IsNpcShopOpen).IsTrue();
        AssertThat(world.Hud.IsInventoryOpen).IsTrue();
        AssertThat(world.Hud.InventoryWindow.IsSellingToShop).IsTrue();
        AssertThat(world.Hud.NpcShopWindow.Position.X + world.Hud.NpcShopWindow.Size.X + 8)
            .IsEqual(world.Hud.InventoryWindow.Position.X);
        AssertThat(world.Hud.NpcShopWindow.Position.Y).IsEqual(world.Hud.InventoryWindow.Position.Y);
    }

    [TestCase]
    public async Task A_trade_list_shows_also_one_ship_and_its_pick_sends_the_trade_ship_select()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new DockListShownEvent(StrangerId, DockListType.Trade,
            [new DockShip(ShipName, DockShipState.Ready)]));

        AssertThat(world.Hud.LaunchListWindow.IsOpen).IsTrue();
        AssertThat(world.Hud.LaunchListWindow.Frame.Title).IsEqual("Trade");

        world.Hud.LaunchListWindow.LaunchButton.EmitSignal(BaseButton.SignalName.Pressed);

        var select = _connection.Sent.OfType<SelectTradeShipCommand>().Single();

        AssertThat(select.NpcId).IsEqual(StrangerId);
        AssertThat(select.ShipIndex).IsEqual(0);
        AssertThat(_connection.Sent.OfType<SelectDockShipCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_sea_trade_page_for_an_own_ship_opens_the_sea_trade_and_the_server_talk_close_closes_it()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new SeaTradeOpenedEvent(StrangerId, StartShipId,
            new SeaTradeItems([new SeaTradeItem(1, 10, 100, 0)], [])));

        AssertThat(world.Hud.IsSeaTradeOpen).IsTrue();
        AssertThat(world.Hud.SeaTradeWindow.CargoTitle.Text).IsEqual($"Cargo · {ShipName}");

        _connection.Publish(new NpcDialogClosedEvent(StrangerId));

        AssertThat(world.Hud.IsSeaTradeOpen).IsFalse();
    }

    [TestCase]
    public async Task A_sea_trade_page_for_a_ship_that_is_not_an_own_ship_opens_nothing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new SeaTradeOpenedEvent(StrangerId, 999,
            new SeaTradeItems([new SeaTradeItem(1, 10, 100, 0)], [])));

        AssertThat(world.Hud.IsSeaTradeOpen).IsFalse();
    }

    [TestCase]
    public async Task Exchange_data_opens_the_black_market_with_the_inventory_and_the_npc_shop_closes_it()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new BlackMarketOpenedEvent(StrangerId, [new BlackMarketExchange(1, 3, 1, 1, 0)]));

        AssertThat(world.Hud.IsBlackMarketOpen).IsTrue();
        AssertThat(world.Hud.IsInventoryOpen).IsTrue();

        _connection.Publish(new NpcShopOpenedEvent(StrangerId, [new NpcShopPage(NpcShopPageKind.Other, [1])]));

        AssertThat(world.Hud.IsBlackMarketOpen).IsFalse();
        AssertThat(world.Hud.IsNpcShopOpen).IsTrue();
    }

    [TestCase]
    public async Task Close_of_the_npc_shop_leaves_the_inventory_open_and_the_item_menu_back_on_right_click()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new NpcShopOpenedEvent(StrangerId, [new NpcShopPage(NpcShopPageKind.Other, [1])]));
        world.Hud.NpcShopWindow.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(world.Hud.IsNpcShopOpen).IsFalse();
        AssertThat(world.Hud.IsInventoryOpen).IsTrue();
        AssertThat(world.Hud.InventoryWindow.IsSellingToShop).IsFalse();
    }

    [TestCase]
    public async Task An_initial_bank_sync_opens_the_bank_with_its_items_at_the_left_of_the_bag()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new NpcShopOpenedEvent(StrangerId, [new NpcShopPage(NpcShopPageKind.Other, [1])]));
        OpenBank(new BagSlot(0, BuildItem(ShortSwordItemId)), new BagSlot(5, BuildItem(AppleItemId)));

        var bank = world.Hud.BankWindow;

        AssertThat(bank.IsOpen).IsTrue();
        AssertThat(bank.StorageGrid.UsedSlots.Text).IsEqual("2 / 24");
        AssertThat(world.Hud.IsInventoryOpen).IsTrue();
        AssertThat(world.Hud.IsNpcShopOpen).IsFalse();
        AssertThat(bank.Position.X + bank.Size.X + 8).IsEqual(world.Hud.InventoryWindow.Position.X);
        AssertThat(bank.Position.Y).IsEqual(world.Hud.InventoryWindow.Position.Y);
        AssertThat(_connection.Sent.OfType<CloseBankCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_bank_sync_after_a_move_changes_the_named_slots_of_the_open_bank()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        OpenBank(new BagSlot(0, BuildItem(ShortSwordItemId)));
        _connection.Publish(new BankChangedEvent(new BagSync(null, [new BagSlot(3, BuildItem(AppleItemId))])
        {
            Type = BagSyncType.Bank,
        }));

        AssertThat(world.Hud.BankWindow.StorageGrid.UsedSlots.Text).IsEqual("2 / 24");
    }

    [TestCase]
    public async Task The_close_button_of_the_bank_sends_one_close_and_leaves_the_bag_open()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        OpenBank();
        world.Hud.BankWindow.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(world.Hud.IsBankOpen).IsFalse();
        AssertThat(world.Hud.IsInventoryOpen).IsTrue();

        world.Hud.CloseInventory();

        AssertThat(_connection.Sent.OfType<CloseBankCommand>()).ContainsExactly(new CloseBankCommand(StartPlayerId));
    }

    [TestCase]
    public async Task Esc_closes_the_bank_before_the_bag_and_sends_one_close()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        OpenBank();
        PressKey(world, Key.Escape);

        AssertThat(world.Hud.IsBankOpen).IsFalse();
        AssertThat(world.Hud.IsInventoryOpen).IsTrue();

        PressKey(world, Key.Escape);

        AssertThat(world.Hud.IsInventoryOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<CloseBankCommand>()).ContainsExactly(new CloseBankCommand(StartPlayerId));
    }

    [TestCase]
    public async Task The_close_of_the_bag_closes_the_bank_and_sends_one_close()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        OpenBank();
        world.Hud.CloseInventory();

        AssertThat(world.Hud.IsBankOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<CloseBankCommand>()).ContainsExactly(new CloseBankCommand(StartPlayerId));
    }

    [TestCase]
    public async Task A_death_closes_the_bank_and_sends_one_close()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        OpenBank();
        AssertMainCharacterDiesWithTitle(world, StartPlayerId, ReviveTitle);

        AssertThat(world.Hud.IsBankOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<CloseBankCommand>()).ContainsExactly(new CloseBankCommand(StartPlayerId));
    }

    [TestCase]
    public async Task A_map_change_closes_the_bank_and_sends_no_close()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        OpenBank();
        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        AssertThat(world.Hud.IsBankOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<CloseBankCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_lost_connection_closes_the_bank_and_sends_no_close()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        OpenBank();
        _connection.Publish(new DisconnectedEvent(DisconnectReason.Broken));

        AssertThat(world.Hud.IsBankOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<CloseBankCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task Another_npc_window_closes_the_bank_and_sends_one_close()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        OpenBank();
        _connection.Publish(new NpcShopOpenedEvent(StrangerId, [new NpcShopPage(NpcShopPageKind.Other, [1])]));

        AssertThat(world.Hud.IsBankOpen).IsFalse();
        AssertThat(world.Hud.IsNpcShopOpen).IsTrue();
        AssertThat(_connection.Sent.OfType<CloseBankCommand>()).ContainsExactly(new CloseBankCommand(StartPlayerId));
    }

    [TestCase]
    public async Task An_open_bank_stops_skills_and_the_player_menu_until_it_closes()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(WillOfSteelSkillId, 1)]));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menuPoint = PointAt(world, stranger);

        OpenBank();
        world.PlayerAttack.UseSkill(WillOfSteelSkillId);
        RightClickMouse(world, menuPoint);

        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(world.Hud.PlayerMenu.Visible).IsFalse();

        PressKey(world, Key.Escape);
        RightClickMouse(world, menuPoint);
        world.PlayerAttack.UseSkill(WillOfSteelSkillId);

        AssertThat(world.Hud.PlayerMenu.Visible).IsTrue();
        AssertThat(world.PlayerAttack.Target).IsSame(world.Player);
    }

    [TestCase]
    public async Task Bank_moves_are_sent_with_the_world_id_of_the_player()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        OpenBank(new BagSlot(2, BuildItem(AppleItemId)));
        world.Hud.EmitSignal(HudScreen.SignalName.BankDepositRequested, 0, 1, 4);
        world.Hud.EmitSignal(HudScreen.SignalName.BankWithdrawalRequested, 2, 1, 6);
        world.Hud.EmitSignal(HudScreen.SignalName.BankRearrangeRequested, 2, 9);

        AssertThat(_connection.Sent.OfType<MoveBankItemCommand>()).ContainsExactly(
            new MoveBankItemCommand(StartPlayerId, new StorageMove(StorageSide.Bag, 0, 1, StorageSide.Storage, 4)),
            new MoveBankItemCommand(StartPlayerId, new StorageMove(StorageSide.Storage, 2, 1, StorageSide.Bag, 6)),
            new MoveBankItemCommand(StartPlayerId,
                new StorageMove(StorageSide.Storage, 2, 0, StorageSide.Storage, 9)));
    }

    [TestCase]
    public async Task A_bank_move_with_no_room_or_with_a_locked_bag_sends_nothing_and_writes_the_reason()
    {
        var swords = Enumerable.Range(0, 24).Select(slot => new BagSlot(slot, BuildItem(ShortSwordItemId))).ToArray();
        var world = await EnterWorld(EnterWithBag(swords));

        OpenBank(swords);
        world.Hud.EmitSignal(HudScreen.SignalName.BankDepositRequested, 0, 1, 4);

        AssertThat(LastSystemMessageText(world)).IsEqual("The bank is full");

        world.Hud.EmitSignal(HudScreen.SignalName.BankWithdrawalRequested, 0, 1, 4);

        AssertThat(LastSystemMessageText(world)).IsEqual("Your bag is full");

        _connection.Publish(new BagLockReportedEvent(true));
        world.Hud.EmitSignal(HudScreen.SignalName.BankWithdrawalRequested, 0, 1, 4);

        AssertThat(LastSystemMessageText(world)).IsEqual("Your bag is locked. Items can't be moved.");
        AssertThat(_connection.Sent.OfType<MoveBankItemCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_bank_move_plays_the_bag_sound_and_the_open_of_the_bank_plays_none()
    {
        await EnterWorldWithAudio();

        OpenBank();

        AssertThat(_audio!.PlayingSounds).IsEmpty();

        _connection.Publish(new BankChangedEvent(new BagSync(null, [new BagSlot(0, null)])
        {
            Type = BagSyncType.Bank,
        }));

        AssertThat(_audio!.PlayingSounds).ContainsExactly(AudioSystem.BagChangeSound);
    }

    [TestCase]
    public async Task A_shift_click_on_a_bag_item_and_on_a_bank_item_each_send_one_move_with_no_target_slot()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId) with { Count = 3 })));

        OpenBank(new BagSlot(2, BuildItem(AppleItemId) with { Count = 5 }));
        ShiftClickBagCell(world, 0);
        ShiftClick(world.Hud.BankWindow.StorageGrid.Slots.GetChild<ItemCell>(2));

        AssertThat(_connection.Sent.OfType<MoveBankItemCommand>()).ContainsExactly(
            new MoveBankItemCommand(StartPlayerId, new StorageMove(StorageSide.Bag, 0, 3, StorageSide.Storage, null)),
            new MoveBankItemCommand(StartPlayerId,
                new StorageMove(StorageSide.Storage, 2, 5, StorageSide.Bag, null)));
    }

    [TestCase]
    public async Task The_deposit_entry_of_the_item_menu_asks_for_the_count_and_sends_the_deposit()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId) with { Count = 3 })));

        OpenBank();
        world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(0).EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true });
        world.Hud.InventoryWindow.MenuTargetButton.EmitSignal(BaseButton.SignalName.Pressed);

        var popup = world.Hud.BankWindow.StorageGrid.QuantityPopup;

        AssertThat(popup.Visible).IsTrue();

        popup.QuantityEdit.Text = "2";
        popup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_connection.Sent.OfType<MoveBankItemCommand>()).ContainsExactly(
            new MoveBankItemCommand(StartPlayerId, new StorageMove(StorageSide.Bag, 0, 2, StorageSide.Storage, null)));
    }

    [TestCase]
    public async Task A_shift_click_into_a_full_bank_sends_nothing_and_writes_the_reason()
    {
        var swords = Enumerable.Range(0, 24).Select(slot => new BagSlot(slot, BuildItem(ShortSwordItemId))).ToArray();
        var world = await EnterWorld(EnterWithBag(swords));

        OpenBank(swords);
        ShiftClickBagCell(world, 0);

        AssertThat(LastSystemMessageText(world)).IsEqual("The bank is full");
        AssertThat(_connection.Sent.OfType<MoveBankItemCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_shift_click_after_the_bank_closes_sends_no_move()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        OpenBank();
        world.Hud.BankWindow.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);
        ShiftClickBagCell(world, 0);

        AssertThat(world.Hud.InventoryWindow.IsBankOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<MoveBankItemCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task The_guild_window_asks_for_the_vault_once_for_each_opening_with_the_permission()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        ShowGuildDetails();
        ShowGuildDetails();

        AssertThat(_connection.Sent.OfType<RequestVaultCommand>())
            .ContainsExactly(new RequestVaultCommand(StartPlayerId));

        world.Hud.CloseGuildWindow();
        ShowGuildDetails();

        AssertThat(_connection.Sent.OfType<RequestVaultCommand>()).HasSize(2);
    }

    [TestCase]
    public async Task On_a_ship_the_vault_request_has_the_world_id_of_the_player()
    {
        await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        ShowGuildDetails();

        AssertThat(_connection.Sent.OfType<RequestVaultCommand>())
            .ContainsExactly(new RequestVaultCommand(StartPlayerId));
    }

    [TestCase]
    public async Task The_vault_tab_comes_and_goes_with_the_permission_and_a_lost_permission_opens_the_members()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(GuildPermissions.Speak);
        ShowGuildDetails();

        var window = world.Hud.GuildWindow;

        AssertThat(window.VaultTab.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<RequestVaultCommand>()).IsEmpty();

        ChangeOwnPermission(EachVaultPermission);
        PressTab(window.VaultTab);

        AssertThat(window.VaultTab.Visible).IsTrue();
        AssertThat(window.IsVaultOpen).IsTrue();
        AssertThat(window.RowScroll.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<RequestVaultCommand>()).HasSize(1);

        ChangeOwnPermission(GuildPermissions.Speak);

        AssertThat(window.VaultTab.Visible).IsFalse();
        AssertThat(window.IsVaultOpen).IsFalse();
        AssertThat(window.MembersTab.ButtonPressed).IsTrue();
        AssertThat(window.RowScroll.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_vault_sync_opens_no_window_and_its_contents_show_at_the_next_opening()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        FillVault(new BagSlot(0, BuildItem(ShortSwordItemId)), new BagSlot(5, BuildItem(AppleItemId)));

        AssertThat(world.Hud.IsGuildWindowOpen).IsFalse();

        OpenVault(world);

        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.UsedSlots.Text).IsEqual("2 / 48");
    }

    [TestCase]
    public async Task A_change_by_another_member_shows_while_the_vault_tab_is_open()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        OpenVault(world);
        FillVault(new BagSlot(0, BuildItem(ShortSwordItemId)));

        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.UsedSlots.Text).IsEqual("1 / 48");

        FillVault();

        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.UsedSlots.Text).IsEqual("0 / 48");
    }

    [TestCase]
    public async Task The_vault_keeps_its_contents_on_a_map_change()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        FillVault(new BagSlot(0, BuildItem(ShortSwordItemId)));
        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        OpenVault(world);

        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.UsedSlots.Text).IsEqual("1 / 48");
    }

    [TestCase]
    public async Task The_vault_loses_its_contents_when_the_player_leaves_the_guild_or_loses_the_connection()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        FillVault(new BagSlot(0, BuildItem(ShortSwordItemId)));
        _connection.Publish(new GuildStoppedEvent());
        JoinGuild(EachVaultPermission);
        OpenVault(world);

        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.UsedSlots.Text).IsEqual("0 / 0");

        FillVault(new BagSlot(0, BuildItem(ShortSwordItemId)));
        _connection.Publish(new DisconnectedEvent(DisconnectReason.Broken));

        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.UsedSlots.Text).IsEqual("0 / 0");
    }

    [TestCase]
    public async Task A_vault_sync_plays_the_bag_sound_of_its_type()
    {
        await EnterWorldWithAudio();

        JoinGuild(EachVaultPermission);
        FillVault(new BagSlot(0, BuildItem(ShortSwordItemId)));

        AssertThat(_audio!.PlayingSounds).IsEmpty();

        _connection.Publish(new VaultChangedEvent(new BagSync(null, [new BagSlot(0, null)])
        {
            Type = BagSyncType.Bank,
        }));

        AssertThat(_audio!.PlayingSounds).ContainsExactly(AudioSystem.BagChangeSound);
    }

    [TestCase]
    public async Task A_shift_click_on_a_bag_item_sends_one_vault_deposit_and_the_wait_stops_the_next_moves()
    {
        var world = await EnterWorld(EnterWithBag(
            new BagSlot(0, BuildItem(ShortSwordItemId) with { Count = 3 }),
            new BagSlot(1, BuildItem(ShortSwordItemId))));

        JoinGuild(EachVaultPermission);
        FillVault(new BagSlot(2, BuildItem(ShortSwordItemId)));
        OpenVault(world);
        world.Hud.InventoryWindow.Show();

        ShiftClickBagCell(world, 0);
        ShiftClickBagCell(world, 1);

        AssertThat(LastSystemMessageText(world)).IsEqual("The vault is busy. Try again in 3 s.");

        ShiftClick(world.Hud.GuildWindow.VaultView.StorageGrid.Slots.GetChild<ItemCell>(2));
        world.Hud.EmitSignal(HudScreen.SignalName.VaultRearrangeRequested, 2, 9);
        await WaitForFrames(2);

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).ContainsExactly(new MoveVaultItemCommand(
            new StorageMove(StorageSide.Bag, 0, 3, StorageSide.Storage, null)));
        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.Wait.Visible).IsTrue();

        world.Hud.CloseGuildWindow();
        ShowGuildDetails();
        await WaitForFrames(2);

        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.Wait.Visible).IsTrue();
    }

    [TestCase]
    public async Task One_shift_click_of_the_mouse_on_a_bag_item_sends_the_vault_deposit()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        JoinGuild(EachVaultPermission);
        FillVault();
        OpenVault(world);
        world.Hud.InventoryWindow.Show();
        await WaitForFrames(LayoutFrames);

        var viewport = world.GetViewport();
        var center = Center(world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(0));

        await PushMouseMotion(viewport, center, center, 0);

        foreach (var isPressed in new[] { true, false })
        {
            var button = MouseButtonAt(center, isPressed);

            button.ShiftPressed = true;
            viewport.PushInput(button, true);
        }

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).ContainsExactly(new MoveVaultItemCommand(
            new StorageMove(StorageSide.Bag, 0, 1, StorageSide.Storage, null)));
    }

    [TestCase]
    public async Task A_shift_click_on_a_vault_item_sends_one_withdrawal()
    {
        var world = await EnterWorld(EnterWithBag());

        JoinGuild(EachVaultPermission);
        FillVault(new BagSlot(2, BuildItem(AppleItemId) with { Count = 5 }));
        OpenVault(world);
        ShiftClick(world.Hud.GuildWindow.VaultView.StorageGrid.Slots.GetChild<ItemCell>(2));

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).ContainsExactly(new MoveVaultItemCommand(
            new StorageMove(StorageSide.Storage, 2, 5, StorageSide.Bag, null)));
    }

    [TestCase]
    public async Task The_deposit_entry_asks_for_the_count_and_a_lost_permission_closes_the_question()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId) with { Count = 3 })));

        JoinGuild(EachVaultPermission);
        FillVault();
        OpenVault(world);
        OpenBagItemMenu(world, 0);

        AssertThat(world.Hud.InventoryWindow.MenuTargetButton.Text).IsEqual("Deposit");

        world.Hud.InventoryWindow.MenuTargetButton.EmitSignal(BaseButton.SignalName.Pressed);

        var popup = world.Hud.GuildWindow.VaultView.StorageGrid.QuantityPopup;

        AssertThat(popup.Visible).IsTrue();

        ChangeOwnPermission(GuildPermissions.ViewVault | GuildPermissions.Take);

        AssertThat(popup.Visible).IsFalse();

        popup.EmitSignal(QuantityPopup.SignalName.Confirmed, 2);

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_deposit_that_the_vault_refuses_sends_nothing_and_writes_the_reason()
    {
        var swords = Enumerable.Range(0, 48).Select(slot => new BagSlot(slot, BuildItem(ShortSwordItemId))).ToArray();
        var world = await EnterWorld(EnterWithBag(
            new BagSlot(0, BuildItem(ShortSwordItemId) with { IsLocked = true }),
            new BagSlot(1, BuildItem(ShortSwordItemId) with { IsTradable = false }),
            new BagSlot(2, BuildItem(ShortSwordItemId))));

        JoinGuild(EachVaultPermission);
        FillVault(swords);
        OpenVault(world);
        world.Hud.InventoryWindow.Show();

        ShiftClickBagCell(world, 0);
        AssertThat(LastSystemMessageText(world)).IsEqual("This item is locked. It can't go in the vault.");

        ShiftClickBagCell(world, 1);
        AssertThat(LastSystemMessageText(world)).IsEqual("This item can't be traded. It can't go in the vault.");

        ShiftClickBagCell(world, 2);
        AssertThat(LastSystemMessageText(world)).IsEqual("The vault is full");

        _connection.Publish(new BagLockReportedEvent(true));
        ShiftClickBagCell(world, 2);
        AssertThat(LastSystemMessageText(world)).IsEqual("Your bag is locked. Items can't be moved.");

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).IsEmpty();
        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.Wait.Visible).IsFalse();
    }

    [TestCase(BagItemWindow.Bank, "Deposit")]
    [TestCase(BagItemWindow.NpcShop, "Sell")]
    [TestCase(BagItemWindow.Trade, "")]
    [TestCase(BagItemWindow.Stall, "")]
    [TestCase(BagItemWindow.Blacksmith, "")]
    [TestCase(BagItemWindow.Craft, "")]
    [TestCase(BagItemWindow.SeaTrade, "")]
    [TestCase(BagItemWindow.BlackMarket, "")]
    public async Task With_another_window_for_bag_items_open_a_shift_click_and_the_item_menu_use_no_vault(
        BagItemWindow opened, string menuEntry)
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        JoinGuild(EachVaultPermission);
        FillVault();
        OpenVault(world);
        OpenWindow(opened);
        world.Hud.InventoryWindow.Show();

        AssertThat(world.Hud.GuildWindow.IsVaultOpen).IsTrue();

        ShiftClickBagCell(world, 0);
        OpenBagItemMenu(world, 0);

        var entry = world.Hud.InventoryWindow.MenuTargetButton;

        if (world.Hud.InventoryWindow.ItemMenu.Visible)
        {
            AssertThat(entry.Visible ? entry.Text : string.Empty).IsEqual(menuEntry);

            entry.EmitSignal(BaseButton.SignalName.Pressed);
        }

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task An_item_menu_of_the_bank_sends_no_vault_deposit_after_the_bank_closes()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        JoinGuild(EachVaultPermission);
        FillVault();
        OpenVault(world);
        OpenBank();
        OpenBagItemMenu(world, 0);

        var entry = world.Hud.InventoryWindow.MenuTargetButton;

        AssertThat(entry.Visible).IsTrue();

        world.Hud.BankWindow.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);
        entry.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(world.Hud.InventoryWindow.ItemMenu.Visible).IsTrue();
        AssertThat(entry.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<MoveBankItemCommand>()).IsEmpty();
    }

    [TestCase(BagItemWindow.Bank)]
    [TestCase(BagItemWindow.NpcShop)]
    [TestCase(BagItemWindow.Trade)]
    [TestCase(BagItemWindow.Stall)]
    [TestCase(BagItemWindow.Blacksmith)]
    [TestCase(BagItemWindow.Craft)]
    [TestCase(BagItemWindow.SeaTrade)]
    [TestCase(BagItemWindow.BlackMarket)]
    public async Task The_count_question_of_the_deposit_entry_closes_when_another_window_for_bag_items_opens(
        BagItemWindow opened)
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId) with { Count = 3 })));

        JoinGuild(EachVaultPermission);
        FillVault();
        OpenVault(world);
        world.Hud.InventoryWindow.Show();
        OpenBagItemMenu(world, 0);
        world.Hud.InventoryWindow.MenuTargetButton.EmitSignal(BaseButton.SignalName.Pressed);

        var popup = world.Hud.GuildWindow.VaultView.StorageGrid.QuantityPopup;

        AssertThat(popup.Visible).IsTrue();

        OpenWindow(opened);

        AssertThat(world.Hud.GuildWindow.IsVaultOpen).IsTrue();
        AssertThat(popup.Visible).IsFalse();

        popup.EmitSignal(QuantityPopup.SignalName.Confirmed, 2);

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).IsEmpty();
    }

    [TestCase(BagItemWindow.Bank)]
    [TestCase(BagItemWindow.Trade)]
    public async Task The_count_question_of_a_shift_drag_onto_a_vault_slot_stays_when_another_window_opens(
        BagItemWindow opened)
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId) with { Count = 3 })));

        JoinGuild(EachVaultPermission);
        FillVault();
        OpenVault(world);
        world.Hud.GuildWindow.Position = Vector2.Zero;
        await WaitForFrames(2);

        var grid = world.Hud.GuildWindow.VaultView.StorageGrid;

        SetShift(isPressed: true);
        await DropFromBag(world, 0, grid.Slots.GetChild<ItemCell>(4));
        SetShift(isPressed: false);

        AssertThat(grid.QuantityPopup.Visible).IsTrue();

        OpenWindow(opened);

        AssertThat(grid.QuantityPopup.Visible).IsTrue();

        grid.QuantityPopup.QuantityEdit.Text = "2";
        grid.QuantityPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).ContainsExactly(new MoveVaultItemCommand(
            new StorageMove(StorageSide.Bag, 0, 2, StorageSide.Storage, 4)));
    }

    [TestCase]
    public async Task With_the_members_tab_open_a_shift_click_sends_no_vault_deposit()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        JoinGuild(EachVaultPermission);
        FillVault();
        ShowGuildDetails();
        world.Hud.InventoryWindow.Show();
        ShiftClickBagCell(world, 0);

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task With_the_bank_and_the_vault_open_a_drop_of_a_bag_item_works_on_each()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId)),
            new BagSlot(1, BuildItem(ShortSwordItemId))));

        JoinGuild(EachVaultPermission);
        FillVault();
        OpenVault(world);
        OpenBank();
        world.Hud.GuildWindow.Position = Vector2.Zero;
        world.Hud.BankWindow.Position = new Vector2(740, 0);
        world.Hud.InventoryWindow.Position = new Vector2(740, 420);
        await WaitForFrames(2);

        await DropFromBag(world, 0, world.Hud.GuildWindow.VaultView.StorageGrid.Slots.GetChild<ItemCell>(4));
        await DropFromBag(world, 1, world.Hud.BankWindow.StorageGrid.Slots.GetChild<ItemCell>(6));

        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).ContainsExactly(new MoveVaultItemCommand(
            new StorageMove(StorageSide.Bag, 0, 1, StorageSide.Storage, 4)));
        AssertThat(_connection.Sent.OfType<MoveBankItemCommand>()).ContainsExactly(
            new MoveBankItemCommand(StartPlayerId, new StorageMove(StorageSide.Bag, 1, 1, StorageSide.Storage, 6)));
    }

    [TestCase]
    public async Task The_gold_line_shows_on_each_tab_with_the_permission_and_follows_each_change()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        ChangeVaultGold(9_223_372_036_854_775_807);
        JoinGuild(EachVaultPermission);
        ShowGuildDetails();

        var window = world.Hud.GuildWindow;

        AssertThat(window.MembersTab.ButtonPressed).IsTrue();
        AssertThat(window.VaultGoldLine.Visible).IsTrue();
        AssertThat(window.VaultGoldLabel.Text).IsEqual("9,223,372,036,854,775,807");

        ChangeVaultGold(4_294_967_296);

        AssertThat(window.VaultGoldLabel.Text).IsEqual("4,294,967,296");

        PressTab(window.VaultTab);

        AssertThat(window.VaultGoldLine.Visible).IsTrue();
        AssertThat(window.VaultGoldActions.IsVisibleInTree()).IsTrue();

        ChangeOwnPermission(GuildPermissions.Speak);

        AssertThat(window.VaultGoldLine.Visible).IsFalse();
        AssertThat(window.VaultGoldActions.IsVisibleInTree()).IsFalse();
    }

    [TestCase]
    public async Task Before_the_first_vault_gold_and_after_a_guild_stop_the_gold_line_claims_no_amount()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        ShowGuildDetails();

        AssertThat(world.Hud.GuildWindow.VaultGoldLabel.Text).IsEqual("—");

        ChangeVaultGold(500);
        _connection.Publish(new GuildStoppedEvent());
        JoinGuild(EachVaultPermission);
        ShowGuildDetails();

        AssertThat(world.Hud.GuildWindow.VaultGoldLabel.Text).IsEqual("—");
    }

    [TestCase]
    public async Task The_vault_gold_stays_on_a_map_change()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        ChangeVaultGold(500);
        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        ShowGuildDetails();

        AssertThat(world.Hud.GuildWindow.VaultGoldLabel.Text).IsEqual("500");
    }

    [TestCase]
    public async Task A_gold_deposit_with_a_locked_bag_goes_out_once_and_its_wait_blocks_the_item_moves()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        JoinGuild(EachVaultPermission);
        FillVault(new BagSlot(2, BuildItem(ShortSwordItemId)));
        ChangeVaultGold(500);
        ChangePlayerGold(3_000);
        OpenVault(world);
        _connection.Publish(new BagLockReportedEvent(true));

        var actions = world.Hud.GuildWindow.VaultGoldActions;

        actions.DepositButton.EmitSignal(BaseButton.SignalName.Pressed);
        actions.QuantityPopup.QuantityEdit.Text = "3000";
        actions.QuantityPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        _connection.Publish(new BagLockReportedEvent(false));
        ShiftClick(world.Hud.GuildWindow.VaultView.StorageGrid.Slots.GetChild<ItemCell>(2));
        world.Hud.EmitSignal(HudScreen.SignalName.VaultGoldWithdrawalRequested, 1);
        await WaitForFrames(2);

        AssertThat(_connection.Sent.OfType<DepositVaultGoldCommand>())
            .ContainsExactly(new DepositVaultGoldCommand(3_000));
        AssertThat(_connection.Sent.OfType<WithdrawVaultGoldCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<MoveVaultItemCommand>()).IsEmpty();
        AssertThat(world.Hud.GuildWindow.VaultView.StorageGrid.Wait.Visible).IsTrue();
        AssertThat(actions.WithdrawButton.Disabled).IsTrue();
    }

    [TestCase]
    public async Task An_item_move_disables_the_gold_buttons()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        JoinGuild(EachVaultPermission);
        FillVault();
        ChangeVaultGold(500);
        ChangePlayerGold(3_000);
        OpenVault(world);

        var actions = world.Hud.GuildWindow.VaultGoldActions;

        AssertThat(actions.DepositButton.Disabled).IsFalse();
        AssertThat(actions.WithdrawButton.Disabled).IsFalse();

        world.Hud.InventoryWindow.Show();
        ShiftClickBagCell(world, 0);
        await WaitForFrames(2);

        AssertThat(actions.DepositButton.Disabled).IsTrue();
        AssertThat(actions.WithdrawButton.Disabled).IsTrue();
    }

    [TestCase]
    public async Task On_a_ship_the_limit_of_a_gold_deposit_is_the_gold_of_the_player()
    {
        var world = await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        FillVault();
        ChangePlayerGold(3_000);
        OpenVault(world);

        var actions = world.Hud.GuildWindow.VaultGoldActions;

        actions.DepositButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(actions.QuantityPopup.MessageLabel.Text).IsEqual("Deposit how much gold? You have 3,000.");
    }

    [TestCase]
    public async Task A_confirmed_gold_action_above_the_present_limit_sends_nothing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(EachVaultPermission);
        ChangeVaultGold(500);
        ChangePlayerGold(3_000);
        OpenVault(world);
        world.Hud.EmitSignal(HudScreen.SignalName.VaultGoldWithdrawalRequested, 501);
        world.Hud.EmitSignal(HudScreen.SignalName.VaultGoldDepositRequested, 3_001);
        ChangeOwnPermission(GuildPermissions.ViewVault);
        world.Hud.EmitSignal(HudScreen.SignalName.VaultGoldWithdrawalRequested, 1);
        world.Hud.EmitSignal(HudScreen.SignalName.VaultGoldDepositRequested, 1);

        AssertThat(_connection.Sent.OfType<DepositVaultGoldCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<WithdrawVaultGoldCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task The_logs_tab_asks_for_the_log_once_for_each_opening()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(GuildPermissions.ViewVault);
        ShowGuildDetails();

        var window = world.Hud.GuildWindow;

        AssertThat(_connection.Sent.OfType<RequestVaultLogCommand>()).IsEmpty();

        PressTab(window.LogsTab);
        PressTab(window.LogsTab);
        ShowGuildDetails();

        AssertThat(_connection.Sent.OfType<RequestVaultLogCommand>())
            .ContainsExactly(new RequestVaultLogCommand(StartPlayerId));

        ReceiveVaultLog(14, 13);

        AssertThat(CountShownLogRows(world)).IsEqual(13);

        PressTab(window.MembersTab);
        PressTab(window.LogsTab);

        AssertThat(_connection.Sent.OfType<RequestVaultLogCommand>()).HasSize(2);
        AssertThat(CountShownLogRows(world)).IsEqual(0);
        AssertThat(window.VaultLogPager.IsVisibleInTree()).IsFalse();

        world.Hud.CloseGuildWindow();
        ShowGuildDetails();

        AssertThat(_connection.Sent.OfType<RequestVaultLogCommand>()).HasSize(3);
    }

    [TestCase]
    public async Task The_logs_tab_comes_and_goes_with_the_permission_and_a_lost_permission_opens_the_members()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(GuildPermissions.Speak);
        ShowGuildDetails();

        var window = world.Hud.GuildWindow;

        AssertThat(window.LogsTab.Visible).IsFalse();

        ChangeOwnPermission(EachVaultPermission);
        PressTab(window.LogsTab);
        ReceiveVaultLog(14, 13);

        AssertThat(window.LogsTab.Visible).IsTrue();
        AssertThat(window.VaultLogView.IsVisibleInTree()).IsTrue();
        AssertThat(window.VaultLogPager.IsVisibleInTree()).IsTrue();
        AssertThat(window.VaultGoldLine.Visible).IsTrue();
        AssertThat(window.VaultGoldActions.IsVisibleInTree()).IsFalse();
        AssertThat(window.RowScroll.Visible).IsFalse();
        AssertThat(window.IsVaultOpen).IsFalse();

        ChangeOwnPermission(GuildPermissions.Speak);

        AssertThat(window.LogsTab.Visible).IsFalse();
        AssertThat(window.VaultLogView.Visible).IsFalse();
        AssertThat(window.VaultLogPager.Visible).IsFalse();
        AssertThat(window.MembersTab.ButtonPressed).IsTrue();
        AssertThat(window.RowScroll.Visible).IsTrue();
    }

    [TestCase]
    public async Task Next_and_previous_go_through_the_log_and_ask_for_each_page_once()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(GuildPermissions.ViewVault);
        ShowGuildDetails();
        PressTab(world.Hud.GuildWindow.LogsTab);
        ReceiveVaultLog(16, 13);

        var pager = world.Hud.GuildWindow.VaultLogPager;

        AssertThat(pager.PageLabel.Text).IsEqual("1 / 2");
        AssertThat(pager.PreviousButton.Disabled).IsTrue();
        AssertThat(pager.NextButton.Disabled).IsFalse();

        pager.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
        pager.NextButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(pager.PageLabel.Text).IsEqual("1 / 2");
        AssertThat(pager.NextButton.Disabled).IsTrue();

        _connection.Publish(new VaultLogPageReceivedEvent(BuildLogEntries(3)));

        AssertThat(pager.PageLabel.Text).IsEqual("2 / 2");
        AssertThat(pager.PreviousButton.Disabled).IsFalse();
        AssertThat(pager.NextButton.Disabled).IsTrue();
        AssertThat(CountShownLogRows(world)).IsEqual(3);

        pager.PreviousButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(CountShownLogRows(world)).IsEqual(13);

        pager.NextButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(pager.PageLabel.Text).IsEqual("2 / 2");
        AssertThat(_connection.Sent.OfType<RequestVaultLogPageCommand>())
            .ContainsExactly(new RequestVaultLogPageCommand(StartPlayerId, 13));
    }

    [TestCase]
    public async Task An_empty_log_shows_its_text_and_no_page_buttons()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(GuildPermissions.ViewVault);
        ShowGuildDetails();
        PressTab(world.Hud.GuildWindow.LogsTab);
        ReceiveVaultLog(0, 0);

        AssertThat(world.Hud.GuildWindow.VaultLogView.EmptyLabel.IsVisibleInTree()).IsTrue();
        AssertThat(world.Hud.GuildWindow.VaultLogPager.IsVisibleInTree()).IsFalse();
    }

    [TestCase]
    public async Task A_member_that_leaves_becomes_a_former_member_in_the_open_log()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(GuildPermissions.ViewVault);
        ShowGuildDetails();
        PressTab(world.Hud.GuildWindow.LogsTab);
        ReceiveVaultLog(1, 1);

        var row = world.Hud.GuildWindow.VaultLogView.Rows.GetChild<VaultLogRowView>(0);

        AssertThat(row.MemberLabel.Text).IsEqual("Anne");

        _connection.Publish(new GuildMemberRemovedEvent(StrangerId));

        AssertThat(row.MemberLabel.Text).IsEqual("Former member");
        AssertThat(_connection.Sent.OfType<RequestVaultLogCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task A_guild_stop_and_a_lost_connection_remove_the_log()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        JoinGuild(GuildPermissions.ViewVault);
        ShowGuildDetails();
        PressTab(world.Hud.GuildWindow.LogsTab);
        ReceiveVaultLog(14, 13);
        _connection.Publish(new GuildStoppedEvent());
        JoinGuild(GuildPermissions.ViewVault);
        ShowGuildDetails();

        AssertThat(CountShownLogRows(world)).IsEqual(0);

        ReceiveVaultLog(14, 13);
        _connection.Publish(new DisconnectedEvent(DisconnectReason.Broken));

        AssertThat(CountShownLogRows(world)).IsEqual(0);
        AssertThat(world.Hud.GuildWindow.VaultLogPager.IsVisibleInTree()).IsFalse();
    }

    private void ReceiveVaultLog(int entryCount, int pageEntryCount)
    {
        _connection.Publish(new VaultLogReceivedEvent(entryCount, BuildLogEntries(pageEntryCount)));
    }

    private static VaultLogEntry[] BuildLogEntries(int count)
    {
        return Enumerable.Repeat(new VaultLogEntry(DateTimeOffset.UnixEpoch, unchecked((ushort)StrangerId), true, null,
            500), count).ToArray();
    }

    private static int CountShownLogRows(WorldScene world)
    {
        return world.Hud.GuildWindow.VaultLogView.Rows.GetChildren().Cast<VaultLogRowView>()
            .Count(row => row.Visible);
    }

    private void ChangeVaultGold(long gold)
    {
        _connection.Publish(new VaultGoldChangedEvent(gold));
    }

    private void ChangePlayerGold(long gold)
    {
        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Trade,
            new ChangedAttributes { Gold = gold }));
    }

    private void OpenWindow(BagItemWindow window)
    {
        switch (window)
        {
            case BagItemWindow.Bank:
                OpenBank();

                break;
            case BagItemWindow.NpcShop:
                _connection.Publish(new NpcShopOpenedEvent(StrangerId,
                    [new NpcShopPage(NpcShopPageKind.Other, [1])]));

                break;
            case BagItemWindow.Trade:
                _connection.Publish(new TradeStartedEvent(TradeKind.Character, StrangerId, StartPlayerId));

                break;
            case BagItemWindow.Stall:
                _connection.Publish(new StallShownEvent(StrangerId, "Fresh fruit", []));

                break;
            case BagItemWindow.Blacksmith:
                _connection.Publish(new ForgeOpenedEvent(ForgeKind.Forge));

                break;
            case BagItemWindow.Craft:
                _connection.Publish(new CraftWindowOpenedEvent(CraftSkill.Cooking));

                break;
            case BagItemWindow.SeaTrade:
                _connection.Publish(new SeaTradeOpenedEvent(StrangerId, StartShipId,
                    new SeaTradeItems([new SeaTradeItem(1, 10, 100, 0)], [])));

                break;
            case BagItemWindow.BlackMarket:
                _connection.Publish(new BlackMarketOpenedEvent(StrangerId,
                    [new BlackMarketExchange(1, 3, 1, 1, 0)]));

                break;
        }
    }

    private void JoinGuild(GuildPermissions permission)
    {
        _connection.Publish(new GuildMemberPageReceivedEvent(0, new GuildHeader(5, "Crew", StrangerId),
        [
            new GuildMember(StrangerId, "Anne", "Cleric", 30, true, EachVaultPermission),
            new GuildMember(StartPlayerId, "T1", "Champion", 40, true, permission),
        ], true));
    }

    private void ChangeOwnPermission(GuildPermissions permission)
    {
        _connection.Publish(new GuildMemberPermissionChangedEvent(StartPlayerId, permission));
    }

    private void ShowGuildDetails()
    {
        _connection.Publish(new GuildDetailsReceivedEvent(
            new GuildSummary(5, "Crew", "Yarr", "Anne", 80, 0, 1), []));
    }

    private void OpenVault(WorldScene world)
    {
        ShowGuildDetails();
        PressTab(world.Hud.GuildWindow.VaultTab);
    }

    private void FillVault(params BagSlot[] slots)
    {
        _connection.Publish(new VaultChangedEvent(new BagSync(48, slots)));
    }

    private static void PressTab(Button tab)
    {
        tab.ButtonPressed = true;
        tab.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static void OpenBagItemMenu(WorldScene world, int slot)
    {
        world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(slot).EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true });
    }

    private static void SetShift(bool isPressed)
    {
        Input.ParseInputEvent(new InputEventKey
        {
            Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = isPressed,
        });
        Input.FlushBufferedEvents();
    }

    private async Task DropFromBag(WorldScene world, int bagSlot, Control target)
    {
        var viewport = world.GetViewport();
        var end = Center(target);

        world.Hud.ForceDrag(new DragPayload { Source = DragSource.Bag, Slot = bagSlot }, new Control());

        foreach (var position in new[] { end - new Vector2(2, 2), end })
        {
            viewport.PushInput(new InputEventMouseMotion
            {
                Position = position, GlobalPosition = position, ButtonMask = MouseButtonMask.Left,
            }, true);
            await WaitForFrames(1);
        }

        viewport.PushInput(new InputEventMouseButton
        {
            Position = end, GlobalPosition = end, ButtonIndex = MouseButton.Left, Pressed = false,
        }, true);
        await WaitForFrames(1);
    }

    private void OpenBank(params BagSlot[] slots)
    {
        _connection.Publish(new BankChangedEvent(new BagSync(24, slots)));
    }

    [TestCase]
    public async Task A_repair_start_opens_the_bag_and_holds_the_repair_cursor_and_esc_ends_both()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new ItemRepairStartedEvent());

        AssertThat(world.Hud.IsRepairing).IsTrue();
        AssertThat(world.Hud.IsInventoryOpen).IsTrue();
        AssertThat(_cursorService.Resolve(Input.CursorShape.Arrow, false)).IsEqual(CursorKey.Repair);

        world.GetViewport().PushInput(new InputEventAction { Action = CancelAction, Pressed = true });

        AssertThat(world.Hud.IsRepairing).IsFalse();
        AssertThat(world.Hud.IsInventoryOpen).IsFalse();
        AssertThat(_cursorService.IsHolding).IsFalse();
        AssertThat(world.GameMenu.IsOpen).IsFalse();
    }

    [TestCase]
    public async Task The_repair_cursor_comes_back_after_the_hold_of_another_cursor_ends()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new ItemRepairStartedEvent());
        _cursorService.Hold(WorldCursor.Skill);
        _cursorService.Release();
        await WaitForFrames(1);

        AssertThat(world.Hud.IsRepairing).IsTrue();
        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Repair);
    }

    [TestCase]
    public async Task A_repair_end_leaves_open_the_bag_that_was_open_at_the_start()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        ToggleInventory(world);
        _connection.Publish(new ItemRepairStartedEvent());
        world.Hud.EndRepair();

        AssertThat(world.Hud.IsInventoryOpen).IsTrue();
        AssertThat(world.Hud.InventoryWindow.IsRepairing).IsFalse();
    }

    [TestCase]
    public async Task A_left_click_on_a_bag_item_in_repair_asks_the_price_and_the_confirm_sends_yes()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        _connection.Publish(new ItemRepairStartedEvent());
        ClickBagCell(world, 0);

        AssertThat(_connection.Sent.OfType<RepairBagItemCommand>().Single())
            .IsEqual(new RepairBagItemCommand(StartPlayerId, world.Player!.State.Handle, 0));

        _connection.Publish(new ItemRepairRequestedEvent("Short Sword", 1250));

        var popup = world.Hud.RepairConfirmPopup;
        AssertThat(popup.Visible).IsTrue();
        AssertThat(popup.MessageLabel.Text).IsEqual("Repair Short Sword?");
        AssertThat(popup.PriceAmount.Text).IsEqual("1,250");

        popup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_connection.Sent.OfType<AnswerItemRepairCommand>().Single())
            .IsEqual(new AnswerItemRepairCommand(true));
        AssertThat(world.Hud.IsRepairing).IsTrue();
    }

    [TestCase]
    public async Task The_tooltip_of_a_bag_item_compares_no_equipped_item_in_repair()
    {
        var entered = EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId)));
        var equipment = new BagItem?[CharacterInventory.EquipmentSlotCount];

        equipment[(int)EquipmentSlot.RightHand] = BuildItem(ShortSwordItemId);

        var world = await EnterWorld(new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character,
            entered.Bag, entered.IsBagLocked, equipment, entered.Ships, entered.MainCharacterId)
        {
            SkillBag = entered.SkillBag,
        });
        var inventory = world.Hud.InventoryWindow;
        var cell = inventory.BagGrid.GetChild<ItemCell>(0);

        _connection.Publish(new ItemRepairStartedEvent());
        cell.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(inventory.Tooltip.Visible).IsTrue();
        AssertThat(inventory.Tooltip.EquippedTooltips.Visible).IsFalse();

        world.Hud.EndRepair();
        ToggleInventory(world);
        cell.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(inventory.Tooltip.EquippedTooltips.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_cancel_of_the_repair_price_sends_no()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        _connection.Publish(new ItemRepairStartedEvent());
        ClickBagCell(world, 0);
        _connection.Publish(new ItemRepairRequestedEvent("Short Sword", 40));
        world.Hud.RepairConfirmPopup.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_connection.Sent.OfType<AnswerItemRepairCommand>().Single())
            .IsEqual(new AnswerItemRepairCommand(false));
    }

    [TestCase]
    public async Task A_repair_price_with_the_bag_closed_sends_no()
    {
        await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new ItemRepairRequestedEvent("Short Sword", 40));

        AssertThat(_connection.Sent.OfType<AnswerItemRepairCommand>().Single())
            .IsEqual(new AnswerItemRepairCommand(false));
    }

    [TestCase]
    public async Task A_bag_close_with_the_repair_price_open_sends_no_one_time()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        _connection.Publish(new ItemRepairStartedEvent());
        ClickBagCell(world, 0);
        _connection.Publish(new ItemRepairRequestedEvent("Short Sword", 40));
        world.Hud.CloseInventory();

        AssertThat(world.Hud.RepairConfirmPopup.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<AnswerItemRepairCommand>().Single())
            .IsEqual(new AnswerItemRepairCommand(false));
    }

    [TestCase]
    public async Task A_left_click_on_an_equipped_item_in_repair_asks_with_the_equipment_slot()
    {
        var entered = EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition);
        var equipment = new BagItem?[CharacterInventory.EquipmentSlotCount];

        equipment[(int)EquipmentSlot.RightHand] = BuildItem(ShortSwordItemId);

        var world = await EnterWorld(new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character,
            entered.Bag, entered.IsBagLocked, equipment, entered.Ships, entered.MainCharacterId)
        {
            SkillBag = entered.SkillBag,
        });

        _connection.Publish(new ItemRepairStartedEvent());
        world.Hud.InventoryWindow.RightColumn.GetChild<ItemCell>(0).EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });

        AssertThat(_connection.Sent.OfType<RepairEquippedItemCommand>().Single().Slot)
            .IsEqual(EquipmentSlot.RightHand);
    }

    [TestCase]
    public async Task A_left_click_on_a_consumable_in_repair_shows_that_it_cannot_be_repaired_and_asks_nothing()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(AppleItemId))));

        _connection.Publish(new ItemRepairStartedEvent());
        ClickBagCell(world, 0);

        AssertThat(LastSystemMessageText(world)).IsEqual("Unable to repair Apple!");
        AssertThat(_connection.Sent.OfType<RepairBagItemCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_right_click_on_a_bag_item_in_repair_ends_the_repair_and_opens_no_item_menu()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId))));

        _connection.Publish(new ItemRepairStartedEvent());
        await WaitForFrames(1);

        var cell = world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(0).GetGlobalRect().GetCenter();

        world.GetViewport().PushInput(new InputEventMouseMotion { Position = cell, GlobalPosition = cell }, true);
        await WaitForFrames(HoverFrames);
        world.GetViewport().PushInput(MouseButtonAt(cell, isPressed: true, MouseButton.Right), true);
        world.GetViewport().PushInput(MouseButtonAt(cell, isPressed: false, MouseButton.Right), true);

        AssertThat(world.Hud.IsRepairing).IsFalse();
        AssertThat(world.Hud.InventoryWindow.ItemMenu.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_left_click_on_the_world_ends_the_repair()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new ItemRepairStartedEvent());
        await WaitForFrames(1);

        var point = new Vector2(8f, world.GetViewport().GetVisibleRect().Size.Y / 2f);

        world.GetViewport().PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);
        await WaitForFrames(HoverFrames);
        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: false), true);

        AssertThat(world.Hud.IsRepairing).IsFalse();
        AssertThat(_cursorService.IsHolding).IsFalse();
    }

    [TestCase]
    public async Task An_npc_window_and_a_map_change_end_the_repair()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new ItemRepairStartedEvent());
        _connection.Publish(new NpcShopOpenedEvent(StrangerId, [new NpcShopPage(NpcShopPageKind.Other, [1])]));

        AssertThat(world.Hud.IsRepairing).IsFalse();
        AssertThat(world.Hud.InventoryWindow.IsSellingToShop).IsTrue();

        _connection.Publish(new ItemRepairStartedEvent());
        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        AssertThat(world.Hud.IsRepairing).IsFalse();
        AssertThat(_cursorService.IsHolding).IsFalse();
    }

    [TestCase]
    public async Task A_shift_click_on_a_bag_stack_in_the_npc_shop_sells_255_items_and_opens_no_trade_box()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId) with { Count = 300 })));

        _connection.Publish(new NpcShopOpenedEvent(StrangerId, [new NpcShopPage(NpcShopPageKind.Other, [1])]));
        ShiftClickBagCell(world, 0);

        AssertThat(_connection.Sent.OfType<SellBagItemCommand>())
            .ContainsExactly(new SellBagItemCommand(StrangerId, 0, 255));
        AssertThat(world.Hud.IsNpcShopTradeBoxOpen).IsFalse();
    }

    [TestCase]
    public async Task A_shift_click_on_an_item_of_a_locked_bag_sells_nothing()
    {
        var entered = EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId)));
        var world = await EnterWorld(new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character,
            entered.Bag, true, entered.Equipment, entered.Ships, entered.MainCharacterId)
        {
            SkillBag = entered.SkillBag,
        });

        _connection.Publish(new NpcShopOpenedEvent(StrangerId, [new NpcShopPage(NpcShopPageKind.Other, [1])]));
        ShiftClickBagCell(world, 0);

        AssertThat(_connection.Sent.OfType<SellBagItemCommand>()).IsEmpty();
        AssertThat(world.Hud.IsNpcShopTradeBoxOpen).IsFalse();
    }

    [TestCase]
    public async Task The_sell_entry_of_the_item_menu_opens_the_trade_box_with_the_full_stack()
    {
        var world = await EnterWorld(EnterWithBag(new BagSlot(0, BuildItem(ShortSwordItemId) with { Count = 3 })));

        _connection.Publish(new NpcShopOpenedEvent(StrangerId, [new NpcShopPage(NpcShopPageKind.Other, [1])]));
        world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(0).EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true });
        world.Hud.InventoryWindow.MenuTargetButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(world.Hud.IsNpcShopTradeBoxOpen).IsTrue();
        AssertThat(world.Hud.NpcShopTradeBox.Sale!.MaximumCount).IsEqual(3);
        AssertThat(_connection.Sent.OfType<SellBagItemCommand>()).IsEmpty();
    }

    private static void ShiftClickBagCell(WorldScene world, int slot)
    {
        ShiftClick(world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(slot));
    }

    private static void ShiftClick(ItemCell cell)
    {
        foreach (var isPressed in new[] { true, false })
        {
            cell.EmitSignal(Control.SignalName.GuiInput, new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = isPressed, ShiftPressed = true,
            });
        }
    }

    private static MapEnteredEvent EnterWithBag(params BagSlot[] slots)
    {
        var entered = EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition);

        return new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character, new BagSync(24, slots),
            entered.IsBagLocked, entered.Equipment, entered.Ships, entered.MainCharacterId)
        {
            SkillBag = entered.SkillBag,
        };
    }

    private static void ClickBagCell(WorldScene world, int slot)
    {
        world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(slot).EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
    }

    [TestCase]
    public async Task Cancel_of_a_harbor_list_asks_the_server_for_the_first_page_of_the_npc_dialog()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new DockListShownEvent(StrangerId, DockListType.Supply,
            [new DockShip(ShipName, DockShipState.LowFuel)]));
        world.Hud.LaunchListWindow.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_connection.Sent.OfType<OpenNpcDialogCommand>().Single().NpcId).IsEqual(StrangerId);
        AssertThat(world.Hud.LaunchListWindow.IsOpen).IsFalse();
    }

    [TestCase]
    public async Task A_ship_build_start_opens_the_ship_build_window_with_the_ship_of_the_ship()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new ShipBuildStartedEvent(BuildShipBuild(0, BuildCost)));

        AssertThat(world.Hud.IsShipBuildOpen).IsTrue();
        AssertThat(world.Hud.ShipBuildWindow.Note).IsEqual(ShipTypeName);
        AssertThat(world.Hud.ShipBuildWindow.Portrait.Stage.GetChildCount()).IsEqual(1);
    }

    [TestCase]
    public async Task A_part_step_sends_the_part_change_and_the_reply_changes_the_ship_and_the_cost()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.ShipBuildWindow;

        _connection.Publish(new ShipBuildStartedEvent(BuildShipBuild(0, BuildCost)));

        var shipBefore = window.Portrait.Stage.GetChild(0);

        window.Parts.GetChild<ShipBuildPartRow>((int)ShipBuildSlot.Bow).PreviousButton.EmitSignal(BaseButton.SignalName.Pressed);
        _connection.Publish(new ShipBuildChangedEvent(BuildShipBuild(LastBowIndex, BuildCost + BowPrice)));

        var change = _connection.Sent.OfType<ChangeShipBuildCommand>().Single();

        AssertThat(new[] { change.BowIndex, change.EngineIndex, change.CannonIndex, change.ComponentIndex })
            .ContainsExactly(-1, 0, 0, 0);
        AssertThat(ReferenceEquals(window.Portrait.Stage.GetChild(0), shipBefore)).IsFalse();
        AssertThat(window.Portrait.Stage.GetChildCount()).IsEqual(1);
        AssertThat(window.CostLabel.Text).IsEqual("31,000");
        AssertThat(window.CostChangeLabel.Text).IsEqual($"+{BowPrice}");
    }

    [TestCase]
    public async Task Cancel_of_the_ship_build_window_closes_it_and_sends_the_cancel()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new ShipBuildStartedEvent(BuildShipBuild(0, BuildCost)));
        world.Hud.ShipBuildWindow.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);
        _connection.Publish(new ShipBuildChangedEvent(BuildShipBuild(1, BuildCost)));

        AssertThat(world.Hud.IsShipBuildOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<CancelShipBuildCommand>().Count()).IsEqual(1);
    }

    [TestCase]
    public async Task Confirm_of_the_ship_build_window_sends_the_build_and_no_cancel()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.ShipBuildWindow;

        _connection.Publish(new ShipBuildStartedEvent(BuildShipBuild(2, BuildCost)));
        window.NameField.Text = ShipName;
        window.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        var build = _connection.Sent.OfType<BuildShipCommand>().Single();

        AssertThat(build.Name).IsEqual(ShipName);
        AssertThat(build.BowIndex).IsEqual(2);
        AssertThat(world.Hud.IsShipBuildOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<CancelShipBuildCommand>().Any()).IsFalse();
    }

    [TestCase]
    public async Task A_main_character_change_closes_the_ship_build_window_and_sends_the_cancel()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ship = Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartShipId).Ships[0];

        _connection.Publish(new ShipBuildStartedEvent(BuildShipBuild(0, BuildCost)));
        _connection.Publish(new CharacterAppearedEvent(ship, SeeType.Switch, null));
        _connection.Publish(new MainCharacterChangedEvent(StartPlayerId, StartShipId));

        AssertThat(world.Hud.IsShipBuildOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<CancelShipBuildCommand>().Count()).IsEqual(1);
    }

    [TestCase]
    public async Task Rest_key_on_a_ship_sends_nothing()
    {
        var world = await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));

        PressRestKey(world);

        AssertThat(_connection.Sent.OfType<RestCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task Rest_notice_of_another_player_seats_and_stands_that_player()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = world.Player!.State with { WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId };

        _connection.Publish(new CharacterAppearedEvent(stranger, SeeType.New, null));
        _connection.Publish(new CharacterRestChangedEvent(StrangerId, 90, isResting: true));

        AssertThat(world.CharacterRegistry.Find(StrangerId)!.State.IsResting).IsTrue();

        _connection.Publish(new CharacterRestChangedEvent(StrangerId, 90, isResting: false));

        AssertThat(world.CharacterRegistry.Find(StrangerId)!.State.IsResting).IsFalse();
    }

    [TestCase]
    public async Task Player_killing_and_side_notices_change_the_state_of_that_character()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world), SeeType.New, null));
        _connection.Publish(new PlayerKillingChangedEvent(StrangerId,
            PlayerKillingFlags.Map | PlayerKillingFlags.Guild));
        _connection.Publish(new SideChangedEvent(StrangerId, 2));
        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Own));

        AssertThat(world.CharacterRegistry.Find(StrangerId)!.State.PlayerKilling)
            .IsEqual(PlayerKillingFlags.Map | PlayerKillingFlags.Guild);
        AssertThat(world.CharacterRegistry.Find(StrangerId)!.State.Side).IsEqual(2);
        AssertThat(world.Player!.State.PlayerKilling).IsEqual(PlayerKillingFlags.Own);
    }

    [TestCase]
    public async Task The_map_flag_of_the_main_character_shows_the_zone_banner_with_the_player_killing_zone()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));

        var banner = world.Hud.ZoneBanner;
        await WaitUntil(() => banner.Visible);

        AssertThat(banner.Visible).IsTrue();
        AssertThat(banner.Title.Text).IsEqual("Belmont Plains");
        AssertThat(banner.TopLine.ThemeTypeVariation).IsEqual(ZoneBannerStyle.PlayerKillingLine);
    }

    [TestCase]
    public async Task The_map_flag_of_the_main_character_shows_the_player_killing_zone_banner_on_a_map_that_shows_no_area_names()
    {
        var world = await EnterWorld(EnterOnFoot(PlayerKillingMapName, StartPlayerId, StartShipId,
            PlayerKillingMapPosition));
        var banner = world.Hud.ZoneBanner;

        AssertThat(banner.Visible).IsFalse();

        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId,
            PlayerKillingFlags.Map | PlayerKillingFlags.Guild));
        await WaitUntil(() => banner.Visible);

        AssertThat(banner.Visible).IsTrue();
        AssertThat(banner.TopLine.ThemeTypeVariation).IsEqual(ZoneBannerStyle.PlayerKillingLine);
    }

    [TestCase]
    public async Task Move_notice_of_another_player_in_rest_stands_that_player_up()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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

        var hp = banditCharacter.State.Hp;
        var isKillSent = false;
        var hpAtKeyFrame = -1;

        world.Player.AnimationEvent += (_, name) =>
        {
            if (name == AnimationEvent.Hit && isKillSent && hpAtKeyFrame < 0)
            {
                hpAtKeyFrame = banditCharacter.State.Hp;
            }
        };

        isKillSent = true;
        _connection.Publish(new CharacterHitEvent(BanditId, StartPlayerId, BareHandSkillId,
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null));
        _connection.Publish(new CharacterCastEvent(StartPlayerId, 1, BareHandSkillId, AttackTime, null, null,
            FightStates.TargetDead, new ChangedAttributes(), []));

        AssertThat(banditCharacter.IsDead).IsFalse();

        await WaitUntil(() => world.PlayerAttack.Target == null);

        AssertThat(hpAtKeyFrame).IsEqual(hp);
        AssertThat(banditCharacter.State.Hp).IsEqual(0);
        AssertThat(banditCharacter.IsDead).IsTrue();
        AssertThat(new[] { WaitingAction, FightWaitingAction }).Contains(startedActions[^1].Action);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task Click_on_a_far_monster_walks_into_range_swings_and_sends_again_after_the_server_arrive()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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

        var hp = banditCharacter.State.Hp;
        var hpAtHitEvent = -1;

        world.Player.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin && BareHandActions.Contains(action))
            {
                swingCount++;
            }
            else if (name == AnimationEvent.Hit && hpAtHitEvent < 0)
            {
                hpAtHitEvent = banditCharacter.State.Hp;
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
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = FightId });
        _connection.Publish(new CharacterCastEvent(StartPlayerId, FightId, BareHandSkillId, AttackTime, null, null,
            FightStates.TargetDead, new ChangedAttributes(), []));

        await WaitUntil(() => world.PlayerAttack.Target == null);

        AssertThat(swingCount).IsEqual(1);
        AssertThat(hpAtHitEvent).IsEqual(hp);
        AssertThat(banditCharacter.IsDead).IsTrue();
    }

    [TestCase]
    public async Task A_monster_attack_on_the_main_character_changes_the_hp_at_the_hit_event_of_the_monster_swing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var bandit = world.Player!.State with
        {
            WorldId = BanditId, ControlType = CharacterControlType.Monster, TypeId = BanditTypeId, Name = "Bandit",
            Position = StartPosition + new System.Numerics.Vector2(1.5f, 0f), Handle = BanditHandle, OwnerId = 0,
        };

        _connection.Publish(new CharacterAppearedEvent(bandit, SeeType.New, null));

        var banditCharacter = world.CharacterRegistry.Find(BanditId)!;

        await WaitUntil(() => banditCharacter.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        var hp = world.Player.State.Hp;
        var hpAtHitEvent = -1;
        var hitEventFrame = 0UL;
        var swingActions = new List<int>();

        banditCharacter.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin && BareHandActions.Contains(action))
            {
                swingActions.Add(action);
            }
            else if (name == AnimationEvent.Hit && hpAtHitEvent < 0)
            {
                hpAtHitEvent = world.Player.State.Hp;
                hitEventFrame = Engine.GetProcessFrames();
            }
        };

        _connection.Publish(new CharacterCastEvent(BanditId, FightId, BareHandSkillId, AttackTime, StartPlayerId,
            StartPosition, FightStates.None, new ChangedAttributes(), []));
        _connection.Publish(new CharacterHitEvent(StartPlayerId, BanditId, BareHandSkillId,
            new HitResult(IsDead: false, new ChangedAttributes { Hp = hp - 30 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = FightId });

        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.Player.State.Hp).IsEqual(hp);

        await WaitUntil(() => world.Player.State.Hp != hp);

        AssertThat(swingActions).IsNotEmpty();
        AssertThat(hpAtHitEvent).IsEqual(hp);
        AssertThat(Engine.GetProcessFrames() - hitEventFrame).IsLessEqual(1UL);
        AssertThat(world.Player.State.Hp).IsEqual(hp - 30);
    }

    [TestCase]
    public async Task A_swing_of_another_player_on_a_tree_shakes_the_tree_at_the_hit_key_with_no_hit_and_the_tree_waits_again()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(0f, 1.5f));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);
        var strangerActions = ListStartedActions(stranger);
        var startedActions = ListStartedActions(tree);

        _connection.Publish(new CharacterCastEvent(StrangerId, FightId, WoodcuttingSkillId, AttackTime, TreeId,
            tree.State.Position, FightStates.None, new ChangedAttributes(), []));

        await WaitUntil(() => strangerActions.Count > 0);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(startedActions).NotContains(TreeShakeAction);

        await WaitUntil(() => startedActions.Contains(TreeShakeAction));

        AssertThat(tree.State.Hp).IsEqual(ResourceMaxHp);

        await WaitUntil(() => startedActions.SkipWhile(action => action != TreeShakeAction).Count() > 1);

        AssertThat(startedActions.SkipWhile(action => action != TreeShakeAction).Skip(1).First())
            .IsIn(WaitingAction, FightWaitingAction);
    }

    [TestCase]
    public async Task A_hit_that_takes_an_ore_to_half_hp_plays_the_middle_ore_pose()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await AddStranger(world, StartPosition + new System.Numerics.Vector2(0f, 1.5f));

        var ore = await AddResource(world, OreId, OreHandle, CrystalOreTypeId, CharacterControlType.MonsterMine);
        var startedActions = ListStartedActions(ore);

        _connection.Publish(new CharacterCastEvent(StrangerId, FightId, MiningSkillId, AttackTime, OreId,
            ore.State.Position, FightStates.None, new ChangedAttributes(), []));
        _connection.Publish(new CharacterHitEvent(OreId, StrangerId, MiningSkillId,
            new HitResult(IsDead: false, new ChangedAttributes { Hp = 5 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = FightId });

        AssertThat(startedActions).NotContains(OreMiddlePoseAction);

        await WaitUntil(() => ore.State.Hp != ResourceMaxHp);

        AssertThat(startedActions).Contains(OreMiddlePoseAction);
    }

    [TestCase]
    public async Task A_hit_on_a_tree_from_a_monster_does_not_shake_the_tree()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(0f, 1.5f));

        await WaitUntil(() => bandit.IsBodyShown);

        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);
        var startedActions = ListStartedActions(tree);

        _connection.Publish(new CharacterCastEvent(BanditId, FightId, BareHandSkillId, AttackTime, TreeId,
            tree.State.Position, FightStates.None, new ChangedAttributes(), []));
        _connection.Publish(new CharacterHitEvent(TreeId, BanditId, BareHandSkillId,
            new HitResult(IsDead: false, new ChangedAttributes { Hp = ResourceMaxHp - 1 }), null,
            isCritical: false, isMissed: false, knockBackPosition: null) { FightId = FightId });

        await WaitUntil(() => tree.State.Hp != ResourceMaxHp);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(startedActions).NotContains(TreeShakeAction);
    }

    [TestCase]
    public async Task An_ore_that_comes_into_sight_at_low_hp_shows_the_low_ore_pose()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ore = await AddResource(world, OreId, OreHandle, CrystalOreTypeId, CharacterControlType.MonsterMine,
            hp: 2, waitsForBody: false);
        var startedActions = ListStartedActions(ore);

        await WaitUntil(() => ore.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(startedActions).Contains(OreLowPoseAction);
        AssertThat(startedActions).NotContains(WaitingAction, FightWaitingAction);
    }

    [TestCase]
    public async Task A_resource_that_comes_into_sight_in_the_spawn_state_fades_in()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree,
            lifeState: CharacterLifeState.Spawning, waitsForBody: false);

        await WaitUntil(() => tree.IsBodyShown);

        AssertThat(BodyMeshes(tree).Max(mesh => mesh.Transparency)).IsGreater(0.5f);

        await WaitUntil(() => BodyMeshes(tree).All(mesh => mesh.Transparency == 0f));

        AssertThat(BodyMeshes(tree).All(mesh => mesh.Transparency == 0f)).IsTrue();
    }

    [TestCase]
    public async Task A_hit_state_block_changes_the_state_list_at_the_hit_after_the_hp_and_a_state_sync_on_the_next_frame()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var bandit = world.Player!.State with
        {
            WorldId = BanditId, ControlType = CharacterControlType.Monster, TypeId = BanditTypeId, Name = "Bandit",
            Position = StartPosition + new System.Numerics.Vector2(1.5f, 0f), Handle = BanditHandle, OwnerId = 0,
        };

        _connection.Publish(new CharacterAppearedEvent(bandit, SeeType.New, null));

        var banditCharacter = world.CharacterRegistry.Find(BanditId)!;

        await WaitUntil(() => banditCharacter.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        var hp = world.Player.State.Hp;
        var hpAtStateChange = -1;
        int[]? statesAtHitEvent = null;

        world.Player.SkillStates.Changed += _ =>
        {
            if (hpAtStateChange < 0)
            {
                hpAtStateChange = world.Player.State.Hp;
            }
        };
        banditCharacter.AnimationEvent += (_, name) =>
        {
            if (name == AnimationEvent.Hit && statesAtHitEvent == null)
            {
                statesAtHitEvent = ListStateIds(world.Player);
            }
        };

        _connection.Publish(new CharacterCastEvent(BanditId, FightId, BareHandSkillId, AttackTime, StartPlayerId,
            StartPosition, FightStates.None, new ChangedAttributes(), []));
        _connection.PublishHitWithStates(StartPlayerId, BanditId, BareHandSkillId, FightId,
            [new CharacterSkillState(ShadowSlashStateId, 1)], hp - 30);
        _connection.PublishStateList(StartPlayerId,
            new CharacterSkillState(ShadowSlashStateId, 1, TimeSpan.FromSeconds(5)),
            new CharacterSkillState(StealthStateId, 2, TimeSpan.FromSeconds(30)));

        await WaitForFrames(SceneChangeFrames);

        AssertThat(ListStateIds(world.Player)).IsEmpty();

        await WaitUntil(() => world.Player.State.Hp != hp);

        AssertThat(statesAtHitEvent).IsEmpty();
        AssertThat(hpAtStateChange).IsEqual(hp - 30);
        AssertThat(ListStateIds(world.Player)).ContainsExactly(ShadowSlashStateId, StealthStateId);
        AssertThat(world.Player.SkillStates.Find(StealthStateId)!.TimeLeft).IsEqual(TimeSpan.FromSeconds(30));

        _connection.PublishStateList(StartPlayerId);

        AssertThat(ListStateIds(world.Player)).ContainsExactly(ShadowSlashStateId, StealthStateId);

        await WaitForFrames(1);

        AssertThat(ListStateIds(world.Player)).IsEmpty();
    }

    [TestCase]
    public async Task Map_entry_on_a_ship_shows_the_state_icons_of_the_ship_over_the_hotbar()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartShipId,
            shipSkillStates: new Dictionary<uint, IReadOnlyList<CharacterSkillState>>
            {
                [StartShipId] = [new CharacterSkillState(TempestBoostStateId, 1, TimeSpan.FromSeconds(30))],
                [MissingCharacterId] = [new CharacterSkillState(CrippleStateId, 1)],
            }));
        var helpful = world.Hud.HelpfulStateIcons;

        await WaitUntil(() => AreIconsShown(helpful, 1));

        AssertThat(ListIconStateIds(helpful)).ContainsExactly(TempestBoostStateId);
        AssertThat(world.Hud.HarmfulStateIcons.Icons).IsEmpty();
        AssertThat(ListStateIds(world.CharacterRegistry.Find(StartShipId)!)).ContainsExactly(TempestBoostStateId);
    }

    [TestCase]
    public async Task The_hud_row_shows_helpful_states_from_the_left_and_harmful_states_from_the_right_over_the_hotbar()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var helpful = world.Hud.HelpfulStateIcons;
        var harmful = world.Hud.HarmfulStateIcons;
        var hotbar = world.Hud.HotbarView.GetGlobalRect();

        _connection.PublishStateList(StartPlayerId,
            new CharacterSkillState(TempestBoostStateId, 1, TimeSpan.FromSeconds(30)),
            new CharacterSkillState(CrippleStateId, 2, TimeSpan.FromSeconds(8)),
            new CharacterSkillState(EnergyShieldStateId, 1));

        await WaitUntil(() => AreIconsShown(helpful, 2) && AreIconsShown(harmful, 1));
        await WaitForFrames(1);

        var tempest = helpful.Icons[0];
        var energyShield = helpful.Icons[1];
        var cripple = harmful.Icons[0];

        AssertThat(ListIconStateIds(helpful)).ContainsExactly(TempestBoostStateId, EnergyShieldStateId);
        AssertThat(ListIconStateIds(harmful)).ContainsExactly(CrippleStateId);
        AssertThat(tempest.GetGlobalRect().Position.X).IsEqual(hotbar.Position.X);
        AssertThat(cripple.GetGlobalRect().End.X).IsEqual(hotbar.End.X);
        AssertThat(tempest.GetGlobalRect().End.Y).IsEqual(hotbar.Position.Y - StateIconsOverHotbar);
        AssertThat(tempest.Size).IsEqual(new Vector2(40f, 40f));
        AssertThat(new[] { "29s", "30s" }).Contains(tempest.TimeLabel!.Text);
        AssertThat(tempest.Border.ThemeTypeVariation).IsEqual(StateIconStyle.Border);
        AssertThat(tempest.LevelPlate!.Visible).IsFalse();
        AssertThat(energyShield.TimeLabel!.Text).IsEmpty();
        AssertThat(energyShield.Fill.Visible).IsFalse();
        AssertThat(cripple.Border.ThemeTypeVariation).IsEqual(StateIconStyle.HarmfulBorder);
        AssertThat(cripple.LevelPlate!.Visible).IsTrue();
        AssertThat(cripple.LevelLabel!.Text).IsEqual("2");

        _connection.PublishStateList(StartPlayerId,
            new CharacterSkillState(EnergyShieldStateId, 1),
            new CharacterSkillState(AngelicShieldStateId, 1, TimeSpan.FromSeconds(60)),
            new CharacterSkillState(CrippleStateId, 2, TimeSpan.FromSeconds(7)),
            new CharacterSkillState(TempestBoostStateId, 3, TimeSpan.FromSeconds(29)));

        await WaitUntil(() => AreIconsShown(helpful, 3));

        AssertThat(ListIconStateIds(helpful))
            .ContainsExactly(TempestBoostStateId, EnergyShieldStateId, AngelicShieldStateId);
        AssertThat(helpful.Icons[0].LevelLabel!.Text).IsEqual("3");

        cripple.EmitSignal(Control.SignalName.MouseEntered);

        var tooltip = harmful.Tooltip!;

        AssertThat(tooltip.Visible).IsTrue();
        AssertThat(cripple.HoverBorder.Visible).IsTrue();
        AssertThat(tooltip.TitleLabel.Text).IsEqual("Cripple");
        AssertThat(tooltip.TextLabel.Text).StartsWith("LV 2 · 0:0").EndsWith(" left");

        cripple.EmitSignal(Control.SignalName.MouseExited);

        AssertThat(tooltip.Visible).IsFalse();
        AssertThat(cripple.HoverBorder.Visible).IsFalse();

        _connection.PublishStateList(StartPlayerId);
        await WaitForFrames(1);

        AssertThat(helpful.Icons).IsEmpty();
        AssertThat(harmful.Icons).IsEmpty();
    }

    [TestCase]
    public async Task A_party_frame_shows_the_states_of_a_member_in_sight_with_the_harmful_states_first()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Joined, StrangerName,
            [new PartyMemberMessage(StartPlayerId, PlayerName), new PartyMemberMessage(StrangerId, StrangerName)]));
        await WaitForFrames(1);

        var frame = world.Hud.PartyFrames.GetChildren().OfType<PartyFrame>().Single();

        AssertThat(frame.StateIcons.Icons).IsEmpty();

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world), SeeType.New, null)
        {
            SkillStates =
            [
                new CharacterSkillState(TempestBoostStateId, 1, TimeSpan.FromSeconds(30)),
                new CharacterSkillState(CrippleStateId, 2, TimeSpan.FromSeconds(8)),
            ],
        });

        await WaitUntil(() => AreIconsShown(frame.StateIcons, 2));

        AssertThat(ListIconStateIds(frame.StateIcons)).ContainsExactly(CrippleStateId, TempestBoostStateId);

        await WaitForFrames(1);

        var cripple = frame.StateIcons.Icons[0];
        var tempest = frame.StateIcons.Icons[1];

        AssertThat(cripple.Size).IsEqual(new Vector2(32f, 32f));
        AssertThat(Center(cripple).Y).IsEqual(Center(frame).Y);
        AssertThat(tempest.GetGlobalRect().Position.X - cripple.GetGlobalRect().End.X).IsEqual(4f);
        AssertThat(new[] { "7s", "8s" }).Contains(cripple.TimeLabel!.Text);
        AssertThat(cripple.TimePlate!.Visible).IsTrue();
        AssertThat(cripple.LevelPlate!.Visible).IsTrue();
        AssertThat(cripple.LevelLabel!.Text).IsEqual("2");
        AssertThat(cripple.Border.ThemeTypeVariation).IsEqual(StateIconStyle.HarmfulBorder);
        AssertThat(tempest.LevelPlate!.Visible).IsFalse();
        AssertThat(tempest.Border.ThemeTypeVariation).IsEqual(StateIconStyle.Border);

        cripple.EmitSignal(Control.SignalName.MouseEntered);

        var tooltip = frame.StateIcons.Tooltip!;

        AssertThat(tooltip.Visible).IsTrue();
        AssertThat(cripple.HoverBorder.Visible).IsTrue();
        AssertThat(tooltip.TitleLabel.Text).IsEqual("Cripple");
        AssertThat(tooltip.TextLabel.Text).StartsWith("LV 2 · 0:0").EndsWith(" left");

        _connection.Publish(new CharacterDisappearedEvent(StrangerId, SeeType.New));

        AssertThat(frame.StateIcons.Icons).IsEmpty();
    }

    [TestCase]
    public async Task The_plate_under_the_pointer_shows_the_harmful_states_first_and_keeps_its_icons_until_the_list_changes()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world), SeeType.New, null)
        {
            SkillStates =
            [
                new CharacterSkillState(TempestBoostStateId, 1, TimeSpan.FromSeconds(30)),
                new CharacterSkillState(CrippleStateId, 2, TimeSpan.FromSeconds(8)),
            ],
        });
        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(TempestBoostStateId, 1));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;
        var plate = stranger.Nameplate;

        await WaitUntil(() => stranger.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(plate.StateIconLine.Visible).IsFalse();

        await MoveMouse(world, PointAt(world, stranger));
        await WaitUntil(() => AreIconsShown(plate.StateIcons, 2));

        var first = plate.StateIcons.Icons[0];

        AssertThat(plate.StateIconLine.Visible).IsTrue();
        AssertThat(ListIconStateIds(plate.StateIcons)).ContainsExactly(CrippleStateId, TempestBoostStateId);
        AssertThat(plate.IsAncestorOf(first)).IsTrue();

        await MoveMouse(world, (PointAt(world, world.Player!) * 2f) - PointAt(world, stranger));

        AssertThat(plate.StateIconLine.Visible).IsFalse();

        await MoveMouse(world, PointAt(world, stranger));

        AssertThat(plate.StateIconLine.Visible).IsTrue();
        AssertThat(plate.StateIcons.Icons[0]).IsSame(first);

        await MoveMouse(world, PointAt(world, world.Player!));

        AssertThat(world.Player!.Nameplate.StateIconLine.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_state_list_of_a_character_empties_when_it_leaves_sight_and_at_its_death()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId,
            Position = StartPosition + new System.Numerics.Vector2(3f, 0f),
        };
        var removed = new List<int>();

        _connection.Publish(new CharacterAppearedEvent(stranger, SeeType.New, null)
        {
            SkillStates = [new CharacterSkillState(StealthStateId, 1)],
        });
        _connection.PublishStateList(MissingCharacterId, new CharacterSkillState(StealthStateId, 1));

        var strangerCharacter = world.CharacterRegistry.Find(StrangerId)!;

        await WaitForFrames(1);

        AssertThat(ListStateIds(strangerCharacter)).ContainsExactly(StealthStateId);

        strangerCharacter.SkillStates.Changed += change => removed.AddRange(change.Removed.Select(state => state.Id));
        _connection.Publish(new CharacterDisappearedEvent(StrangerId, SeeType.New));

        AssertThat(removed).ContainsExactly(StealthStateId);

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(StealthStateId, 1));
        await WaitForFrames(1);

        AssertThat(ListStateIds(world.Player)).ContainsExactly(StealthStateId);

        world.Player.Die();

        AssertThat(ListStateIds(world.Player)).IsEmpty();
    }

    [TestCase]
    public async Task A_stun_at_the_hit_stops_the_walk_where_the_character_is_and_drops_each_world_click()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(1.5f, 0f));
        var groundPoint = LandPosition + new System.Numerics.Vector2(-4f, 0f);

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ClickGround(world, LandPosition + new System.Numerics.Vector2(0f, 8f));
        _connection.Publish(new CharacterCastEvent(BanditId, FightId, BareHandSkillId, AttackTime, StartPlayerId,
            LandPosition, FightStates.None, new ChangedAttributes(), []));
        _connection.PublishHitWithStates(StartPlayerId, BanditId, BareHandSkillId, FightId,
            [new CharacterSkillState(ShadowSlashStateId, 1)]);

        var sentCount = _connection.Sent.Count;

        await WaitForFrames(1);

        AssertThat(world.Player!.Motion.IsMoving).IsTrue();

        await WaitUntil(() => ListStateIds(world.Player).Length > 0);

        AssertThat(world.Player.Motion.IsMoving).IsFalse();
        AssertThat(_connection.Sent.Count).IsEqual(sentCount);

        var systemMessageCount = SystemMessageTexts(world).Count;
        ClickGround(world, groundPoint);
        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);
        _connection.Publish(new ActionFailedEvent(StartPlayerId, 1, ActionFailureReason.Forbidden));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.Count).IsEqual(sentCount);
        AssertThat(world.Player.Motion.IsMoving).IsFalse();
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(SystemMessageTexts(world)).HasSize(systemMessageCount);

        await MoveMouse(world, PointAtGround(world, groundPoint));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Forbid);

        await MoveMouse(world, PointAt(world, bandit));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Forbid);

        ClickMouse(world, PointAt(world, bandit), isPressed: true, isAltPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false, isAltPressed: true);

        AssertThat(world.Hud.IsMonsterInfoOpen).IsTrue();
    }

    [TestCase]
    public async Task A_stun_from_a_state_sync_ends_the_attack_on_the_next_frame_and_nothing_starts_when_it_goes()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(world.PlayerAttack.Target).IsSame(bandit);

        var sentCount = _connection.Sent.Count;

        _connection.PublishStateList(StartPlayerId,
            new CharacterSkillState(ShadowSlashStateId, 1, TimeSpan.FromSeconds(5)));

        AssertThat(world.PlayerAttack.Target).IsSame(bandit);

        await WaitForFrames(1);

        AssertThat(world.PlayerAttack.Target).IsNull();

        _connection.PublishStateList(StartPlayerId);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(_connection.Sent.Count).IsEqual(sentCount);
    }

    [TestCase]
    public async Task A_click_on_the_ground_that_closes_the_trade_box_does_not_walk()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var point = PointAtGround(world, LandPosition + new System.Numerics.Vector2(0f, 8f));
        var apple = new ItemEntry { Id = 3_000, Name = "Apple", MaxStackSize = 99, Price = 10 };

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.Hud.NpcShopTradeBox.OpenBuy(new PreparedBuy(apple, 0, 0, apple.Price, 99), null, 1_000,
            new Rect2(8, 8, 44, 44));
        await MoveMouse(world, point);

        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: false), true);

        AssertThat(world.Hud.IsNpcShopTradeBoxOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();

        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: false), true);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task Enter_confirms_the_trade_box_of_an_item_that_does_not_stack_and_gives_no_focus_to_the_chat_input()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var cutlass = new ItemEntry { Id = 289, Name = "Sturdy Cutlass", MaxStackSize = 1, Price = 2_480 };
        var box = world.Hud.NpcShopTradeBox;
        var buyCount = 0;

        await WaitForFrames(SceneChangeFrames);

        box.BuyConfirmed += (_, _, _) => buyCount++;
        box.OpenBuy(new PreparedBuy(cutlass, 0, 0, cutlass.Price, 1), null, 12_345, new Rect2(8, 8, 44, 44));
        PressKey(world, Key.Enter);

        AssertThat(buyCount).IsEqual(1);
        AssertThat(box.IsOpen).IsFalse();
        AssertThat(world.Hud.ChatPanel.InputEdit.HasFocus()).IsFalse();

        PressKey(world, Key.Enter);

        AssertThat(buyCount).IsEqual(1);
        AssertThat(world.Hud.ChatPanel.InputEdit.HasFocus()).IsTrue();
    }

    [TestCase]
    public async Task Enter_on_a_trade_box_with_too_little_gold_keeps_it_open_and_gives_no_focus_to_the_chat_input()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var cutlass = new ItemEntry { Id = 289, Name = "Sturdy Cutlass", MaxStackSize = 1, Price = 2_480 };
        var box = world.Hud.NpcShopTradeBox;

        await WaitForFrames(SceneChangeFrames);

        box.OpenBuy(new PreparedBuy(cutlass, 0, 0, cutlass.Price, 1), null, 100, new Rect2(8, 8, 44, 44));
        PressKey(world, Key.Enter);

        AssertThat(box.IsOpen).IsTrue();
        AssertThat(world.Hud.ChatPanel.InputEdit.HasFocus()).IsFalse();
    }

    [TestCase]
    public async Task A_click_on_the_trade_box_over_the_ground_does_not_walk()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var ground = PointAtGround(world, LandPosition + new System.Numerics.Vector2(0f, 8f));
        var apple = new ItemEntry { Id = 3_000, Name = "Apple", MaxStackSize = 99, Price = 10 };

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.Hud.NpcShopTradeBox.OpenBuy(new PreparedBuy(apple, 0, 0, apple.Price, 99), null, 1_000,
            new Rect2(ground - new Vector2(52, 0), new Vector2(44, 44)));
        await WaitForFrames(1);

        var point = world.Hud.NpcShopTradeBox.GetGlobalRect().Position + new Vector2(8, 40);

        await MoveMouse(world, point);

        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: false), true);

        AssertThat(world.Hud.IsNpcShopTradeBoxOpen).IsTrue();
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_click_on_the_player_menu_and_the_click_on_the_ground_that_closes_it_do_not_walk()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));
        var ground = PointAtGround(world, LandPosition + new System.Numerics.Vector2(0f, 8f));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);
        await ClickControl(world, world.Hud.PlayerMenu.TargetNameLabel);

        AssertThat(world.Hud.PlayerMenu.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();

        await MoveMouse(world, ground);
        world.GetViewport().PushInput(MouseButtonAt(ground, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(ground, isPressed: false), true);

        AssertThat(world.Hud.PlayerMenu.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_click_on_an_invite_card_does_not_walk()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        _connection.Publish(new PartyInvitedEvent(StrangerId, StrangerName));
        await WaitForFrames(2);

        var card = world.Hud.InviteCards.GetChildren().OfType<InviteCard>().Single();

        await ClickControl(world, card.NameLabel);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_click_on_the_item_menu_over_the_ground_does_not_walk()
    {
        var entered = EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition);
        var world = await EnterWorld(new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character,
            new BagSync(24, [new BagSlot(0, BuildItem(ShortSwordItemId))]), entered.IsBagLocked, entered.Equipment,
            entered.Ships, entered.MainCharacterId) { SkillBag = entered.SkillBag });
        var ground = PointAtGround(world, LandPosition + new System.Numerics.Vector2(0f, 8f));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        ToggleInventory(world);
        await WaitForFrames(1);
        await ClickControl(world, world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(0), MouseButton.Right);

        var menu = world.Hud.InventoryWindow.ItemMenu;

        AssertThat(menu.Visible).IsTrue();

        menu.GlobalPosition = ground;
        await WaitForFrames(1);

        var point = menu.GlobalPosition + new Vector2(2, 2);

        await MoveMouse(world, point);
        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(point, isPressed: false), true);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_click_on_a_throw_popup_does_not_walk_and_a_click_on_the_ground_next_to_it_walks()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var nextToPopup = PointAtGround(world, LandPosition + new System.Numerics.Vector2(0f, 8f));
        var underPopup = nextToPopup - new Vector2(300, 0);

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        ToggleInventory(world);

        var popup = world.Hud.InventoryWindow.QuantityPopup;

        popup.Open("Throw item", "Throw how many Apple? 1 to 4.", "Throw", 4, 4, true);
        await WaitForFrames(1);
        popup.Position = (Vector2I)(underPopup - popup.Size / 2);
        await WaitForFrames(1);

        AssertThat(new Rect2(popup.Position, popup.Size).HasPoint(nextToPopup)).IsFalse();

        await MoveMouse(world, underPopup);
        world.GetViewport().PushInput(MouseButtonAt(underPopup, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(underPopup, isPressed: false), true);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();

        await MoveMouse(world, nextToPopup);
        world.GetViewport().PushInput(MouseButtonAt(nextToPopup, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(nextToPopup, isPressed: false), true);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(1);
        AssertThat(popup.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_held_button_walk_stops_at_a_stun_and_goes_on_toward_the_pointer_when_the_stun_goes()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var heldPoint = PointAtGround(world, LandPosition + new System.Numerics.Vector2(0f, 8f));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        await MoveMouse(world, heldPoint);

        ClickMouse(world, heldPoint, isPressed: true);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(1);

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(ShadowSlashStateId, 1));
        await WaitForFrames(1);

        AssertThat(world.Player!.Motion.IsMoving).IsFalse();

        var stopPosition = new System.Numerics.Vector2(world.Player.Motion.MapPosition.X,
            world.Player.Motion.MapPosition.Y);

        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [LandPosition, stopPosition], MoveStates.Cancel,
            null));
        await WaitForSeconds(world.PlayerController.HoldDuration + world.PlayerController.FollowInterval);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(1);
        AssertThat(world.Player.Motion.IsMoving).IsFalse();

        _connection.PublishStateList(StartPlayerId);
        await WaitForFrames(1);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(2);
        AssertThat(_connection.Sent.OfType<MoveCommand>().Last().Path[^1].Y).IsGreater(stopPosition.Y);
        AssertThat(world.Player.Motion.IsMoving).IsTrue();

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(ShadowSlashStateId, 1));
        await WaitForFrames(1);
        ClickMouse(world, heldPoint, isPressed: false);
        _connection.PublishStateList(StartPlayerId);
        await WaitForSeconds(world.PlayerController.FollowInterval);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(2);
        AssertThat(_connection.Sent.OfType<StopMoveCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_seated_character_stays_seated_when_a_stun_comes()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await WaitUntil(() => world.Player!.IsBodyShown);

        PressRestKey(world);
        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(ShadowSlashStateId, 1));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(ListStateIds(world.Player!)).ContainsExactly(ShadowSlashStateId);
        AssertThat(world.Player!.State.IsResting).IsTrue();
        AssertThat(_connection.Sent.OfType<RestCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task An_attack_stop_or_a_skill_stop_refuses_the_click_with_its_message_and_keeps_the_armed_skill()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1)]));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(AttackForbiddenStateId, 1));
        await WaitForFrames(1);
        await MoveMouse(world, PointAt(world, bandit));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Forbid);

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(LastSystemMessageText(world)).IsEqual(AttackStoppedText);
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(SkillForbiddenStateId, 1));
        await WaitForFrames(1);
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Forbid);

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(LastSystemMessageText(world)).IsEqual(SkillStoppedText);
        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);

        AssertThat(LastSystemMessageText(world)).IsEqual(SkillUnusableText);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();

        _connection.PublishStateList(StartPlayerId);
        await WaitForFrames(1);
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Skill);

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>().Single().SkillId).IsEqual(BreakArmorSkillId);
    }

    [TestCase]
    public async Task A_walk_stop_with_an_armed_skill_shows_forbid_on_the_world_and_the_skill_pointer_on_the_hud()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1)]));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(WaterMineStateId, 1));
        await WaitForFrames(1);
        await MoveMouse(world, PointAtGround(world, LandPosition + new System.Numerics.Vector2(-4f, 0f)));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Forbid);

        await MoveMouse(world, Center(world.Hud.HotbarView.MainSlots[0]));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(Input.CursorShape.Arrow, false)).IsEqual(CursorKey.Skill);
    }

    [TestCase]
    public async Task A_stun_refuses_an_item_use_and_a_route_walk_and_a_skill_stop_refuses_an_item_with_a_skill()
    {
        var entered = Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId);
        var world = await EnterWorld(new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character,
            new BagSync(24, [new BagSlot(0, BuildItem(AppleItemId)), new BagSlot(1, BuildItem(GrenadeItemId))]),
            entered.IsBagLocked, entered.Equipment, entered.Ships, entered.MainCharacterId)
        {
            SkillBag = entered.SkillBag,
        });

        await WaitUntil(() => world.Player!.IsBodyShown);

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(ShadowSlashStateId, 1));
        await WaitForFrames(1);
        ToggleInventory(world);
        DoubleClickBagCell(world, 0);

        AssertThat(LastSystemMessageText(world)).IsEqual(ItemUseStoppedText);

        var systemMessageCount = SystemMessageTexts(world).Count;
        DoubleClickBagCell(world, 1);

        AssertThat(SystemMessageTexts(world)).HasSize(systemMessageCount + 1);
        AssertThat(LastSystemMessageText(world)).IsEqual(ItemUseStoppedText);
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();

        world.Hud.EmitSignal(HudScreen.SignalName.MapClicked, new Vector2(LandPosition.X - 20f, LandPosition.Y));

        AssertThat(SystemMessageTexts(world)).HasSize(systemMessageCount + 2);
        AssertThat(LastSystemMessageText(world)).IsEqual(WalkStoppedText);
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(SkillForbiddenStateId, 1));
        await WaitForFrames(1);
        DoubleClickBagCell(world, 1);

        AssertThat(SystemMessageTexts(world)).HasSize(systemMessageCount + 3);
        AssertThat(LastSystemMessageText(world)).IsEqual(SkillUnusableText);
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();

        DoubleClickBagCell(world, 0);

        AssertThat(_connection.Sent.OfType<UseBagItemCommand>().Single().BagSlot).IsEqual(0);
    }

    [TestCase]
    public async Task A_toggle_skill_shows_the_frame_while_on_and_a_use_while_on_sends_only_the_state_removal()
    {
        var world = await EnterWorld(EnterWithHotbarSlots(
            [BagSkillAt(StealthSkillId, 1) with { SpCost = AbovePlayerSp, Cooldown = WillOfSteelCooldown },
                BagSkillAt(ReplicateSkillId, 1)],
            new Dictionary<int, HotbarSlot>
            {
                [0] = new HotbarSlot(HotbarSlotType.FightSkill, StealthSkillId),
                [1] = new HotbarSlot(HotbarSlotType.FightSkill, ReplicateSkillId),
            }));
        var slots = world.Hud.HotbarView.MainSlots;

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(slots[0].ToggleFrame.Visible).IsFalse();

        _connection.PublishHitWithStates(StartPlayerId, StartPlayerId, StealthSkillId, CastFightId,
            [new CharacterSkillState(StealthStateId, 1)]);
        await WaitForFrames(1);

        AssertThat(slots[0].ToggleFrame.Visible).IsTrue();
        AssertThat(slots[1].ToggleFrame.Visible).IsTrue();

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(StealthStateId, 1),
            new CharacterSkillState(ShadowSlashStateId, 1));
        await WaitForFrames(1);
        PressKey(world, Key.F1);
        PressKey(world, Key.F2);
        await WaitForFrames(1);
        ToggleSkillWindow(world);
        await WaitForFrames(1);

        AssertThat(RowOf(world, StealthSkillId).IconCell.ToggleFrame.Visible).IsTrue();

        DoubleClickRow(world, StealthSkillId);
        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.OfType<RemoveSkillStateCommand>()
            .Select(command => (command.WorldId, command.StateId)).ToArray())
            .IsEqual(new[] { (StartPlayerId, StealthStateId), (StartPlayerId, StealthStateId),
                (StartPlayerId, StealthStateId) });
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(SystemMessageTexts(world)).IsEmpty();
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(slots[0].CooldownFill.Visible).IsFalse();
        AssertThat(slots[0].ToggleFrame.Visible).IsTrue();

        slots[0].EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(world.Hud.HotbarView.Tooltip.Lines.GetChildren().OfType<Label>().Last().Text)
            .IsEqual(ToggledOnText);

        _connection.PublishStateList(StartPlayerId);
        await WaitForFrames(1);

        AssertThat(slots[0].ToggleFrame.Visible).IsFalse();
        AssertThat(slots[1].ToggleFrame.Visible).IsFalse();
        AssertThat(world.Hud.HotbarView.Tooltip.Lines.GetChildren().OfType<Label>().Select(label => label.Text))
            .NotContains(ToggledOnText);
    }

    [TestCase]
    public async Task A_charge_state_frames_the_coral_in_its_equipment_cell_and_the_hotbar_slots_of_that_coral()
    {
        var equipment = new BagItem?[CharacterInventory.EquipmentSlotCount];
        equipment[(int)EquipmentSlot.Ring1] = BuildItem(ThunderCoralItemId);
        var entered = EnterWithHotbarSlots([], new Dictionary<int, HotbarSlot>
            {
                [0] = new HotbarSlot(HotbarSlotType.Item, 2),
                [1] = new HotbarSlot(HotbarSlotType.Item, 3),
            },
            new BagSync(24, [new BagSlot(2, BuildItem(ThunderCoralItemId)), new BagSlot(3, BuildItem(AppleItemId))]));
        var world = await EnterWorld(new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character,
            entered.Bag, entered.IsBagLocked, equipment, entered.Ships, entered.MainCharacterId)
        {
            SkillBag = entered.SkillBag,
            HotbarSlots = entered.HotbarSlots,
        });
        var slots = world.Hud.HotbarView.MainSlots;

        await WaitUntil(() => world.Player!.IsBodyShown);
        ToggleInventory(world);
        await WaitForFrames(SceneChangeFrames);

        var ring = world.Hud.InventoryWindow.RightColumn.GetChild<ItemCell>(Ring1Cell);

        AssertThat(ring.ToggleFrame.Visible).IsFalse();

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(ThunderstormStateId, 1));
        await WaitForFrames(1);

        AssertThat(ring.ToggleFrame.Visible).IsTrue();
        AssertThat(slots[0].ToggleFrame.Visible).IsTrue();
        AssertThat(slots[1].ToggleFrame.Visible).IsFalse();

        _connection.PublishStateList(StartPlayerId);
        await WaitForFrames(1);

        AssertThat(ring.ToggleFrame.Visible).IsFalse();
        AssertThat(slots[0].ToggleFrame.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_skill_stop_ends_the_skill_repeat_for_good_with_one_message()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1) with { Cooldown = RepeatCooldown }]));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(3f, 0f));

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        ClickMouse(world, PointAt(world, bandit), isPressed: true, isShiftPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false, isShiftPressed: true);
        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(SkillForbiddenStateId, 1));
        await WaitForFrames(1);
        EndCast(BreakArmorSkillId, LandPosition);

        await WaitUntil(() => LastSystemMessageText(world) == SkillStoppedText);

        AssertThat(LastSystemMessageText(world)).IsEqual(SkillStoppedText);

        var systemMessageCount = SystemMessageTexts(world).Count;
        _connection.PublishStateList(StartPlayerId);
        await WaitForSeconds(RepeatCooldown * 3);

        AssertThat(SystemMessageTexts(world)).HasSize(systemMessageCount);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task A_kill_by_another_player_after_its_walk_into_range_shows_at_the_hit_event_of_its_swing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }), null, isCritical: false,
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
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var hp = world.Player!.State.Hp;

        _connection.Publish(new CharacterHitEvent(StrangerId, StartPlayerId, BareHandSkillId,
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }),
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }), isCritical: false, isMissed: false,
            knockBackPosition: null));

        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.Player.IsDead).IsFalse();
        AssertThat(world.Player.State.Hp).IsEqual(hp);
    }

    [TestCase]
    public async Task An_npc_head_mark_shows_the_quest_mark_model_and_changes_with_the_npc_state()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with
        {
            ControlType = CharacterControlType.Npc, QuestMark = NpcQuestMark.New,
        }, SeeType.New, null));
        var npc = world.CharacterRegistry.Find(StrangerId)!;
        var mark = npc.HeadMark;

        await WaitUntil(() => mark.GetChildCount() == 1);

        AssertThat(mark.ModelPath).IsEqual("models/item/sighgreen.glb");
        AssertThat(mark.GetParent()).IsSame(npc);
        AssertThat(mark.Position.Y).IsEqualApprox(npc.Entry.Size.Height + 0.6f, 0.001f);

        _connection.Publish(new NpcQuestMarkChangedEvent(StrangerId, NpcQuestMark.Ready));
        _connection.Publish(new NpcQuestMarkChangedEvent(MissingCharacterId, NpcQuestMark.New));

        AssertThat(mark.ModelPath).IsEqual("models/item/sighyellow.glb");
        await WaitUntil(() => mark.GetChildCount() == 1 && !mark.GetChild(0).IsQueuedForDeletion());

        _connection.Publish(new NpcQuestMarkChangedEvent(StrangerId, NpcQuestMark.None));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(mark.ModelPath).IsNull();
        AssertThat(mark.GetChildCount()).IsEqual(0);
    }

    [TestCase]
    public async Task A_kill_progress_shows_the_screen_text_when_the_attack_target_dies_on_the_client()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);
        await WaitForFrames(SceneChangeFrames);
        AssertThat(world.PlayerAttack.Target).IsSame(bandit);

        _connection.Publish(new CharacterHitEvent(BanditId, StartPlayerId, BareHandSkillId,
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null));
        _connection.Publish(new CharacterCastEvent(StartPlayerId, 1, BareHandSkillId, AttackTime, null, null,
            FightStates.TargetDead, new ChangedAttributes(), []));
        _connection.Publish(new QuestProgressChangedEvent(QuestObjectiveKind.Kill, BanditTypeId, 5, 1));

        AssertThat(bandit.IsDead).IsFalse();
        AssertThat(world.Hud.ScreenText.Visible).IsFalse();

        await WaitUntil(() => bandit.IsDead);

        AssertThat(world.Hud.ScreenText.Visible).IsTrue();
        AssertThat(world.Hud.ScreenText.Text).IsEqual("killed [Bandit] 1 / 5!");
        AssertThat(LastSystemMessageText(world)).IsEqual("killed [Bandit] 1 / 5!");
    }

    [TestCase]
    public async Task An_item_progress_keeps_its_flash_when_the_quest_details_come_after_it()
    {
        const int leavesItemId = 4000;
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(ListedQuests(721));
        world.Hud.EmitSignal(HudScreen.SignalName.QuestPinToggled, 721);
        _connection.Publish(new QuestDetailsShownEvent(721, "Leaves Collection", new QuestDetails(
            [new QuestObjective(QuestObjectiveKind.Item, leavesItemId, 10, 0, string.Empty)], QuestRewardMode.All, [],
            "Bring me leaves.")));

        _connection.Publish(new QuestProgressChangedEvent(QuestObjectiveKind.Item, leavesItemId, 10, 1));
        _connection.Publish(new QuestDetailsShownEvent(721, "Leaves Collection", new QuestDetails(
            [new QuestObjective(QuestObjectiveKind.Item, leavesItemId, 10, 1, string.Empty)], QuestRewardMode.All, [],
            "Bring me leaves.")));

        var card = world.Hud.QuestCards.GetChildren().OfType<QuestCard>().Single(card => card.Visible);
        var count = card.Objectives.GetChild(0).GetChild<Label>(1);

        AssertThat(count.Text).IsEqual("1/10");
        AssertThat(count.HasThemeColorOverride("font_color")).IsTrue();
    }

    [TestCase]
    public async Task Quests_go_to_the_book_and_the_hud_shows_at_most_three_pinned_quests()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(ListedQuests(721, 726, 727, 736));

        AssertThat(PinnedCardIds(world)).IsEmpty();

        foreach (var questId in new[] { 726, 721, 736, 727 })
        {
            world.Hud.EmitSignal(HudScreen.SignalName.QuestPinToggled, questId);
        }

        AssertThat(PinnedCardIds(world)).IsEqual(new[] { 726, 721, 736 });

        world.Hud.EmitSignal(HudScreen.SignalName.QuestPinToggled, 721);

        AssertThat(PinnedCardIds(world)).IsEqual(new[] { 726, 736 });
    }

    [TestCase]
    public async Task With_auto_pin_an_accepted_quest_is_pinned_and_a_removed_one_gives_its_place_to_the_newest()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(ListedQuests(721, 726));
        world.Hud.EmitSignal(HudScreen.SignalName.QuestAutoPinToggled, true);

        foreach (var questId in new[] { 727, 736, 739, 740 })
        {
            _connection.Publish(new QuestLogAddedEvent(questId, QuestLogState.InProgress));
        }

        AssertThat(PinnedCardIds(world)).IsEqual(new[] { 727, 736, 739 });

        _connection.Publish(new QuestLogRemovedEvent(736));

        AssertThat(PinnedCardIds(world)).IsEqual(new[] { 727, 739, 740 });
        AssertThat(world.Hud.QuestWindow.AutoPinCheckBox.ButtonPressed).IsTrue();
    }

    [TestCase]
    public async Task A_click_on_the_card_of_a_complete_quest_opens_the_quest_window_on_that_quest()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(ListedQuests(721, 726));
        world.Hud.EmitSignal(HudScreen.SignalName.QuestPinToggled, 726);
        _connection.Publish(new QuestLogStateChangedEvent(726, QuestLogState.Complete));
        var card = world.Hud.QuestCards.GetChildren().OfType<QuestCard>().Single(card => card.Visible);

        card.Strip.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(world.Hud.QuestWindow.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<SyncQuestDetailsCommand>().Last().QuestId).IsEqual(726);
        AssertThat(world.Hud.QuestWindow.Groups.GetChildren().OfType<QuestRow>()
            .Where(row => !row.IsQueuedForDeletion() && row.IsFocused)
            .Select(row => row.TitleLabel.Text).ToArray()).IsEqual(new[] { "Decoction Recipe" });
    }

    [TestCase]
    public async Task A_head_mark_keeps_its_upright_turn_when_the_character_turns()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with
        {
            ControlType = CharacterControlType.Npc, QuestMark = NpcQuestMark.InProgress, Angle = 90,
        }, SeeType.New, null));
        var npc = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => npc.HeadMark.GetChildCount() == 1);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(npc.HeadMark.ModelPath).IsEqual("models/item/sighgray.glb");
        AssertThat(npc.HeadMark.GlobalBasis.IsEqualApprox(Basis.Identity)).IsTrue();
    }

    [TestCase]
    public async Task The_own_gm_character_shows_the_gm_mark_over_its_quest_mark()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            gmLevel: 99));
        var player = world.Player!;

        await WaitUntil(() => player.HeadMark.GetChildCount() == 1);

        AssertThat(player.HeadMark.ModelPath).IsEqual("models/item/gm.glb");

        player.ChangeQuestMark(NpcQuestMark.Ready);

        AssertThat(player.HeadMark.ModelPath).IsEqual("models/item/gm.glb");
    }

    [TestCase]
    public async Task The_nameplate_follows_the_pointer_out_of_a_fight_and_stays_on_the_attacked_monster_in_a_fight()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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
    public async Task A_player_is_a_pk_enemy_with_the_map_flag_and_the_attack_on_it_stops_when_it_joins_the_party()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = AddNearStranger(world);

        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));

        await WaitUntil(() => stranger.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        await MoveMouse(world, PointAt(world, stranger));

        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Attack);
        AssertThat(stranger.Nameplate.NameLabel.Visible).IsTrue();
        AssertThat(stranger.Nameplate.NameLabel.GetThemeColor(FontColorName))
            .IsEqual(TestTheme.LoadedNavy.Theme.Get(ThemeRegistry.WorldTextEnemy));

        ClickMouse(world, PointAt(world, stranger), isPressed: true);
        ClickMouse(world, PointAt(world, stranger), isPressed: false);

        var attack = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(attack.SkillId).IsEqual(BareHandSkillId);
        AssertThat(attack.TargetId).IsEqual(StrangerId);
        AssertThat(world.PlayerAttack.Target).IsSame(stranger);
        AssertThat(world.PlayerController.AttackSign.Visible).IsTrue();
        AssertThat(world.PlayerController.AttackSign.Ring.Color.IsEqualApprox(new Color("e0281e", 0.9f))).IsTrue();

        for (var fight = 1; fight <= 2; fight++)
        {
            var sends = _connection.Sent.OfType<CastSkillCommand>().Count();

            _connection.Publish(new CharacterCastEvent(StartPlayerId, fight, BareHandSkillId, AttackTime, null, null,
                FightStates.Stop, new ChangedAttributes(), []));

            await WaitUntil(() => _connection.Sent.OfType<CastSkillCommand>().Count() > sends);
        }

        var sendsBeforeParty = _connection.Sent.OfType<CastSkillCommand>().Count();

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, StartPlayerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StartPlayerId));
        _connection.Publish(new CharacterCastEvent(StartPlayerId, 3, BareHandSkillId, AttackTime, null, null,
            FightStates.Stop, new ChangedAttributes(), []));

        await WaitUntil(() => world.PlayerAttack.Target == null);

        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(sendsBeforeParty);
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task A_player_that_is_not_a_pk_enemy_shows_the_player_pointer_and_a_click_walks_under_it()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with
        {
            Position = LandPosition + new System.Numerics.Vector2(3f, 0f),
        }, SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => stranger.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        var bodyPoint = PointAt(world, stranger);

        await MoveMouse(world, bodyPoint);
        world.PlayerController._Process(0);

        AssertThat(world.PlayerController.HoveredCharacter).IsSame(stranger);
        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Player);
        AssertThat(world.PlayerController.HighlightedCharacter).IsSame(stranger);
        AssertThat(IsHighlighted(stranger)).IsTrue();
        AssertThat(stranger.Nameplate.NameLabel.HasThemeColorOverride(FontColorName)).IsFalse();
        AssertThat(new GroundPicker(world.Map.Grid, world.WorldRoot)
            .TryPick(world.Camera, bodyPoint, out var groundPoint)).IsTrue();

        ClickMouse(world, bodyPoint, isPressed: true);
        ClickMouse(world, bodyPoint, isPressed: false);

        var move = _connection.Sent.OfType<MoveCommand>().Last();

        AssertThat(move.WorldId).IsEqual(StartPlayerId);
        AssertThat(new Vector2(move.Path[^1].X, move.Path[^1].Y).DistanceTo(groundPoint))
            .IsLess(ClickGroundTolerance);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task The_pointer_on_a_player_changes_when_it_becomes_and_stops_being_a_pk_enemy()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        await MoveMouse(world, PointAt(world, stranger));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Player);

        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));
        _cursorService.EndFrame();
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Attack);
        AssertThat(world.PlayerController.HighlightedCharacter).IsSame(stranger);

        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.None));
        _cursorService.EndFrame();
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Player);
        AssertThat(world.PlayerController.HighlightedCharacter).IsSame(stranger);
    }

    [TestCase]
    public async Task A_party_guild_or_side_mate_and_a_stall_owner_show_the_player_pointer_and_the_highlight()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var seller = await AddSeller(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f), 1);

        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, StartPlayerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StartPlayerId));

        await AssertPlayerHover(world, seller);

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, 0));
        _connection.Publish(new CharacterGuildChangedEvent(StartPlayerId, 5, "Crew", "Yarr", 2));
        _connection.Publish(new CharacterGuildChangedEvent(StrangerId, 5, "Crew", "Yarr", 2));

        await AssertPlayerHover(world, seller);

        _connection.Publish(new CharacterGuildChangedEvent(StrangerId, 0, string.Empty, string.Empty, 0));
        _connection.Publish(new SideChangedEvent(StartPlayerId, 2));
        _connection.Publish(new SideChangedEvent(StrangerId, 2));

        await AssertPlayerHover(world, seller);
    }

    [TestCase]
    public async Task A_player_on_a_ship_shows_the_player_pointer_and_the_highlight()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with
        {
            TypeId = Ship01TypeId, ShipLook = new ShipLook(ShipId, BowPartId, 0),
        }, SeeType.New, null));

        var ship = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => ship.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        await AssertPlayerHover(world, ship);
    }

    [TestCase]
    public async Task The_highlight_of_a_rider_covers_its_mount_also_a_mount_that_appears_during_the_highlight()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with
        {
            Look = WearMount(CuddlyLambMountItemId),
        }, SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => stranger.IsBodyShown && MountMeshes(stranger).Any() && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        await MoveMouse(world, PointAt(world, stranger));
        world.PlayerController._Process(0);
        await WaitForFrames(1);

        AssertThat(MountMeshes(stranger).All(IsHighlighted)).IsTrue();

        _connection.Publish(new CharacterLookChangedEvent(StrangerId, WearMount(0), []));
        await WaitForFrames(1);

        AssertThat(MountMeshes(stranger)).IsEmpty();

        _connection.Publish(new CharacterLookChangedEvent(StrangerId, WearMount(CuddlyLambMountItemId), []));
        await WaitUntil(() => MountMeshes(stranger).Any());

        AssertThat(MountMeshes(stranger).All(IsHighlighted)).IsTrue();

        await MoveMouse(world, (PointAt(world, world.Player!) * 2f) - PointAt(world, stranger));
        world.PlayerController._Process(0);
        await WaitForFrames(1);

        AssertThat(IsHighlighted(stranger)).IsFalse();
        AssertThat(MountMeshes(stranger).Any(IsHighlighted)).IsFalse();
    }

    [TestCase]
    public async Task Alt_click_on_a_player_that_is_not_a_pk_enemy_follows_it_with_the_label_and_no_ground_marker()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(6f, 0f));
        var label = world.Hud.FollowLabel;

        AssertThat(label.Visible).IsFalse();

        AltClick(world, stranger);

        AssertThat(label.Text).IsEqual("Following Drifter");
        AssertThat(label.MouseFilter).IsEqual(Control.MouseFilterEnum.Ignore);
        AssertThat(world.PlayerController.MoveTargetMarker.Visible).IsFalse();

        await WaitUntil(() => world.Player!.Motion.IsMoving);
        await WaitUntil(() => !world.Player!.Motion.IsMoving);

        AssertThat(DistanceBetween(world.Player!, stranger)).IsBetween(0.5f, 2f);
        AssertThat(world.PlayerController.MoveTargetMarker.Visible).IsFalse();
        AssertThat(label.IsVisibleInTree()).IsTrue();
        AssertThat(label.GetGlobalRect().GetCenter().X)
            .IsEqualApprox(world.Hud.HotbarView.GetGlobalRect().GetCenter().X, 1f);
        AssertThat(label.HorizontalAlignment).IsEqual(HorizontalAlignment.Center);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task The_follow_label_is_above_the_state_icons()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(TempestBoostStateId, 1));
        await WaitUntil(() => AreIconsShown(world.Hud.HelpfulStateIcons, 1));
        AltClick(world, stranger);
        await WaitForFrames(LayoutFrames);

        AssertThat(world.Hud.FollowLabel.GetGlobalRect().End.Y)
            .IsLess(world.Hud.HelpfulStateIcons.Icons[0].GetGlobalRect().Position.Y);
    }

    [TestCase]
    public async Task Alt_click_on_a_pk_enemy_attacks_and_a_follow_goes_on_when_its_target_becomes_a_pk_enemy()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        AltClick(world, stranger);
        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));
        await WaitForFrames(1);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();

        AltClick(world, stranger);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(world.PlayerAttack.Target).IsSame(stranger);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>().Single().TargetId).IsEqual(StrangerId);
    }

    [TestCase]
    public async Task Ctrl_and_alt_click_on_a_followed_player_is_a_forced_attack_that_ends_the_follow()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        AltClick(world, stranger);
        ClickMouse(world, PointAt(world, stranger), isPressed: true, isAltPressed: true, isCtrlPressed: true);
        ClickMouse(world, PointAt(world, stranger), isPressed: false, isAltPressed: true, isCtrlPressed: true);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>().Single().TargetId).IsEqual(StrangerId);
        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task Alt_click_with_an_armed_skill_or_on_a_ground_item_or_a_portal_does_not_follow()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1)]));
        var position = LandPosition + new System.Numerics.Vector2(1.5f, 0f);
        var stranger = await AddStranger(world, position);

        world.PlayerAttack.UseSkill(BreakArmorSkillId);
        AltClick(world, stranger);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();

        world.PlayerAttack.ArmedSkill.Cancel();
        CancelPlayerMove(world);
        await WaitUntil(() => !world.Player!.Motion.IsMoving);
        _connection.Publish(new GroundItemAppearedEvent(GroundAppleWorldId, GroundAppleHandle, AppleItemId, position,
            0, 1, GroundItemAppearType.Natural, 0, null));
        await WaitForFrames(SceneChangeFrames);

        var applePoint = PointAtGround(world, position);

        await WaitUntil(() => world.GroundItems.Pick(PickRay.From(world.Camera, applePoint), applePoint) != null);
        ClickMouse(world, applePoint, isPressed: true, isAltPressed: true);
        ClickMouse(world, applePoint, isPressed: false, isAltPressed: true);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();

        AddPortal(position);
        await WaitForFrames(SceneChangeFrames);
        ClickMouse(world, applePoint, isPressed: true, isAltPressed: true);
        ClickMouse(world, applePoint, isPressed: false, isAltPressed: true);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<TriggerSceneEventCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task A_monster_on_a_portal_shows_the_attack_pointer_and_a_click_attacks_it()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var bandit = await AddMonsterOnPortal(world);

        AssertThat(await HoverAt(world, PointAt(world, bandit))).IsEqual(CursorKey.Attack);
        AssertThat(world.PlayerController.HoveredCharacter).IsSame(bandit);
        AssertThat(world.PlayerController.HighlightedCharacter).IsSame(bandit);

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(world.PlayerAttack.Target).IsSame(bandit);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>().Single().TargetId).IsEqual(BanditId);
        AssertThat(_connection.Sent.OfType<TriggerSceneEventCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_monster_on_a_portal_wins_over_a_ground_item_there()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var bandit = await AddMonsterOnPortal(world);
        var position = ToContractPoint(bandit.Motion.MapPosition);

        _connection.Publish(new GroundItemAppearedEvent(GroundAppleWorldId, GroundAppleHandle, AppleItemId, position,
            0, 1, GroundItemAppearType.Natural, 0, null));
        await WaitForFrames(SceneChangeFrames);

        var applePoint = PointAtGround(world, position);

        await WaitUntil(() => world.GroundItems.Pick(PickRay.From(world.Camera, applePoint), applePoint) != null);

        AssertThat(await HoverAt(world, applePoint)).IsEqual(CursorKey.Attack);
        AssertThat(world.PlayerController.HoveredGroundItem).IsNull();

        ClickMouse(world, applePoint, isPressed: true);
        ClickMouse(world, applePoint, isPressed: false);

        AssertThat(world.PlayerAttack.Target).IsSame(bandit);
    }

    [TestCase]
    public async Task A_portal_next_to_a_monster_keeps_its_pointer_and_its_click()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await AddMonsterOnPortal(world);

        var portalPoint = PointAtGround(world, LandPortalPosition - ScreenRight(world));

        AssertThat(await HoverAt(world, portalPoint)).IsEqual(CursorKey.Land);
        AssertThat(world.PlayerController.HoveredCharacter).IsNull();

        ClickMouse(world, portalPoint, isPressed: true);
        ClickMouse(world, portalPoint, isPressed: false);

        AssertThat(_connection.Sent.OfType<TriggerSceneEventCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.Target).IsNull();
    }

    [TestCase]
    public async Task A_pk_enemy_on_a_portal_is_attacked_also_with_an_npc_at_the_same_place()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var trader = AddNpc(world, LandPortalPosition);

        AddPortal(LandPortalPosition);

        var stranger = await AddStranger(world, LandPortalPosition);

        await WaitUntil(() => trader.IsBodyShown);
        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));

        AssertThat(await HoverAt(world, PointAt(world, stranger))).IsEqual(CursorKey.Attack);
        AssertThat(world.PlayerController.HoveredCharacter).IsSame(stranger);

        ClickMouse(world, PointAt(world, stranger), isPressed: true);
        ClickMouse(world, PointAt(world, stranger), isPressed: false);

        AssertThat(world.PlayerAttack.Target).IsSame(stranger);
        AssertThat(_connection.Sent.OfType<TriggerSceneEventCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_party_member_and_an_npc_on_a_portal_do_not_block_it()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var trader = AddNpc(world, LandPortalPosition);

        AddPortal(LandPortalPosition);

        var stranger = await AddStranger(world, LandPortalPosition);

        await WaitUntil(() => trader.IsBodyShown);
        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, StartPlayerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StartPlayerId));

        await AssertHoverAndClickUsePortal(world, PointAt(world, stranger));
    }

    [TestCase]
    public async Task The_main_character_on_a_portal_does_not_block_it()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        AddPortal(LandPosition);
        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));
        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        await AssertHoverAndClickUsePortal(world, PointAt(world, world.Player!));
    }

    [TestCase]
    public async Task A_scene_event_on_a_character_wins_over_a_monster()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        _connection.Publish(new CharacterAppearedEvent(world.Player!.State with
        {
            WorldId = NpcId, ControlType = CharacterControlType.NpcEvent, Name = "Survey", OwnerId = 0,
            Position = LandPortalPosition,
        }, SeeType.New, new SceneEvent(SurveySceneEventId, "Survey")));

        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit", LandPortalPosition);

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(await HoverAt(world, PointAt(world, bandit))).IsEqual(CursorKey.Search);

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(_connection.Sent.OfType<TriggerEntityEventCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.Target).IsNull();
    }

    [TestCase]
    public async Task A_monster_that_the_default_skill_cannot_attack_leaves_the_portal_and_alt_shows_its_info()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1)], defaultSkillId: WoodcuttingSkillId));
        var bandit = await AddMonsterOnPortal(world);
        var point = PointAt(world, bandit);

        AssertThat(await HoverAt(world, point)).IsEqual(CursorKey.Land);

        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Alt, Pressed = true });

        var altCursor = await HoverAt(world, point);

        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Alt, Pressed = false });
        AssertThat(altCursor).IsEqual(CursorKey.Search);

        AltClick(world, bandit);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.Hud.MonsterInfoWindow.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<TriggerSceneEventCommand>()).IsEmpty();
    }

    private async Task<Character> AddMonsterOnPortal(WorldScene world)
    {
        AddPortal(LandPortalPosition);

        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit", LandPortalPosition + ScreenRight(world));

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        return bandit;
    }

    private async Task AssertHoverAndClickUsePortal(WorldScene world, Vector2 point)
    {
        AssertThat(await HoverAt(world, point)).IsEqual(CursorKey.Land);

        ClickMouse(world, point, isPressed: true);
        ClickMouse(world, point, isPressed: false);

        AssertThat(_connection.Sent.OfType<TriggerSceneEventCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
    }

    private async Task<CursorKey?> HoverAt(WorldScene world, Vector2 point)
    {
        await MoveMouse(world, point);
        _cursorService.EndFrame();
        world.PlayerController._Process(0);

        return _cursorService.Resolve(null, false);
    }

    private static System.Numerics.Vector2 ScreenRight(WorldScene world)
    {
        return ToContractPoint(MapSpace.ToMap(world.Camera.GlobalBasis.X).Normalized());
    }

    [TestCase]
    public async Task Alt_click_on_a_stall_sign_views_the_stall_and_does_not_follow()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var seller = await AddSeller(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f), 1);
        var signPoint = StallSignPoint(seller);

        ClickMouse(world, signPoint, isPressed: true, isAltPressed: true);
        ClickMouse(world, signPoint, isPressed: false, isAltPressed: true);

        AssertThat(_connection.Sent.OfType<ViewStallCommand>()).ContainsExactly(new ViewStallCommand(StrangerId));
        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task Alt_click_while_the_player_rests_stands_up_and_follows_and_the_rest_key_ends_the_follow()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        PressRestKey(world);
        AltClick(world, stranger);

        AssertThat(world.Player!.State.IsResting).IsFalse();
        AssertThat(_connection.Sent.OfType<RestCommand>().Select(rest => rest.IsResting)).ContainsExactly(true, false);
        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        PressRestKey(world);

        AssertThat(world.Player.State.IsResting).IsTrue();
        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_player_that_is_dead_or_has_a_stall_does_not_follow_and_shows_no_message()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(SetStallStateId, 1));
        await WaitForFrames(1);
        AltClick(world, stranger);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();

        _connection.PublishStateList(StartPlayerId);
        await WaitForFrames(1);
        AltClick(world, stranger);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        await KillByUnseenAttacker(world.Player!);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();

        AltClick(world, stranger);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task Alt_click_on_a_second_player_replaces_the_follow_of_the_first_one()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        _connection.Publish(new CharacterAppearedEvent(stranger.State with
        {
            WorldId = RaiderId, Name = RaiderName, OwnerId = RaiderId, OwnerName = RaiderName, Handle = RaiderHandle,
            Position = LandPosition + new System.Numerics.Vector2(-1.5f, 0f),
        }, SeeType.New, null));

        var raider = world.CharacterRegistry.Find(RaiderId)!;

        await WaitUntil(() => raider.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        AltClick(world, stranger);
        AltClick(world, raider);

        AssertThat(world.Hud.FollowLabel.Text).IsEqual($"Following {RaiderName}");

        _connection.Publish(new CharacterDisappearedEvent(StrangerId, SeeType.New));
        await WaitForFrames(1);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task A_follow_on_a_ship_ends_the_walk_6_m_from_the_target_and_names_the_player_on_it()
    {
        var world = await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(world.CharacterRegistry.Find(StartShipId)!.State with
        {
            WorldId = RaiderId, Name = RaiderName, OwnerId = StrangerId, OwnerName = RaiderCaptainName,
            Handle = RaiderHandle, Position = StartPosition - new System.Numerics.Vector2(12f, 0f),
        }, SeeType.New, null));

        var ship = world.CharacterRegistry.Find(StartShipId)!;
        var raider = world.CharacterRegistry.Find(RaiderId)!;

        await WaitUntil(() => ship.IsBodyShown && raider.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        AltClick(world, raider);

        AssertThat(world.Hud.FollowLabel.Text).IsEqual($"Following {RaiderCaptainName}");
        AssertThat(world.FollowRing.Visible).IsTrue();
        AssertThat(world.FollowRing.GetAabb().Size.X).IsEqualApprox(world.FollowRing.ShipDiameter, 0.01f);

        await WaitUntil(() => ship.Motion.IsMoving);
        await WaitUntil(() => !ship.Motion.IsMoving);

        AssertThat(DistanceBetween(ship, raider)).IsBetween(5.5f, 7f);
    }

    [TestCase]
    public async Task The_follow_ring_is_under_the_followed_player_while_it_is_in_view_until_the_follow_ends()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var strangerPosition = LandPosition + new System.Numerics.Vector2(1.5f, 0f);
        var stranger = await AddStranger(world, strangerPosition);
        var state = stranger.State;
        var ring = world.FollowRing;

        AssertThat(ring.Visible).IsFalse();

        AltClick(world, stranger);

        AssertThat(ring.Visible).IsTrue();
        AssertThat(MapSpace.ToMap(ring.GetAabb().GetCenter()).DistanceTo(stranger.Motion.MapPosition)).IsLess(0.01f);
        AssertThat(ring.GetAabb().Size.X).IsEqualApprox(ring.WalkDiameter, 0.01f);
        AssertThat(ring.Color.IsEqualApprox(new Color("32bd3f", 0.9f))).IsTrue();

        _connection.Publish(new CharacterMovedEvent(StrangerId,
            [strangerPosition, strangerPosition + new System.Numerics.Vector2(3f, 0f)], MoveStates.Arrive, null));
        await WaitUntil(() => stranger.Motion.IsMoving);
        await WaitUntil(() => !stranger.Motion.IsMoving);
        await WaitForFrames(1);

        AssertThat(MapSpace.ToMap(ring.GetAabb().GetCenter()).DistanceTo(stranger.Motion.MapPosition)).IsLess(0.01f);

        _connection.Publish(new CharacterDisappearedEvent(StrangerId, SeeType.New));
        await WaitForFrames(1);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(ring.Visible).IsFalse();

        _connection.Publish(new CharacterAppearedEvent(state, SeeType.New, null));
        await WaitForFrames(1);

        AssertThat(ring.Visible).IsTrue();

        ClickGround(world, LandPosition + new System.Numerics.Vector2(-2f, -2f));

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(ring.Visible).IsFalse();
    }

    [TestCase]
    public async Task While_the_target_walks_the_follow_walks_past_its_last_known_point()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var strangerPosition = LandPosition + new System.Numerics.Vector2(1.5f, 0f);
        var lastKnownPoint = strangerPosition + new System.Numerics.Vector2(4f, 0f);
        var stranger = await AddStranger(world, strangerPosition);

        AltClick(world, stranger);
        _connection.Publish(new CharacterMovedEvent(StrangerId, [strangerPosition, lastKnownPoint], MoveStates.None,
            null));
        await WaitUntil(() => _connection.Sent.OfType<MoveCommand>().Any());

        AssertThat(_connection.Sent.OfType<MoveCommand>().Single().Path[^1].X)
            .IsBetween(lastKnownPoint.X + 4f, lastKnownPoint.X + 5.5f);
    }

    [TestCase]
    public async Task A_state_that_stops_the_walk_pauses_the_follow_with_no_move_and_no_message()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(8f, 0f));

        AltClick(world, stranger);
        await WaitUntil(() => _connection.Sent.OfType<MoveCommand>().Any());
        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(WaterMineStateId, 1));
        await WaitUntil(() => !world.Player!.Motion.IsMoving);

        var moveCount = _connection.Sent.OfType<MoveCommand>().Count();

        CancelPlayerMove(world);
        await WaitForSeconds(1);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(moveCount);
        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(SystemMessageTexts(world)).IsEmpty();

        _connection.PublishStateList(StartPlayerId);
        await WaitUntil(() => _connection.Sent.OfType<MoveCommand>().Count() > moveCount);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(moveCount + 1);
    }

    [TestCase]
    public async Task A_held_click_on_the_world_during_a_walk_stop_ends_the_follow_and_does_nothing_else()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await StopFollowWalk(world);

        var groundPoint = PointAtGround(world, LandPosition + new System.Numerics.Vector2(-4f, 0f));
        var sentCount = _connection.Sent.Count;

        ClickMouse(world, groundPoint, isPressed: true);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(world.PlayerController.MoveTargetMarker.Visible).IsFalse();

        await WaitForSeconds(world.PlayerController.HoldDuration);
        _connection.PublishStateList(StartPlayerId);
        await WaitForSeconds(1);

        AssertThat(_connection.Sent.Count).IsEqual(sentCount);
        AssertThat(world.Player!.Motion.IsMoving).IsFalse();
        AssertThat(SystemMessageTexts(world)).IsEmpty();

        ClickMouse(world, groundPoint, isPressed: false);
    }

    [TestCase]
    public async Task Alt_click_on_a_player_and_a_right_click_during_a_walk_stop_keep_the_follow()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await StopFollowWalk(world);
        var sentCount = _connection.Sent.Count;

        AltClick(world, stranger);
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(world.Hud.PlayerMenu.Visible).IsTrue();
        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(_connection.Sent.Count).IsEqual(sentCount);

        _connection.PublishStateList(StartPlayerId);
        await WaitUntil(() => _connection.Sent.Count > sentCount);

        AssertThat(_connection.Sent.Last()).IsInstanceOf<MoveCommand>();
    }

    [TestCase]
    public async Task An_alt_click_with_an_armed_skill_during_a_walk_stop_ends_the_follow_and_keeps_the_skill_armed()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1)]));
        var stranger = await StopFollowWalk(world);

        world.PlayerAttack.UseSkill(BreakArmorSkillId);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        var sentCount = _connection.Sent.Count;

        AltClick(world, stranger);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(_connection.Sent.Count).IsEqual(sentCount);
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task An_alt_click_on_a_stall_sign_during_a_walk_stop_ends_the_follow_and_views_no_stall()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var seller = await AddSeller(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f), 1);
        var signPoint = StallSignPoint(seller);

        AltClick(world, seller);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(WaterMineStateId, 1));
        await WaitForFrames(1);
        ClickMouse(world, signPoint, isPressed: true, isAltPressed: true);
        ClickMouse(world, signPoint, isPressed: false, isAltPressed: true);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<ViewStallCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_map_click_during_a_walk_stop_shows_its_message_and_ends_the_follow()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await StopFollowWalk(world);

        var sentCount = _connection.Sent.Count;

        world.Hud.EmitSignal(HudScreen.SignalName.MapClicked, new Vector2(LandPosition.X - 4f, LandPosition.Y));

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(SystemMessageTexts(world)).ContainsExactly(WalkStoppedText);

        _connection.PublishStateList(StartPlayerId);
        await WaitForSeconds(1);

        AssertThat(_connection.Sent.Count).IsEqual(sentCount);
    }

    [TestCase]
    public async Task The_rest_key_during_a_follow_walk_ends_the_follow_and_stops_the_walk_and_the_next_press_sits()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(8f, 0f));

        AltClick(world, stranger);
        await WaitUntil(() => _connection.Sent.OfType<MoveCommand>().Any());
        PressRestKey(world);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<StopMoveCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<RestCommand>()).IsEmpty();

        CancelPlayerMove(world);
        await WaitForSeconds(1);

        AssertThat(world.Player!.Motion.IsMoving).IsFalse();
        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(1);

        PressRestKey(world);

        AssertThat(world.Player.State.IsResting).IsTrue();
    }

    [TestCase]
    public async Task The_rest_key_during_a_walk_stop_ends_the_follow_and_sits()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await StopFollowWalk(world);
        PressRestKey(world);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(world.Player!.State.IsResting).IsTrue();
    }

    [TestCase]
    public async Task The_rest_key_during_a_skill_on_the_player_ends_the_follow_and_the_skill_goes_on()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(WillOfSteelSkillId, 1)]));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        AltClick(world, stranger);
        world.PlayerAttack.UseSkill(WillOfSteelSkillId);
        PressRestKey(world);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(world.PlayerAttack.Target).IsSame(world.Player);
        AssertThat(_connection.Sent.OfType<StopMoveCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<RestCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task The_rest_key_during_a_walk_with_no_follow_sends_nothing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        ClickGround(world, LandPosition + new System.Numerics.Vector2(0f, 8f));

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(1);

        var sentCount = _connection.Sent.Count;

        PressRestKey(world);

        AssertThat(_connection.Sent.Count).IsEqual(sentCount);
        AssertThat(world.Player!.Motion.IsMoving).IsTrue();
    }

    [TestCase]
    public async Task The_rest_key_on_a_ship_keeps_the_follow()
    {
        var world = await EnterWorld(EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ship = await AddPlayerShip(world, StartPosition + new System.Numerics.Vector2(12f, 0f), StrangerId,
            StrangerName);

        AltClick(world, ship);
        PressRestKey(world);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<StopMoveCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<RestCommand>()).IsEmpty();
    }

    private async Task<Character> StopFollowWalk(WorldScene world)
    {
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(8f, 0f));

        AltClick(world, stranger);
        await WaitUntil(() => _connection.Sent.OfType<MoveCommand>().Any());
        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(WaterMineStateId, 1));
        await WaitUntil(() => !world.Player!.Motion.IsMoving);
        CancelPlayerMove(world);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        return stranger;
    }

    private void CancelPlayerMove(WorldScene world)
    {
        var position = ToContractPoint(world.Player!.Motion.MapPosition);

        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [position, position], MoveStates.Cancel, null));
    }

    [TestCase]
    public async Task Each_action_that_starts_a_different_walk_ends_the_follow()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var seller = await AddSeller(world, LandPosition + new System.Numerics.Vector2(3f, 0f), 1);
        var itemPosition = LandPosition + new System.Numerics.Vector2(-3f, 0f);

        AddNpc(world, LandPosition + new System.Numerics.Vector2(0f, 4f));
        AddPortal(LandPosition + new System.Numerics.Vector2(0f, -4f));
        _connection.Publish(new GroundItemAppearedEvent(GroundAppleWorldId, GroundAppleHandle, AppleItemId,
            itemPosition, 0, 1, GroundItemAppearType.Natural, 0, null));
        SetPlayerLevel(TradeLevel);

        var actions = new Dictionary<string, Action>
        {
            ["ground click"] = () => ClickGround(world, LandPosition + new System.Numerics.Vector2(-2f, -2f)),
            ["ground item"] = () => world.PlayerController.EmitSignal(PlayerController.SignalName.GroundItemClicked,
                GroundAppleWorldId),
            ["NPC"] = () => world.PlayerController.EmitSignal(PlayerController.SignalName.NpcClicked, NpcId),
            ["scene event"] = () => world.PlayerController.EmitSignal(PlayerController.SignalName.SceneEventClicked,
                PortalWorldId),
            ["map navigation"] = () => world.Hud.EmitSignal(HudScreen.SignalName.MapClicked,
                new Vector2(LandPosition.X - 4f, LandPosition.Y)),
            ["trade"] = () => world.Hud.EmitSignal(HudScreen.SignalName.TradeRequested, StrangerId),
            ["stall view"] = () => world.Hud.EmitSignal(HudScreen.SignalName.StallViewRequested, StrangerId),
        };

        foreach (var (name, startWalk) in actions)
        {
            AltClick(world, seller);

            AssertThat(world.Hud.FollowLabel.Visible).OverrideFailureMessage($"no follow before the {name}").IsTrue();

            startWalk();

            AssertThat(world.Hud.FollowLabel.Visible).OverrideFailureMessage($"the {name} keeps the follow").IsFalse();
        }
    }

    [TestCase]
    public async Task An_attack_and_an_aimed_skill_end_the_follow()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1)]));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(-1.5f, 0f));

        await WaitUntil(() => bandit.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        AltClick(world, stranger);
        world.PlayerAttack.UseSkill(BreakArmorSkillId);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>().Last().SkillId).IsEqual(BreakArmorSkillId);
        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();

        await WaitForSeconds(world.PlayerController.RepeatWindow);
        AltClick(world, stranger);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(world.PlayerAttack.Target).IsNull();

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(world.PlayerAttack.Target).IsSame(bandit);
        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_stall_setup_ends_the_follow()
    {
        var world = await EnterWorld(EnterWithStallSkill(1));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        AltClick(world, stranger);
        world.PlayerAttack.UseSkill(SetStallSkillId);

        AssertThat(world.Hud.StallSetupWindow.Visible).IsTrue();
        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_trade_that_a_different_player_asked_for_ends_the_follow_when_it_opens()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        AltClick(world, stranger);
        _connection.Publish(new TradeStartedEvent(TradeKind.Character, StrangerId, StartPlayerId));

        AssertThat(world.Hud.TradeWindow.Visible).IsTrue();
        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_death_of_the_target_ends_the_follow_with_no_message()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        AltClick(world, stranger);
        await KillByUnseenAttacker(stranger);
        await WaitForFrames(1);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task A_change_of_the_main_character_and_a_map_change_end_the_follow()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        AltClick(world, stranger);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        await Board(world);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();

        AltClick(world, stranger);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        await SwitchMap(world, EnterOnFoot(OtherMapName, OtherMapPlayerId, OtherMapShipId, OtherMapPosition));

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_skill_on_the_player_an_item_use_a_window_and_the_player_menu_do_not_end_the_follow()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(WillOfSteelSkillId, 1)]));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        AltClick(world, stranger);
        ToggleInventory(world);
        world.Hud.EmitSignal(HudScreen.SignalName.BagItemUseRequested, 0);
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(world.Hud.PlayerMenu.Visible).IsTrue();
        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        world.PlayerAttack.UseSkill(WillOfSteelSkillId);
        _connection.Publish(new CharacterMovedEvent(StrangerId,
            [LandPosition + new System.Numerics.Vector2(1.5f, 0f), LandPosition + new System.Numerics.Vector2(6f, 0f)],
            MoveStates.Arrive, null));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.PlayerAttack.Target).IsSame(world.Player);
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();

        EndCast(WillOfSteelSkillId, LandPosition);
        await WaitUntil(() => _connection.Sent.OfType<MoveCommand>().Any());

        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsNotEmpty();
        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
    }

    [TestCase]
    public async Task The_sit_skill_during_a_follow_walk_ends_the_follow_and_is_cast()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(SitSkillId, 1)]));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(8f, 0f));

        AltClick(world, stranger);
        await WaitUntil(() => world.Player!.Motion.IsMoving);
        world.PlayerAttack.UseSkill(SitSkillId);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(SystemMessageTexts(world)).IsEmpty();

        CancelPlayerMove(world);
        await WaitUntil(() => _connection.Sent.OfType<CastSkillCommand>().Any());

        AssertThat(_connection.Sent.OfType<CastSkillCommand>().Single().SkillId).IsEqual(SitSkillId);
    }

    [TestCase]
    public async Task A_target_that_leaves_view_gives_a_walk_to_its_last_position_and_the_lost_message_after_the_wait()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var strangerPosition = LandPosition + new System.Numerics.Vector2(8f, 0f);
        var stranger = await AddStranger(world, strangerPosition);

        AltClick(world, stranger);
        await WaitUntil(() => _connection.Sent.OfType<MoveCommand>().Any());
        _connection.Publish(new CharacterDisappearedEvent(StrangerId, SeeType.New));
        await WaitUntil(() => _connection.Sent.OfType<StopMoveCommand>().Any());
        CancelPlayerMove(world);

        AssertThat(_connection.Sent.OfType<MoveCommand>().Last().Path[^1].X)
            .IsEqualApprox(strangerPosition.X, 0.5f);

        await WaitUntil(() => !world.Player!.Motion.IsMoving);
        await WaitForSeconds(4);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(SystemMessageTexts(world)).IsEmpty();

        await WaitUntil(() => !world.Hud.FollowLabel.Visible);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(LastSystemMessageText(world)).IsEqual("Lost Drifter");
    }

    [TestCase]
    public async Task A_target_that_comes_back_into_view_is_followed_again()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1f, 0f));
        var state = stranger.State;

        AltClick(world, stranger);
        _connection.Publish(new CharacterDisappearedEvent(StrangerId, SeeType.New));
        await WaitForSeconds(1);

        AssertThat(world.Hud.FollowLabel.Text).IsEqual("Following Drifter");
        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();

        _connection.Publish(new CharacterAppearedEvent(state with
        {
            Position = LandPosition + new System.Numerics.Vector2(6f, 0f),
        }, SeeType.New, null));
        await WaitUntil(() => _connection.Sent.OfType<MoveCommand>().Any());

        AssertThat(_connection.Sent.OfType<MoveCommand>().Single().Path[^1].X)
            .IsBetween(LandPosition.X + 4.5f, LandPosition.X + 5.5f);
        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task An_action_during_the_wait_for_a_lost_target_ends_the_follow_with_no_message()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1f, 0f));

        AltClick(world, stranger);
        _connection.Publish(new CharacterDisappearedEvent(StrangerId, SeeType.New));
        await WaitForSeconds(1);

        AssertThat(world.Hud.FollowLabel.Visible).IsTrue();

        ClickGround(world, LandPosition + new System.Numerics.Vector2(-2f, -2f));

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task Follow_in_the_player_menu_follows_a_pk_enemy_with_no_attack()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));
        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);

        AssertThat(menu.FollowButton.Text).IsEqual("Follow");

        await ClickControl(world, menu.FollowButton);

        AssertThat(menu.Visible).IsFalse();
        AssertThat(world.Hud.FollowLabel.Text).IsEqual($"Following {StrangerName}");
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task The_player_menu_hides_follow_while_the_player_has_a_stall_or_is_dead()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(SetStallStateId, 1));
        await WaitForFrames(1);
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(menu.Visible).IsTrue();
        AssertThat(menu.FollowButton.Visible).IsFalse();

        menu.Close();
        _connection.PublishStateList(StartPlayerId);
        await KillByUnseenAttacker(world.Player!);
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(menu.FollowButton.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_menu_of_a_party_member_shows_follow_only_when_the_member_is_in_view()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var menu = world.Hud.PlayerMenu;

        JoinPartyOfStranger();
        await WaitForFrames(1);
        await ClickControl(world, FrameOf(world, StrangerName).Ring, MouseButton.Right);

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Block");

        menu.Close();
        await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));
        await ClickControl(world, FrameOf(world, StrangerName).Ring, MouseButton.Right);

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Block", "Follow");

        await ClickControl(world, menu.FollowButton);

        AssertThat(world.Hud.FollowLabel.Text).IsEqual($"Following {StrangerName}");
    }

    [TestCase]
    public async Task Alt_click_on_a_party_frame_follows_a_member_that_is_a_pk_enemy_and_a_click_without_alt_does_nothing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));
        _connection.Publish(new PlayerKillingChangedEvent(StartPlayerId, PlayerKillingFlags.Map));
        JoinPartyOfStranger();
        await WaitForFrames(1);
        await ClickControl(world, FrameOf(world, StrangerName).Ring);

        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();
        AssertThat(world.Hud.PlayerMenu.Visible).IsFalse();

        await AltClickControl(world, FrameOf(world, StrangerName).Ring);

        AssertThat(world.Hud.FollowLabel.Text).IsEqual($"Following {StrangerName}");
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_click_on_a_state_icon_of_a_party_frame_opens_the_member_menu_or_follows_the_member()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));
        JoinPartyOfStranger();
        _connection.PublishStateList(StrangerId, new CharacterSkillState(CrippleStateId, 2, TimeSpan.FromSeconds(30)));

        var frame = FrameOf(world, StrangerName);

        await WaitUntil(() => AreIconsShown(frame.StateIcons, 1));
        await WaitForFrames(1);
        await ClickControl(world, frame.StateIcons.Icons[0], MouseButton.Right);

        AssertThat(world.Hud.PlayerMenu.Visible).IsTrue();
        AssertThat(world.Hud.PlayerMenu.TargetNameLabel.Text).IsEqual(StrangerName);

        world.Hud.PlayerMenu.Close();
        await AltClickControl(world, frame.StateIcons.Icons[0]);

        AssertThat(world.Hud.FollowLabel.Text).IsEqual($"Following {StrangerName}");
    }

    [TestCase]
    public async Task A_click_on_a_state_icon_of_the_hud_row_does_not_walk()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await WaitUntil(() => world.Player!.IsBodyShown);
        _connection.PublishStateList(StartPlayerId,
            new CharacterSkillState(TempestBoostStateId, 1, TimeSpan.FromSeconds(30)));
        await WaitUntil(() => AreIconsShown(world.Hud.HelpfulStateIcons, 1));
        await WaitForFrames(SceneChangeFrames);
        await ClickControl(world, world.Hud.HelpfulStateIcons.Icons[0]);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task Alt_click_on_the_frame_of_a_member_that_is_not_in_view_shows_a_message_and_keeps_the_follow()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Joined, "Barracuda",
            [new PartyMemberMessage(StartPlayerId, PlayerName), new PartyMemberMessage(AttackerId, "Barracuda")]));
        await WaitForFrames(1);
        AltClick(world, stranger);
        await AltClickControl(world, FrameOf(world, "Barracuda").Ring);

        AssertThat(LastSystemMessageText(world)).IsEqual("Barracuda is not nearby");
        AssertThat(world.Hud.FollowLabel.Text).IsEqual($"Following {StrangerName}");
    }

    [TestCase]
    public async Task A_party_member_at_sea_is_in_view_when_the_ship_of_the_member_is()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        _connection.Publish(new CharacterDisappearedEvent(StrangerId, SeeType.Switch));
        JoinPartyOfStranger();
        await WaitForFrames(1);
        await AltClickControl(world, FrameOf(world, StrangerName).Ring);

        AssertThat(LastSystemMessageText(world)).IsEqual($"{StrangerName} is not nearby");
        AssertThat(world.Hud.FollowLabel.Visible).IsFalse();

        await AddPlayerShip(world, StartPosition - new System.Numerics.Vector2(14f, 0f), StrangerId, StrangerName);
        await ClickControl(world, FrameOf(world, StrangerName).Ring, MouseButton.Right);

        AssertThat(world.Hud.PlayerMenu.FollowButton.Visible).IsTrue();

        world.Hud.PlayerMenu.Close();
        await AltClickControl(world, FrameOf(world, StrangerName).Ring);

        AssertThat(world.Hud.FollowLabel.Text).IsEqual($"Following {StrangerName}");
    }

    private void JoinPartyOfStranger()
    {
        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Joined, StrangerName,
            [new PartyMemberMessage(StrangerId, StrangerName), new PartyMemberMessage(StartPlayerId, PlayerName)]));
    }

    private static void AltClick(WorldScene world, Character character)
    {
        var point = PointAt(world, character);

        ClickMouse(world, point, isPressed: true, isAltPressed: true);
        ClickMouse(world, point, isPressed: false, isAltPressed: true);
    }

    private static float DistanceBetween(Character first, Character second)
    {
        return first.Motion.MapPosition.DistanceTo(second.Motion.MapPosition);
    }

    private static System.Numerics.Vector2 ToContractPoint(Vector2 mapPoint)
    {
        return new System.Numerics.Vector2(mapPoint.X, mapPoint.Y);
    }

    private async Task AssertPlayerHover(WorldScene world, Character character)
    {
        AssertThat(await HoverAt(world, PointAt(world, character))).IsEqual(CursorKey.Player);
        AssertThat(world.PlayerController.HighlightedCharacter).IsSame(character);
    }

    [TestCase]
    public async Task A_harmful_skill_on_a_player_with_no_player_killing_flag_shows_166_and_sends_nothing()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(FallenPharaohSkillId, 1)]));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        world.PlayerAttack.UseSkill(FallenPharaohSkillId);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(FallenPharaohSkillId);

        ClickMouse(world, PointAt(world, stranger), isPressed: true);
        ClickMouse(world, PointAt(world, stranger), isPressed: false);

        AssertThat(LastSystemMessageText(world))
            .IsEqual("Not in PK Zone. Unable to cast [Fallen Pharaoh] on other players");
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(FallenPharaohSkillId);
    }

    [TestCase]
    public async Task An_armed_heal_click_on_the_player_casts_it_on_the_player()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(HealSkillId, 1)]));

        await WaitUntil(() => world.Player!.IsBodyShown);

        await ClickPlayerWithHeal(world);
    }

    [TestCase]
    public async Task An_armed_heal_click_on_the_player_ignores_a_tree_at_the_same_place()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(HealSkillId, 1)]));

        await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree, StartPosition);
        await WaitUntil(() => world.Player!.IsBodyShown);

        await ClickPlayerWithHeal(world);
    }

    [TestCase]
    public async Task A_click_on_the_player_frame_casts_the_armed_heal_on_the_player()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(HealSkillId, 1)]));

        await WaitForFrames(SceneChangeFrames);
        await ClickControl(world, world.Hud.PlayerFrame.Ring);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();

        world.PlayerAttack.UseSkill(HealSkillId);
        await ClickControl(world, world.Hud.PlayerFrame.Ring);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(HealSkillId);
        AssertThat(cast.TargetId).IsEqual(StartPlayerId);
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
    }

    [TestCase]
    public async Task A_click_on_a_party_frame_casts_the_armed_heal_on_the_member_only_when_the_member_is_in_view()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(HealSkillId, 1)]));

        JoinPartyOfStranger();
        await WaitForFrames(1);
        world.PlayerAttack.UseSkill(HealSkillId);
        await ClickControl(world, FrameOf(world, StrangerName).Ring);

        AssertThat(LastSystemMessageText(world)).IsEqual($"{StrangerName} is not nearby");
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(HealSkillId);

        await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        await ClickControl(world, FrameOf(world, StrangerName).Ring);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(HealSkillId);
        AssertThat(cast.TargetId).IsEqual(StrangerId);
    }

    [TestCase]
    public async Task An_armed_woodcutting_click_on_a_tree_casts_200_on_the_tree_also_as_the_default_skill()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1)], defaultSkillId: WoodcuttingSkillId));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        world.PlayerAttack.UseSkill(WoodcuttingSkillId);
        await WaitForFrames(SceneChangeFrames);
        await MoveMouse(world, PointAt(world, tree));
        world.PlayerController._Process(0);

        AssertThat(world.PlayerController.HighlightedCharacter).IsSame(tree);

        ClickMouse(world, PointAt(world, tree), isPressed: true);
        ClickMouse(world, PointAt(world, tree), isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(WoodcuttingSkillId);
        AssertThat(cast.TargetId).IsEqual(TreeId);
        AssertThat(world.PlayerAttack.Target).IsSame(tree);
        AssertThat(world.PlayerController.AttackSign.Visible).IsTrue();
        AssertThat(world.PlayerController.AttackSign.Ring.Color.IsEqualApprox(new Color("ffb84d", 0.9f))).IsTrue();
    }

    [TestCase]
    public async Task A_plain_click_on_a_tree_finds_woodcutting_when_manufacturing_is_before_it_in_the_bag()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(ManufacturingSkillId, 1), BagSkillAt(WoodcuttingSkillId, 2)]));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        AssertThat(world.PlayerAttack.FindLifeSkill(tree)?.Id).IsEqual(WoodcuttingSkillId);
    }

    [TestCase]
    public async Task A_plain_click_on_a_tree_finds_woodcutting_when_manufacturing_is_after_it_in_the_bag()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1), BagSkillAt(ManufacturingSkillId, 2)]));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        AssertThat(world.PlayerAttack.FindLifeSkill(tree)?.Id).IsEqual(WoodcuttingSkillId);
    }

    [TestCase]
    public async Task A_plain_click_on_a_tree_finds_no_skill_when_only_manufacturing_is_active()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(ManufacturingSkillId, 1)]));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        AssertThat(world.PlayerAttack.FindLifeSkill(tree)).IsNull();
    }

    [TestCase]
    public async Task A_hovered_tree_shows_the_resource_plate_with_a_white_name_and_no_guild_line()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);
        var plate = tree.Nameplate;

        await MoveMouse(world, (PointAt(world, world.Player!) * 2f) - PointAt(world, tree));

        AssertThat(plate.NameLabel.Visible).IsFalse();

        await MoveMouse(world, PointAt(world, tree));

        AssertThat(plate.NameLabel.Visible).IsTrue();
        AssertThat(plate.NameLabel.Text).IsEqual($"Resource {TreeId}");
        AssertThat(plate.NameLabel.HasThemeColorOverride(FontColorName)).IsFalse();
        AssertThat(plate.GuildLine.Visible).IsFalse();
        AssertThat(plate.BarGroup.Visible).IsTrue();
        AssertThat(plate.BarGroup.LevelCell.Visible).IsFalse();
        AssertThat(plate.BarGroup.CustomMinimumSize).IsEqual(new Vector2(84f, 8f));
        AssertThat(plate.BarGroup.GetThemeColor(NameplateStyle.ResourceName)).IsEqual(new Color("ffb84d"));
        AssertThat(world.Hud.BossPanel.Visible).IsFalse();
    }

    [TestCase]
    public async Task An_armed_mining_click_on_a_tree_shows_158_and_sends_nothing()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(MiningSkillId, 1)]));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        world.PlayerAttack.UseSkill(MiningSkillId);
        await WaitForFrames(SceneChangeFrames);
        ClickMouse(world, PointAt(world, tree), isPressed: true);
        ClickMouse(world, PointAt(world, tree), isPressed: false);

        AssertThat(LastSystemMessageText(world)).IsEqual("[Mining] can only be used to mine");
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(MiningSkillId);
    }

    [TestCase]
    public async Task An_armed_repair_click_on_a_building_casts_254_on_the_building()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(RepairSkillId, 1)], defaultSkillId: RepairSkillId));
        var building = await AddResource(world, BuildingId, BuildingHandle, BlueBaseTypeId,
            CharacterControlType.MonsterRepairable);

        world.PlayerAttack.UseSkill(RepairSkillId);
        await WaitForFrames(SceneChangeFrames);
        ClickMouse(world, PointAt(world, building), isPressed: true);
        ClickMouse(world, PointAt(world, building), isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(RepairSkillId);
        AssertThat(cast.TargetId).IsEqual(BuildingId);
        AssertThat(world.PlayerController.AttackSign.Ring.Color.IsEqualApprox(new Color("0037ff", 0.9f))).IsTrue();
    }

    [TestCase]
    public async Task A_tree_under_the_pointer_shows_the_attack_pointer_and_the_highlight_only_with_woodcutting_as_the_default_skill()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1)], defaultSkillId: WoodcuttingSkillId));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        await MoveMouse(world, PointAt(world, tree));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Attack);
        AssertThat(world.PlayerController.HighlightedCharacter).IsSame(tree);

        _connection.Publish(new SkillBagChangedEvent(StartPlayerId, SkillBagSyncType.Modify, BareHandSkillId,
            [BagSkillAt(WoodcuttingSkillId, 1) with { IsActive = false }]));
        await WaitForFrames(SceneChangeFrames);
        _cursorService.EndFrame();
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Normal);
        AssertThat(world.PlayerController.HighlightedCharacter).IsNull();
    }

    [TestCase]
    public async Task With_woodcutting_as_the_default_skill_a_monster_and_a_dead_tree_show_the_normal_pointer_and_a_monster_click_walks()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1)], defaultSkillId: WoodcuttingSkillId));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(0f, 3f));

        await WaitUntil(() => bandit.IsBodyShown);

        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree,
            StartPosition + new System.Numerics.Vector2(6f, 0f), hp: 0, lifeState: CharacterLifeState.Dying);

        foreach (var target in new[] { bandit, tree })
        {
            await MoveMouse(world, PointAt(world, target));
            _cursorService.EndFrame();
            world.PlayerController._Process(0);

            AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Normal);
        }

        await MoveMouse(world, PointAt(world, bandit));
        world.PlayerController.MoveTargetMarker.Hide();
        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(world.PlayerController.MoveTargetMarker.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_click_on_a_tree_casts_woodcutting_one_time_and_the_server_gather_goes_on_with_no_new_send()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1) with { Cooldown = RepeatCooldown }], defaultSkillId: WoodcuttingSkillId));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        ClickMouse(world, PointAt(world, tree), isPressed: true);
        ClickMouse(world, PointAt(world, tree), isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(WoodcuttingSkillId);
        AssertThat(cast.TargetId).IsEqual(TreeId);
        AssertThat(cast.TargetHandle).IsEqual(TreeHandle);
        AssertThat(world.PlayerController.AttackSign.Ring.Color.IsEqualApprox(new Color("ffb84d", 0.9f))).IsTrue();

        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [StartPosition, StartPosition], MoveStates.InRange,
            null));

        for (var hp = 9; hp >= 8; hp--)
        {
            PublishGatherHit(hp);
            await WaitForSeconds(RepeatCooldown * 1.5);

            AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
            AssertThat(world.PlayerAttack.Target).IsSame(tree);
        }

        PublishGatherHit(0, isDead: true);
        _connection.Publish(new CharacterCastEvent(StartPlayerId, CastFightId, WoodcuttingSkillId, TimeSpan.Zero, null,
            null, FightStates.TargetDead, new ChangedAttributes(), []));
        await WaitForSeconds(RepeatCooldown * 1.5);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(world.PlayerAttack.Target).IsNull();
    }

    [TestCase]
    public async Task A_click_on_a_tree_or_a_building_with_no_matching_default_skill_walks_to_the_ground_under_it()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(MiningSkillId, 1), BagSkillAt(RepairSkillId, 1)]));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree,
            StartPosition + new System.Numerics.Vector2(6f, 0f));
        var building = await AddResource(world, BuildingId, BuildingHandle, BlueBaseTypeId,
            CharacterControlType.MonsterRepairable, StartPosition - new System.Numerics.Vector2(8f, 0f));

        foreach (var target in new[] { tree, building })
        {
            var bodyPoint = PointAt(world, target);

            await MoveMouse(world, bodyPoint);
            _cursorService.EndFrame();
            world.PlayerController._Process(0);

            AssertThat(world.PlayerController.HoveredCharacter).IsSame(target);
            AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Normal);

            world.PlayerController.MoveTargetMarker.Hide();
            ClickMouse(world, bodyPoint, isPressed: true);
            ClickMouse(world, bodyPoint, isPressed: false);

            AssertThat(world.PlayerController.MoveTargetMarker.Visible).IsTrue();
            AssertThat(world.PlayerAttack.Target).IsNull();
        }

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task An_alt_click_on_a_tree_opens_no_monster_info_window()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1)]));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        ClickMouse(world, PointAt(world, tree), isPressed: true, isAltPressed: true);
        ClickMouse(world, PointAt(world, tree), isPressed: false, isAltPressed: true);

        AssertThat(world.Hud.IsMonsterInfoOpen).IsFalse();
    }

    [TestCase]
    public async Task A_click_on_a_tree_in_the_woodcutting_cooldown_shows_not_ready_and_sends_nothing()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1) with { Cooldown = RepeatCooldown * 10 }], defaultSkillId: WoodcuttingSkillId));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        world.SkillBag.CooldownClock.Start(WoodcuttingSkillId, RepeatCooldown * 10, DateTime.UtcNow);
        ClickMouse(world, PointAt(world, tree), isPressed: true);
        ClickMouse(world, PointAt(world, tree), isPressed: false);

        AssertThat(LastSystemMessageText(world)).StartsWith("Woodcutting is not ready");
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_gather_hit_with_no_hp_change_stops_the_gather()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1) with { Cooldown = RepeatCooldown }], defaultSkillId: WoodcuttingSkillId));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        ClickMouse(world, PointAt(world, tree), isPressed: true);
        ClickMouse(world, PointAt(world, tree), isPressed: false);
        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [StartPosition, StartPosition], MoveStates.InRange,
            null));
        PublishGatherHit(null);
        await WaitForSeconds(RepeatCooldown * 1.5);

        AssertThat(_connection.Sent.OfType<StopMoveCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(world.PlayerAttack.Target).IsNull();
    }

    [TestCase]
    public async Task A_walk_click_during_a_gather_stops_it()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1) with { Cooldown = RepeatCooldown }], defaultSkillId: WoodcuttingSkillId));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        ClickMouse(world, PointAt(world, tree), isPressed: true);
        ClickMouse(world, PointAt(world, tree), isPressed: false);
        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [StartPosition, StartPosition], MoveStates.InRange,
            null));
        PublishGatherHit(9);
        ClickGround(world, StartPosition + new System.Numerics.Vector2(-4f, 0f));
        await WaitForSeconds(RepeatCooldown * 1.5);

        AssertThat(_connection.Sent.OfType<StopMoveCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(world.PlayerAttack.Target).IsNull();
    }

    [TestCase]
    public async Task A_click_from_a_ship_on_a_wreck_with_salvage_active_casts_salvage_from_the_ship()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ship = await Board(world);

        _connection.Publish(new SkillBagChangedEvent(StartPlayerId, SkillBagSyncType.Modify, CannonShotSkillId,
            [BagSkillAt(SalvageSkillId, 1)]));

        var wreck = await AddWreck(world, ship);

        await MoveMouse(world, PointAt(world, wreck));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Attack);

        ClickMouse(world, PointAt(world, wreck), isPressed: true);
        ClickMouse(world, PointAt(world, wreck), isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.WorldId).IsEqual(StartShipId);
        AssertThat(cast.SkillId).IsEqual(SalvageSkillId);
        AssertThat(cast.TargetId).IsEqual(WreckId);
        AssertThat(world.PlayerAttack.Target).IsSame(wreck);
    }

    [TestCase]
    public async Task A_skill_source_that_ends_a_gather_fight_sends_no_new_cast_after_a_click_or_a_shift_click()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WoodcuttingSkillId, 1) with { Cooldown = RepeatCooldown }], defaultSkillId: WoodcuttingSkillId));
        var tree = await AddResource(world, TreeId, TreeHandle, PineTreeTypeId, CharacterControlType.MonsterTree);

        ClickMouse(world, PointAt(world, tree), isPressed: true);
        ClickMouse(world, PointAt(world, tree), isPressed: false);
        await EndGatherFight();

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);

        world.PlayerAttack.UseSkill(WoodcuttingSkillId);
        await WaitForFrames(SceneChangeFrames);
        ClickMouse(world, PointAt(world, tree), isPressed: true, isShiftPressed: true);
        ClickMouse(world, PointAt(world, tree), isPressed: false, isShiftPressed: true);
        await EndGatherFight();

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(2);
        AssertThat(world.PlayerAttack.Target).IsNull();
    }

    [TestCase]
    public async Task A_click_from_a_ship_on_a_wreck_with_salvage_inactive_walks_and_sends_no_cast()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ship = await Board(world);

        _connection.Publish(new SkillBagChangedEvent(StartPlayerId, SkillBagSyncType.Modify, CannonShotSkillId,
            [BagSkillAt(SalvageSkillId, 1) with { IsActive = false }]));

        var wreck = await AddWreck(world, ship);

        world.PlayerController.MoveTargetMarker.Hide();
        ClickMouse(world, PointAt(world, wreck), isPressed: true);
        ClickMouse(world, PointAt(world, wreck), isPressed: false);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(world.PlayerController.MoveTargetMarker.Visible).IsTrue();
        AssertThat(world.PlayerAttack.Target).IsNull();
    }

    private async Task EndGatherFight()
    {
        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [StartPosition, StartPosition], MoveStates.InRange,
            null));
        PublishGatherHit(9);
        _connection.Publish(new CharacterCastEvent(StartPlayerId, CastFightId, WoodcuttingSkillId, TimeSpan.Zero, null,
            null, FightStates.Stop, new ChangedAttributes(), []));
        await WaitForSeconds(RepeatCooldown * 2.5);
    }

    private async Task<Character> AddWreck(WorldScene world, Character ship)
    {
        _connection.Publish(new CharacterAppearedEvent(ship.State with
        {
            WorldId = WreckId, ControlType = CharacterControlType.MonsterDeadShip, Name = "Wreck",
            Position = StartPosition - new System.Numerics.Vector2(6f, 0f), Handle = WreckHandle, OwnerId = 0,
            ShipLook = null,
        }, SeeType.New, null));

        var wreck = world.CharacterRegistry.Find(WreckId)!;

        await WaitUntil(() => wreck.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        return wreck;
    }

    private void PublishGatherHit(int? hp, bool isDead = false)
    {
        _connection.Publish(new CharacterCastEvent(StartPlayerId, CastFightId, WoodcuttingSkillId,
            TimeSpan.FromSeconds(RepeatCooldown), TreeId, null, FightStates.None, new ChangedAttributes(), []));
        _connection.Publish(new CharacterHitEvent(TreeId, StartPlayerId, WoodcuttingSkillId,
            new HitResult(isDead, new ChangedAttributes { Hp = hp }), null, isCritical: false,
            isMissed: false, null) { FightId = CastFightId });
    }
    [TestCase]
    public async Task A_short_right_click_on_another_player_opens_the_player_menu_and_a_duel_click_sends_the_fight_ask()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;
        var point = PointAt(world, stranger);

        RightClickMouse(world, point);
        await WaitForFrames(1);

        AssertThat(menu.Visible).IsTrue();
        AssertThat(menu.GlobalPosition).IsEqual(point);
        AssertThat(menu.Size.X).IsGreaterEqual(PlayerMenuMinimumWidth);
        AssertThat(menu.TargetNameLabel.Text).IsEqual(StrangerName);
        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Party invite", "PM", "Duel", "Block", "Follow");

        await ClickControl(world, menu.DuelButton);

        AssertThat(_connection.Sent.OfType<FightAskCommand>())
            .ContainsExactly(new FightAskCommand(FightKind.Duel, StrangerId, StrangerHandle));
        AssertThat(menu.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_player_menu_shows_party_fight_for_two_leaders_party_invite_for_a_leader_or_no_party_and_leave_party_in_one_party()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, StartPlayerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StrangerId));
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(VisibleEntryTexts(menu))
            .ContainsExactly("Party invite", "PM", "Duel", "Party fight", "Block", "Follow");

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StartPlayerId));
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Leave party", "PM", "Duel", "Block", "Follow");

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, AttackerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, 0));
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Duel", "Block", "Follow");

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, AttackerId));
        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);
        await ClickControl(world, menu.LeavePartyButton);

        AssertThat(_connection.Sent.OfType<LeavePartyCommand>().Count()).IsEqual(1);
        AssertThat(menu.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_short_right_click_on_the_main_character_opens_only_leave_party_and_only_in_a_party()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        RightClickMouse(world, PointAt(world, stranger));
        RightClickMouse(world, PointAt(world, world.Player!));

        AssertThat(menu.Visible).OverrideFailureMessage("menu with no party").IsFalse();

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, AttackerId));
        RightClickMouse(world, PointAt(world, world.Player!));
        await WaitForFrames(1);

        AssertThat(menu.Visible).IsTrue();
        AssertThat(menu.TargetNameLabel.Text).IsEqual(PlayerName);
        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Leave party");

        await ClickControl(world, menu.LeavePartyButton);

        AssertThat(_connection.Sent.OfType<LeavePartyCommand>().Count()).IsEqual(1);
    }

    [TestCase]
    public async Task A_right_click_on_the_own_portrait_opens_only_leave_party_and_only_in_a_party()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var menu = world.Hud.PlayerMenu;
        var portrait = world.Hud.PlayerFrame.Ring;

        await ClickControl(world, portrait, MouseButton.Right);

        AssertThat(menu.Visible).OverrideFailureMessage("menu with no party").IsFalse();

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, StartPlayerId));
        await ClickControl(world, portrait, MouseButton.Right);

        AssertThat(menu.Visible).IsTrue();
        AssertThat(menu.GlobalPosition).IsEqual(Center(portrait));
        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Leave party");

        await ClickControl(world, menu.LeavePartyButton);

        AssertThat(_connection.Sent.OfType<LeavePartyCommand>().Count()).IsEqual(1);
        AssertThat(menu.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_right_click_on_a_member_portrait_opens_private_message_for_each_member_and_kick_only_for_the_party_leader()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var menu = world.Hud.PlayerMenu;

        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Joined, StrangerName,
        [
            new PartyMemberMessage(AttackerId, "Barracuda"), new PartyMemberMessage(StartPlayerId, PlayerName),
            new PartyMemberMessage(StrangerId, StrangerName),
        ]));
        await WaitForFrames(1);
        await ClickControl(world, FrameOf(world, StrangerName).Ring, MouseButton.Right);

        AssertThat(menu.Visible).OverrideFailureMessage("menu for a member who is not the leader").IsTrue();
        AssertThat(menu.TargetNameLabel.Text).IsEqual(StrangerName);
        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Block");

        menu.Close();
        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Left, "Barracuda",
            [new PartyMemberMessage(StartPlayerId, PlayerName), new PartyMemberMessage(StrangerId, StrangerName)]));
        await WaitForFrames(1);
        var portrait = FrameOf(world, StrangerName).Ring;

        await ClickControl(world, portrait, MouseButton.Right);

        AssertThat(menu.Visible).IsTrue();
        AssertThat(menu.GlobalPosition).IsEqual(Center(portrait));
        AssertThat(menu.TargetNameLabel.Text).IsEqual(StrangerName);
        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Kick", "Block");

        await ClickControl(world, menu.KickButton);

        AssertThat(_connection.Sent.OfType<KickPartyMemberCommand>().Select(command => command.MemberId))
            .ContainsExactly(StrangerId);
        AssertThat(menu.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_right_click_on_a_sender_name_opens_party_invite_private_message_and_block_and_private_message_opens_the_tab_of_that_player()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var menu = world.Hud.PlayerMenu;

        _connection.Publish(new ChatMessageReceivedEvent(ChatChannel.World, "Barracuda", "LF party"));
        RightClickChatName(world, "Barracuda");
        await WaitForFrames(1);

        AssertThat(menu.Visible).IsTrue();
        AssertThat(menu.TargetNameLabel.Text).IsEqual("Barracuda");
        AssertThat(menu.TargetId).IsNull();
        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Party invite", "PM", "Block");

        await ClickControl(world, menu.PrivateMessageButton);

        AssertThat(menu.Visible).IsFalse();
        AssertThat(ChatTabTexts(world)).ContainsExactly("All", "System", "Barracuda");
        AssertThat(ChatTabButton(world, "Barracuda").ButtonPressed).IsTrue();
        AssertThat(ChatMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task Party_invite_from_a_sender_name_shows_with_no_party_or_for_a_leader_and_a_name_out_of_the_party()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var menu = world.Hud.PlayerMenu;

        _connection.Publish(new ChatMessageReceivedEvent(ChatChannel.World, "Barracuda", "LF party"));
        RightClickChatName(world, "Barracuda");
        await WaitForFrames(1);
        await ClickControl(world, menu.PartyInviteButton);

        AssertThat(LastSystemMessageText(world)).IsEqual(LowLevelInviteText);
        AssertThat(_connection.Sent.OfType<InviteToPartyCommand>()).IsEmpty();

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Level = 8 }));
        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Joined, StrangerName,
            [new PartyMemberMessage(StartPlayerId, PlayerName), new PartyMemberMessage(StrangerId, StrangerName)]));
        _connection.Publish(new ChatMessageReceivedEvent(ChatChannel.World, StrangerName, "here"));
        RightClickChatName(world, StrangerName);

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Block");

        _connection.Publish(new ChatMessageReceivedEvent(ChatChannel.World, "Barracuda", "LF party"));
        RightClickChatName(world, "Barracuda");
        await WaitForFrames(1);

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Party invite", "PM", "Block");

        await ClickControl(world, menu.PartyInviteButton);

        AssertThat(_connection.Sent.OfType<InviteToPartyCommand>().Single().CharacterName).IsEqual("Barracuda");

        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Joined, StrangerName,
            [new PartyMemberMessage(StrangerId, StrangerName), new PartyMemberMessage(StartPlayerId, PlayerName)]));
        RightClickChatName(world, "Barracuda");

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Block");
    }

    [TestCase]
    public async Task On_a_map_that_forbids_a_party_the_player_menu_shows_only_private_message_and_block()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            canParty: false));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, StartPlayerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StrangerId));
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(menu.Visible).IsTrue();
        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Block", "Follow");

        menu.Close();
        RightClickMouse(world, PointAt(world, world.Player!));

        AssertThat(menu.Visible).OverrideFailureMessage("menu on the main character").IsFalse();

        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Joined, StrangerName,
            [new PartyMemberMessage(StartPlayerId, PlayerName), new PartyMemberMessage(StrangerId, StrangerName)]));
        await WaitForFrames(1);
        await ClickControl(world, FrameOf(world, StrangerName).Ring, MouseButton.Right);

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Block", "Follow");

        _connection.Publish(new ChatMessageReceivedEvent(ChatChannel.World, "Barracuda", "LF party"));
        RightClickChatName(world, "Barracuda");

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("PM", "Block");
    }

    [TestCase]
    public async Task Block_on_a_player_shows_unblock_the_next_time_and_unblock_shows_block_again()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);
        await ClickControl(world, menu.BlockButton);

        AssertThat(menu.Visible).IsFalse();

        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Party invite", "PM", "Duel", "Unblock", "Follow");

        await ClickControl(world, menu.UnblockButton);

        AssertThat(menu.Visible).IsFalse();

        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Party invite", "PM", "Duel", "Block", "Follow");
    }

    [TestCase]
    public async Task The_player_menu_shows_trade_from_level_six_and_trade_sends_a_character_trade_request()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Party invite", "PM", "Duel", "Block", "Follow");

        menu.Close();
        SetPlayerLevel(TradeLevel);
        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Trade", "Party invite", "PM", "Duel", "Block", "Follow");

        await ClickControl(world, menu.TradeButton);

        AssertThat(_connection.Sent.OfType<RequestTradeCommand>())
            .ContainsExactly(new RequestTradeCommand(TradeKind.Character, StrangerId));
        AssertThat(menu.Visible).IsFalse();

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, AttackerId));
        RightClickMouse(world, PointAt(world, world.Player!));

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Leave party");
    }

    [TestCase]
    public async Task Trade_with_a_player_further_than_8_meters_walks_to_it_and_then_sends_the_trade_request()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(12f, 0f));
        var menu = world.Hud.PlayerMenu;

        SetPlayerLevel(TradeLevel);
        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);
        await ClickControl(world, menu.TradeButton);

        AssertThat(_connection.Sent.OfType<RequestTradeCommand>()).IsEmpty();
        AssertThat(world.Player!.Motion.IsMoving).IsTrue();

        await WaitUntil(() => _connection.Sent.OfType<RequestTradeCommand>().Any());

        AssertThat(_connection.Sent.OfType<RequestTradeCommand>())
            .ContainsExactly(new RequestTradeCommand(TradeKind.Character, StrangerId));
        AssertThat(world.Player.Motion.MapPosition.DistanceTo(stranger.Motion.MapPosition)).IsLessEqual(8f);
    }

    [TestCase]
    public async Task Trade_shows_on_a_map_that_forbids_a_party()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            canParty: false));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        SetPlayerLevel(TradeLevel);
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Trade", "PM", "Block", "Follow");
    }

    [TestCase]
    public async Task A_trade_request_shows_a_trade_card_decline_sends_nothing_and_accept_sends_the_accept()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        _connection.Publish(new TradeRequestedEvent(TradeKind.Character, StrangerId));
        await WaitForFrames(2);

        var card = VisibleInviteCards(world).Single();

        AssertThat(card.TitleLabel.Text).IsEqual("Trade request");
        AssertThat(card.NameLabel.Text).IsEqual(StrangerName);
        AssertThat(card.TextLabel.Text).IsEqual("asks you to trade");

        await ClickControl(world, card.DeclineButton);

        AssertThat(VisibleInviteCards(world)).IsEmpty();
        AssertThat(_connection.Sent.OfType<AcceptTradeCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<DeclineInviteCommand>()).IsEmpty();

        _connection.Publish(new TradeRequestedEvent(TradeKind.Character, StrangerId));
        await WaitForFrames(2);
        await ClickControl(world, VisibleInviteCards(world).Single().AcceptButton);

        AssertThat(_connection.Sent.OfType<AcceptTradeCommand>())
            .ContainsExactly(new AcceptTradeCommand(TradeKind.Character, StrangerId));
        AssertThat(VisibleInviteCards(world)).IsEmpty();
    }

    [TestCase]
    public async Task A_trade_request_from_a_player_out_of_sight_shows_no_card()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new TradeRequestedEvent(TradeKind.Character, StrangerId));
        await WaitForFrames(2);

        AssertThat(VisibleInviteCards(world)).IsEmpty();
    }

    [TestCase]
    public async Task A_trade_start_removes_the_trade_cards_blocks_the_player_menu_and_escape_sends_one_cancel()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        SetPlayerLevel(TradeLevel);
        _connection.Publish(new TradeRequestedEvent(TradeKind.Character, StrangerId));
        _connection.Publish(new PartyInvitedEvent(StrangerId, StrangerName));
        await WaitForFrames(2);

        AssertThat(VisibleInviteCards(world).Count()).IsEqual(2);

        _connection.Publish(new TradeStartedEvent(TradeKind.Character, StartPlayerId, StrangerId));
        await WaitForFrames(2);

        AssertThat(VisibleInviteCards(world).Select(card => card.TitleLabel.Text)).ContainsExactly("Party invite");

        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(menu.Visible).IsFalse();

        PressKey(world, Key.Escape);

        AssertThat(_connection.Sent.OfType<CancelTradeCommand>())
            .ContainsExactly(new CancelTradeCommand(TradeKind.Character, StrangerId));
        AssertThat(world.GameMenu.IsOpen).IsFalse();

        PressKey(world, Key.Escape);

        AssertThat(_connection.Sent.OfType<CancelTradeCommand>().Count()).IsEqual(1);
        AssertThat(world.GameMenu.IsOpen).IsFalse();
        AssertThat(world.Hud.TradeWindow.Visible).IsTrue();

        _connection.Publish(new TradeCancelledEvent(StartPlayerId));
        await WaitForFrames(2);

        AssertThat(LastSystemMessageText(world)).IsEqual("You have cancelled the trade");
        AssertThat(world.Hud.TradeWindow.Visible).IsFalse();

        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(menu.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_cancel_of_the_other_player_closes_the_trade_with_the_target_notice()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new TradeStartedEvent(TradeKind.Character, StrangerId, StartPlayerId));
        await WaitForFrames(2);
        _connection.Publish(new TradeCancelledEvent(StrangerId));
        await WaitForFrames(2);

        AssertThat(LastSystemMessageText(world)).IsEqual("Target has cancelled trade");

        PressKey(world, Key.Escape);

        AssertThat(_connection.Sent.OfType<CancelTradeCommand>()).IsEmpty();
        AssertThat(world.GameMenu.IsOpen).IsTrue();
    }

    [TestCase]
    public async Task A_map_change_to_another_map_ends_the_trade_with_no_cancel_and_removes_the_trade_cards()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        _connection.Publish(new TradeStartedEvent(TradeKind.Character, StartPlayerId, StrangerId));
        await WaitForFrames(2);
        _connection.Publish(new TradeRequestedEvent(TradeKind.Character, StrangerId));
        await WaitForFrames(2);

        AssertThat(VisibleInviteCards(world).Count()).IsEqual(1);

        await SwitchMap(world, EnterOnShip(OtherMapName, OtherMapPlayerId, OtherMapShipId, OtherMapPosition));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(VisibleInviteCards(world)).IsEmpty();

        PressKey(world, Key.Escape);

        AssertThat(_connection.Sent.OfType<CancelTradeCommand>()).IsEmpty();
        AssertThat(world.GameMenu.IsOpen).IsTrue();
    }

    private void SetPlayerLevel(int level)
    {
        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Level = level }));
    }

    private static IEnumerable<InviteCard> VisibleInviteCards(WorldScene world)
    {
        return world.Hud.InviteCards.GetChildren().OfType<InviteCard>().Where(card => card.Visible);
    }

    private static void RightClickChatName(WorldScene world, string playerName)
    {
        var label = world.Hud.ChatPanel.Messages.GetChildren().OfType<ChatMessageLabel>().Last();
        var position = label.GetGlobalRect().GetCenter();

        label.EmitSignal(RichTextLabel.SignalName.MetaHoverStarted, playerName);
        label.EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Right, Pressed = true, Position = position, GlobalPosition = position,
            });
    }

    private static IEnumerable<string> VisibleEntryTexts(PlayerMenu menu)
    {
        return menu.DuelButton.GetParent().GetChildren().OfType<Button>().Where(entry => entry.Visible)
            .Select(entry => entry.Text);
    }

    private static PartyFrame FrameOf(WorldScene world, string name)
    {
        return world.Hud.PartyFrames.GetChildren().OfType<PartyFrame>().Single(frame => frame.NameLabel.Text == name);
    }

    [TestCase]
    public async Task No_player_menu_opens_on_a_monster_an_npc_or_the_main_character_on_foot_or_on_a_ship()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        _connection.Publish(new CharacterAppearedEvent(world.Player!.State with
        {
            WorldId = NpcId, ControlType = CharacterControlType.Npc, Name = "Trader", OwnerId = 0,
            Position = StartPosition + new System.Numerics.Vector2(-1.5f, 0f),
        }, SeeType.New, null));

        var npc = world.CharacterRegistry.Find(NpcId)!;
        var menu = world.Hud.PlayerMenu;

        await WaitUntil(() => bandit.IsBodyShown && npc.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        foreach (var character in new[] { bandit, npc, world.Player! })
        {
            RightClickMouse(world, PointAt(world, character));

            AssertThat(menu.Visible).OverrideFailureMessage($"menu on {character.State.Name}").IsFalse();
        }

        var ship = await Board(world);

        RightClickMouse(world, PointAt(world, ship));

        AssertThat(menu.Visible).OverrideFailureMessage("menu on the own ship").IsFalse();

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartShipId, AttackerId));
        RightClickMouse(world, PointAt(world, ship));

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Leave party");
        AssertThat(menu.TargetNameLabel.Text).IsEqual(PlayerName);
    }

    [TestCase]
    public async Task At_sea_the_player_menu_of_a_ship_acts_on_its_captain_and_asks_the_ship_to_fight()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        SetPlayerLevel(8);
        await Board(world);

        var otherShip = await AddPlayerShip(world, StartPosition - new System.Numerics.Vector2(14f, 0f));
        var menu = world.Hud.PlayerMenu;

        RightClickMouse(world, PointAt(world, otherShip));

        AssertThat(menu.TargetNameLabel.Text).IsEqual(RaiderCaptainName);
        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Party invite", "PM", "Duel", "Block", "Follow");

        await WaitForFrames(1);
        await ClickControl(world, menu.PartyInviteButton);

        AssertThat(_connection.Sent.OfType<InviteToPartyCommand>().Single().CharacterName)
            .IsEqual(RaiderCaptainName);

        RightClickMouse(world, PointAt(world, otherShip));
        await WaitForFrames(1);
        await ClickControl(world, menu.DuelButton);

        AssertThat(_connection.Sent.OfType<FightAskCommand>())
            .ContainsExactly(new FightAskCommand(FightKind.Duel, RaiderId, RaiderHandle));

        RightClickMouse(world, PointAt(world, otherShip));
        await WaitForFrames(1);
        await ClickControl(world, menu.BlockButton);
        RightClickMouse(world, PointAt(world, otherShip));

        AssertThat(VisibleEntryTexts(menu)).ContainsExactly("Party invite", "PM", "Duel", "Unblock", "Follow");

        await WaitForFrames(1);
        await ClickControl(world, menu.PrivateMessageButton);

        AssertThat(ChatTabTexts(world)).ContainsExactly("All", "System", RaiderCaptainName);
    }

    [TestCase]
    public async Task At_sea_the_player_menu_opens_on_a_player_on_foot_without_trade()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(14f, 0f));

        SetPlayerLevel(TradeLevel);
        await Board(world);
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(VisibleEntryTexts(world.Hud.PlayerMenu))
            .ContainsExactly("Party invite", "PM", "Duel", "Block", "Follow");
    }

    [TestCase]
    public async Task From_land_the_player_menu_opens_on_a_ship_without_trade()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        SetPlayerLevel(TradeLevel);
        var otherShip = await AddPlayerShip(world, StartPosition - new System.Numerics.Vector2(14f, 0f));

        RightClickMouse(world, PointAt(world, otherShip));

        AssertThat(world.Hud.PlayerMenu.TargetNameLabel.Text).IsEqual(RaiderCaptainName);
        AssertThat(VisibleEntryTexts(world.Hud.PlayerMenu))
            .ContainsExactly("Party invite", "PM", "Duel", "Block", "Follow");
    }

    private async Task<Character> AddPlayerShip(WorldScene world, System.Numerics.Vector2 position,
        uint captainId = RaiderId, string captainName = RaiderCaptainName)
    {
        var ship = Enter(StartMapName, StartPlayerId, StartShipId, position, StartShipId).Ships[0];

        _connection.Publish(new CharacterAppearedEvent(ship with
        {
            WorldId = RaiderId, Name = RaiderName, OwnerId = captainId, OwnerName = captainName,
            Handle = RaiderHandle,
        }, SeeType.New, null));

        var otherShip = world.CharacterRegistry.Find(RaiderId)!;

        await WaitUntil(() => otherShip.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        return otherShip;
    }

    [TestCase]
    public async Task A_short_right_click_with_an_armed_skill_only_cancels_the_skill_and_the_next_one_opens_the_player_menu()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1)]));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);

        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(world.Hud.PlayerMenu.Visible).IsFalse();

        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(world.Hud.PlayerMenu.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_party_invite_below_level_8_shows_the_message_and_from_level_8_sends_the_invite()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);
        await ClickControl(world, menu.PartyInviteButton);

        AssertThat(LastSystemMessageText(world)).IsEqual(LowLevelInviteText);
        AssertThat(_connection.Sent.OfType<InviteToPartyCommand>()).IsEmpty();
        AssertThat(menu.Visible).IsFalse();

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Level = 8 }));
        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);
        await ClickControl(world, menu.PartyInviteButton);

        AssertThat(_connection.Sent.OfType<InviteToPartyCommand>().Single().CharacterName).IsEqual(StrangerName);
    }

    [TestCase]
    public async Task The_player_menu_closes_on_esc_a_click_out_of_it_the_target_out_of_sight_the_death_and_the_map_change()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var menu = world.Hud.PlayerMenu;

        RightClickMouse(world, PointAt(world, stranger));
        world.GetViewport().PushInput(new InputEventAction { Action = CancelAction, Pressed = true });

        AssertThat(menu.Visible).OverrideFailureMessage("open after esc").IsFalse();
        AssertThat(world.GameMenu.IsOpen).IsFalse();

        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);
        var outside = menu.GetGlobalRect().End + new Vector2(20f, 20f);

        world.GetViewport().PushInput(MouseButtonAt(outside, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(outside, isPressed: false), true);

        AssertThat(menu.Visible).OverrideFailureMessage("open after a click out of it").IsFalse();

        RightClickMouse(world, PointAt(world, stranger));
        _connection.Publish(new CharacterHitEvent(StartPlayerId, AttackerId, 0,
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null));

        AssertThat(menu.Visible).OverrideFailureMessage("open after the death").IsFalse();

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        RightClickMouse(world, PointAt(world, stranger));
        _connection.Publish(new CharacterDisappearedEvent(StrangerId, SeeType.New));

        AssertThat(menu.Visible).OverrideFailureMessage("open after the target left sight").IsFalse();

        stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        RightClickMouse(world, PointAt(world, stranger));

        AssertThat(menu.Visible).IsTrue();

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        AssertThat(menu.Visible).OverrideFailureMessage("open after the map change").IsFalse();
    }

    [TestCase]
    public async Task A_fight_invite_shows_both_sides_with_the_inviter_side_first_and_the_main_character_in_the_accent()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.FightInviteWindow;

        _connection.Publish(InviteToPartyFight());
        await WaitForFrames(1);

        AssertThat(window.Visible).IsTrue();
        AssertThat(window.Size.X).IsEqual(FightInviteWindowWidth);
        AssertThat(window.GetGlobalRect().GetCenter().DistanceTo(world.Hud.GetGlobalRect().GetCenter()))
            .IsLess(1f);
        AssertThat(window.Title).IsEqual("Party fight");
        AssertThat(window.SecondsLabel.Text).IsEqual("30s");
        AssertThat(RowTexts(window.InviterRows)).ContainsExactly("45 Barracuda Champion 12/30", "45 Seawind Cleric 7/19");
        AssertThat(RowTexts(window.TargetRows)).ContainsExactly("32 Sailor Herbalist 3/8", "18 Ed Swordsman 0/0");
        AssertThat(NameLabelOf(window.InviterRows, 0).ThemeTypeVariation).IsEqual(FightInviteWindowStyle.Name);
        AssertThat(NameLabelOf(window.TargetRows, 0).ThemeTypeVariation)
            .IsEqual(FightInviteWindowStyle.MainCharacterName);
        AssertThat(window.AcceptButton.Visible).IsTrue();
        AssertThat(window.DeclineButton.Visible).IsTrue();
        AssertThat(window.CloseButton.Visible).IsTrue();
        AssertThat(window.CancelButton.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<FightAnswerCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task Accept_on_a_fight_invite_sends_yes_and_closes_the_window()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.FightInviteWindow;

        _connection.Publish(InviteToDuel());
        await WaitForFrames(1);
        await ClickControl(world, window.AcceptButton);

        AssertThat(_connection.Sent.OfType<FightAnswerCommand>()).ContainsExactly(new FightAnswerCommand(true));
        AssertThat(window.Visible).IsFalse();
    }

    [TestCase]
    public async Task Decline_close_and_esc_on_a_fight_invite_send_no_and_close_the_window()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.FightInviteWindow;

        foreach (var answer in new Func<Task>[]
                 {
                     () => ClickControl(world, window.DeclineButton),
                     () => ClickControl(world, window.CloseButton),
                     () =>
                     {
                         world.GetViewport().PushInput(new InputEventAction { Action = CancelAction, Pressed = true });

                         return Task.CompletedTask;
                     },
                 })
        {
            _connection.Publish(InviteToDuel());
            await WaitForFrames(1);
            await answer();

            AssertThat(window.Visible).IsFalse();
        }

        AssertThat(_connection.Sent.OfType<FightAnswerCommand>()).ContainsExactly(new FightAnswerCommand(false),
            new FightAnswerCommand(false), new FightAnswerCommand(false));
        AssertThat(world.GameMenu.IsOpen).IsFalse();
    }

    [TestCase]
    public async Task A_fight_invite_counts_down_from_30_seconds_and_at_0_sends_no_and_closes()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.FightInviteWindow;

        _connection.Publish(InviteToDuel());
        await WaitForFrames(1);
        window._Process(17.5);

        AssertThat(window.SecondsLabel.Text).IsEqual("13s");
        AssertThat(window.Visible).IsTrue();

        window._Process(12.5);

        AssertThat(window.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<FightAnswerCommand>()).ContainsExactly(new FightAnswerCommand(false));
    }

    [TestCase]
    public async Task A_second_fight_invite_replaces_the_open_one()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.FightInviteWindow;

        _connection.Publish(InviteToPartyFight());
        await WaitForFrames(1);
        window._Process(10);
        _connection.Publish(InviteToDuel());
        await WaitForFrames(1);

        AssertThat(window.Title).IsEqual("Duel");
        AssertThat(window.SecondsLabel.Text).IsEqual("30s");
        AssertThat(RowTexts(window.InviterRows)).ContainsExactly("45 Barracuda Champion 12/30");
        AssertThat(RowTexts(window.TargetRows)).ContainsExactly("32 Sailor Herbalist 3/8");
        AssertThat(NameLabelOf(window.TargetRows, 0).ThemeTypeVariation)
            .IsEqual(FightInviteWindowStyle.MainCharacterDuelName);
        AssertThat(_connection.Sent.OfType<FightAnswerCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task The_inviter_sends_yes_at_once_and_sees_the_kind_of_its_ask_with_cancel()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var window = world.Hud.FightInviteWindow;

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, StartPlayerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StrangerId));
        RightClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(1);
        await ClickControl(world, world.Hud.PlayerMenu.PartyFightButton);
        _connection.Publish(new FightInvitedEvent([new FightMember(PlayerName, 32, "Herbalist", 8, 3)],
            [new FightMember(StrangerName, 40, "Hunter", 5, 2)]));
        await WaitForFrames(1);

        AssertThat(_connection.Sent.OfType<FightAnswerCommand>()).ContainsExactly(new FightAnswerCommand(true));
        AssertThat(window.Visible).IsTrue();
        AssertThat(window.Title).IsEqual("Party fight");
        AssertThat(NameLabelOf(window.InviterRows, 0).ThemeTypeVariation)
            .IsEqual(FightInviteWindowStyle.MainCharacterName);
        AssertThat(window.AcceptButton.Visible).IsFalse();
        AssertThat(window.DeclineButton.Visible).IsFalse();
        AssertThat(window.CloseButton.Visible).IsTrue();
        AssertThat(window.CancelButton.Visible).IsTrue();

        window._Process(30);

        AssertThat(window.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<FightAnswerCommand>()).ContainsExactly(new FightAnswerCommand(true));
    }

    [TestCase]
    public async Task Cancel_close_and_esc_of_the_inviter_send_no_and_close_the_window()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.FightInviteWindow;
        var invite = new FightInvitedEvent([new FightMember(PlayerName, 32, "Herbalist", 8, 3)],
            [new FightMember("Barracuda", 45, "Champion", 30, 12)]);

        foreach (var answer in new Func<Task>[]
                 {
                     () => ClickControl(world, window.CancelButton),
                     () => ClickControl(world, window.CloseButton),
                     () =>
                     {
                         world.GetViewport().PushInput(new InputEventAction { Action = CancelAction, Pressed = true });

                         return Task.CompletedTask;
                     },
                 })
        {
            _connection.Publish(invite);
            await WaitForFrames(1);
            await answer();

            AssertThat(window.Visible).IsFalse();
        }

        AssertThat(_connection.Sent.OfType<FightAnswerCommand>()).ContainsExactly(new FightAnswerCommand(true),
            new FightAnswerCommand(false), new FightAnswerCommand(true), new FightAnswerCommand(false),
            new FightAnswerCommand(true), new FightAnswerCommand(false));
        AssertThat(world.GameMenu.IsOpen).IsFalse();
    }

    [TestCase]
    public async Task The_inviter_takes_the_kind_of_its_ask_for_one_invite_and_not_after_a_map_change()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var window = world.Hud.FightInviteWindow;
        var invite = new FightInvitedEvent([new FightMember(PlayerName, 32, "Herbalist", 8, 3)],
            [new FightMember(StrangerName, 40, "Hunter", 5, 2)]);

        _connection.Publish(new CharacterTeamLeaderChangedEvent(StartPlayerId, StartPlayerId));
        _connection.Publish(new CharacterTeamLeaderChangedEvent(StrangerId, StrangerId));
        await AskToPartyFight(world, stranger);
        _connection.Publish(invite);
        await WaitForFrames(1);

        AssertThat(window.Title).IsEqual("Party fight");

        _connection.Publish(invite);
        await WaitForFrames(1);

        AssertThat(window.Title).OverrideFailureMessage("the kind of the ask on a second invite").IsEqual("Duel");

        window._Process(30);
        await AskToPartyFight(world, stranger);
        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(invite);
        await WaitForFrames(1);

        AssertThat(window.Title).OverrideFailureMessage("the kind of the ask after the map change").IsEqual("Duel");
    }

    [TestCase]
    public async Task The_fight_invite_closes_on_the_death_of_the_main_character_and_on_the_map_change()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.FightInviteWindow;

        _connection.Publish(InviteToDuel());
        _connection.Publish(new CharacterHitEvent(StartPlayerId, AttackerId, 0,
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null));

        AssertThat(window.Visible).OverrideFailureMessage("open after the death").IsFalse();

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(InviteToDuel());
        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        AssertThat(window.Visible).OverrideFailureMessage("open after the map change").IsFalse();
        AssertThat(_connection.Sent.OfType<FightAnswerCommand>()).IsEmpty();
    }

    private static FightInvitedEvent InviteToDuel()
    {
        return new FightInvitedEvent([new FightMember("Barracuda", 45, "Champion", 30, 12)],
            [new FightMember(PlayerName, 32, "Herbalist", 8, 3)]);
    }

    private static FightInvitedEvent InviteToPartyFight()
    {
        return new FightInvitedEvent(
            [new FightMember("Barracuda", 45, "Champion", 30, 12), new FightMember("Seawind", 45, "Cleric", 19, 7)],
            [new FightMember(PlayerName, 32, "Herbalist", 8, 3), new FightMember("Ed", 18, "Swordsman", 0, 0)]);
    }

    private async Task AskToPartyFight(WorldScene world, Character target)
    {
        RightClickMouse(world, PointAt(world, target));
        await WaitForFrames(1);

        AssertThat(world.Hud.PlayerMenu.Visible).IsTrue();

        await ClickControl(world, world.Hud.PlayerMenu.PartyFightButton);
    }

    private static IEnumerable<string> RowTexts(Container rows)
    {
        return rows.GetChildren().OfType<Control>().Where(row => row.Visible)
            .Select(row => string.Join(" ", row.GetChildren().OfType<Label>().Select(label => label.Text)));
    }

    private static Label NameLabelOf(Container rows, int index)
    {
        return rows.GetChild<FightInviteWindowRow>(index).NameLabel;
    }

    private async Task<Character> AddStranger(WorldScene world, System.Numerics.Vector2 position)
    {
        _connection.Publish(new CharacterAppearedEvent(world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId, OwnerName = StrangerName,
            Handle = StrangerHandle, Position = position,
        }, SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => stranger.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        return stranger;
    }

    private static void RightClickMouse(WorldScene world, Vector2 position)
    {
        ClickRightMouse(world, isPressed: true, position);
        ClickRightMouse(world, isPressed: false, position);
    }

    [TestCase]
    public async Task Alt_click_on_a_monster_opens_its_info_with_the_server_rates_and_does_not_attack()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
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

        var firstCheck = window.LootCells.GetChild(0).GetChild<CheckBox>(1);

        window.LootCells.GetChild(0).GetChild<Control>(0).EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });

        AssertThat(firstCheck.ButtonPressed).IsFalse();

        await MoveMouse(world, PointAt(world, raider));

        AssertThat(window.Title).IsEqual("Bandit");
    }

    [TestCase]
    public async Task A_skill_dragged_from_the_skill_window_goes_on_a_slot_and_its_key_arms_it_and_cancels_it()
    {
        var world = await EnterWorld(EnterWithHotbarSlots([BagSkillAt(BreakArmorSkillId, 1),
            BagSkillAt(TempestSlashSkillId, 1)], new Dictionary<int, HotbarSlot>
        {
            [5] = new HotbarSlot(HotbarSlotType.FightSkill, MissingSkillId),
        }));

        AssertThat(SentHotbarSlots()).ContainsExactly(new SentHotbarSlot(5, HotbarSlot.Empty));

        await WaitForFrames(SceneChangeFrames);

        var hotbarView = world.Hud.HotbarView;
        var bottomGap = world.Hud.Size.Y - hotbarView.GetRect().End.Y;

        AssertThat(hotbarView.Size).IsEqual(new Vector2(572, 92));
        AssertThat(bottomGap).IsEqual(16f);
        AssertThat(hotbarView.GetRect().GetCenter().X).IsEqual(world.Hud.Size.X / 2f);
        AssertThat(hotbarView.GetRect().Position.Y).IsGreaterEqual(world.Hud.ShipFrame.GetRect().End.Y);
        AssertThat(hotbarView.MainSlots[11].Size).IsEqual(new Vector2(44, 44));
        AssertThat(hotbarView.SecondSlots[0].GetGlobalRect().End.Y)
            .IsLess(hotbarView.MainSlots[0].GetGlobalRect().Position.Y);
        AssertThat(hotbarView.MainSlots.Select(slot => slot.KeyLabel.Text))
            .ContainsExactly("F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12");
        AssertThat(hotbarView.SecondSlots.Select(slot => slot.KeyLabel.Text))
            .ContainsExactly("1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=");
        AssertThat(hotbarView.MainSlots[0].Icon.Texture).IsNull();

        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);
        await DragControl(world, RowOf(world, BreakArmorSkillId), Center(world.Hud.HotbarView.MainSlots[0]));
        await WaitUntil(() => world.Hud.HotbarView.MainSlots[0].Icon.Texture != null);

        AssertThat(SentHotbarSlots()).ContainsExactly(new SentHotbarSlot(5, HotbarSlot.Empty),
            new SentHotbarSlot(0, new HotbarSlot(HotbarSlotType.FightSkill, BreakArmorSkillId)));
        AssertThat(_connection.Sent.OfType<SetHotbarSlotCommand>().Select(command => command.WorldId).Distinct())
            .ContainsExactly(StartPlayerId);
        AssertThat(world.Hud.HotbarView.MainSlots[0].Icon.Texture).IsNotNull();

        await DragControl(world, RowOf(world, TempestSlashSkillId), Center(world.Hud.HotbarView.MainSlots[1]));

        AssertThat(SentHotbarSlots()).HasSize(2);
        AssertThat(LastSystemMessageText(world)).IsEqual("[Tempest Slash] cannot be placed on the hotbar");

        ToggleSkillWindow(world);
        ToggleNpcList(world);
        world.Hud.NpcListWindow.SearchField.GrabFocus();
        PressKey(world, Key.F1);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();

        world.Hud.NpcListWindow.SearchField.ReleaseFocus();
        ToggleNpcList(world);
        PressKey(world, Key.F1);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);

        PressKey(world, Key.F1);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();

        PressKey(world, Key.Tab);
        await WaitForFrames(1);

        AssertThat(world.Hud.HotbarView.PageLabel.Text).IsEqual("2");
        AssertThat(world.Hud.HotbarView.MainSlots[0].Icon.Texture).IsNull();

        PressKey(world, Key.F1);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();

        world.Hud.HotbarView.PreviousPageButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(world.Hud.HotbarView.PageLabel.Text).IsEqual("1");
        AssertThat(world.Hud.HotbarView.PreviousPageButton.Disabled).IsTrue();
        AssertThat(world.Hud.HotbarView.NextPageButton.Disabled).IsFalse();
    }

    [TestCase]
    public async Task A_slot_dragged_on_a_slot_swaps_or_moves_and_a_slot_dragged_out_to_the_world_is_cleared()
    {
        var breakArmor = new HotbarSlot(HotbarSlotType.FightSkill, BreakArmorSkillId);
        var willOfSteel = new HotbarSlot(HotbarSlotType.FightSkill, WillOfSteelSkillId);
        var world = await EnterWorld(EnterWithHotbarSlots([BagSkillAt(BreakArmorSkillId, 1),
            BagSkillAt(WillOfSteelSkillId, 1)],
            new Dictionary<int, HotbarSlot> { [0] = breakArmor, [1] = willOfSteel }));
        var hotbarView = world.Hud.HotbarView;

        await WaitForFrames(SceneChangeFrames);
        await ClickControl(world, hotbarView.MainSlots[0]);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);

        await DragControl(world, hotbarView.MainSlots[0], Center(hotbarView.MainSlots[1]));

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(SentHotbarSlots())
            .ContainsExactly(new SentHotbarSlot(1, breakArmor), new SentHotbarSlot(0, willOfSteel));

        await DragControl(world, hotbarView.MainSlots[1], Center(hotbarView.SecondSlots[0]));

        AssertThat(SentHotbarSlots().Skip(2)).ContainsExactly(new SentHotbarSlot(SecondBarFirstSlot, breakArmor),
            new SentHotbarSlot(1, HotbarSlot.Empty));

        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);
        await DragControl(world, hotbarView.SecondSlots[0], Center(world.Hud.SkillWindow.TitleBar));

        AssertThat(SentHotbarSlots()).HasSize(4);

        await DragControl(world, hotbarView.SecondSlots[0], Center(world.Hud) with { Y = 300 });

        AssertThat(SentHotbarSlots().Skip(4))
            .ContainsExactly(new SentHotbarSlot(SecondBarFirstSlot, HotbarSlot.Empty));
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_bag_item_dragged_on_a_slot_stays_in_the_bag_and_the_slot_uses_or_equips_it()
    {
        var world = await EnterWorld(EnterWithHotbarSlots([], new Dictionary<int, HotbarSlot>
            {
                [2] = new HotbarSlot(HotbarSlotType.Item, 9),
            },
            new BagSync(24, [new BagSlot(0, BuildItem(AppleItemId) with { Count = 10 }),
                new BagSlot(5, BuildItem(ShortSwordItemId))])));
        var hotbarView = world.Hud.HotbarView;

        AssertThat(SentHotbarSlots()).ContainsExactly(new SentHotbarSlot(2, HotbarSlot.Empty));

        await WaitForFrames(SceneChangeFrames);
        ToggleInventory(world);
        await WaitForFrames(SceneChangeFrames);
        var bagGrid = world.Hud.InventoryWindow.BagGrid;
        await DragControl(world, bagGrid.GetChild<ItemCell>(0), Center(hotbarView.MainSlots[0]));
        await DragControl(world, bagGrid.GetChild<ItemCell>(5), Center(hotbarView.MainSlots[1]));
        ToggleInventory(world);
        await WaitUntil(() => hotbarView.MainSlots[0].Icon.Texture != null);

        AssertThat(SentHotbarSlots().Skip(1)).ContainsExactly(
            new SentHotbarSlot(0, new HotbarSlot(HotbarSlotType.Item, 0)),
            new SentHotbarSlot(1, new HotbarSlot(HotbarSlotType.Item, 5)));
        AssertThat(_connection.Sent.OfType<MoveBagItemCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<ThrowBagItemCommand>()).IsEmpty();
        AssertThat(hotbarView.MainSlots[0].Count.Text).IsEqual("10");

        PressKey(world, Key.F1);

        AssertThat(_connection.Sent.OfType<UseBagItemCommand>().Select(command => command.BagSlot)).ContainsExactly(0);

        await ClickControl(world, hotbarView.MainSlots[1]);
        await ClickControl(world, hotbarView.MainSlots[1], MouseButton.Right);

        AssertThat(_connection.Sent.OfType<EquipBagItemCommand>()
                .Select(command => new SentEquip(command.BagSlot, command.IsSecondSlot)))
            .ContainsExactly(new SentEquip(5, false), new SentEquip(5, true));
    }

    [TestCase]
    public async Task An_item_slot_follows_its_item_goes_to_the_next_stack_and_is_cleared_when_the_item_leaves()
    {
        var firstStack = new HotbarSlot(HotbarSlotType.Item, 0);
        var world = await EnterWorld(EnterWithHotbarSlots([], new Dictionary<int, HotbarSlot>
            {
                [0] = firstStack, [SecondBarFirstSlot] = firstStack,
            },
            new BagSync(24, [new BagSlot(0, BuildItem(AppleItemId)),
                new BagSlot(4, BuildItem(AppleItemId) with { Count = 3 })])));
        var hotbarView = world.Hud.HotbarView;

        await WaitForFrames(SceneChangeFrames);

        AssertThat(hotbarView.MainSlots[0].Count.Text).IsEqual("4");

        _connection.Publish(new BagChangedEvent(StartPlayerId,
            new BagSync(null, [new BagSlot(0, null), new BagSlot(7, BuildItem(AppleItemId))])
            {
                Type = BagSyncType.Switch,
            }));
        _connection.Publish(new BagChangedEvent(StartPlayerId,
            new BagSync(null, [new BagSlot(7, null)]) { Type = BagSyncType.System }));

        AssertThat(hotbarView.MainSlots[0].Count.Text).IsEqual("3");

        _connection.Publish(new BagChangedEvent(StartPlayerId,
            new BagSync(null, [new BagSlot(4, null)]) { Type = BagSyncType.Throw }));

        var nextStack = new HotbarSlot(HotbarSlotType.Item, 4);
        var movedStack = new HotbarSlot(HotbarSlotType.Item, 7);

        AssertThat(SentHotbarSlots()).ContainsExactly(new SentHotbarSlot(0, movedStack),
            new SentHotbarSlot(SecondBarFirstSlot, movedStack), new SentHotbarSlot(0, nextStack),
            new SentHotbarSlot(SecondBarFirstSlot, nextStack), new SentHotbarSlot(0, HotbarSlot.Empty),
            new SentHotbarSlot(SecondBarFirstSlot, HotbarSlot.Empty));
        AssertThat(hotbarView.MainSlots[0].Icon.Texture).IsNull();
        AssertThat(hotbarView.MainSlots[0].Count.Text).IsEmpty();
    }

    [TestCase]
    public async Task Enter_gives_focus_to_the_chat_input_a_send_keeps_it_and_enter_on_an_empty_input_removes_it()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var input = world.Hud.ChatPanel.InputEdit;

        await WaitForFrames(SceneChangeFrames);
        PressKey(world, Key.Enter);

        AssertThat(input.HasFocus()).IsTrue();

        input.Text = "&make 481,1";
        PressKey(world, Key.Enter);

        AssertThat(_connection.Sent.OfType<SendLocalMessageCommand>().Select(command => command.Text))
            .ContainsExactly("&make 481,1");
        AssertThat(input.Text).IsEmpty();
        AssertThat(input.HasFocus()).IsTrue();
        AssertThat(ChatMessageTexts(world)).IsEmpty();

        PressKey(world, Key.Enter);

        AssertThat(input.HasFocus()).IsFalse();
    }

    [TestCase]
    public async Task While_the_chat_input_has_focus_a_hotbar_key_uses_no_skill_and_a_window_key_opens_no_window()
    {
        var world = await EnterWorld(EnterWithHotbarSlots([BagSkillAt(BreakArmorSkillId, 1)],
            new Dictionary<int, HotbarSlot> { [0] = new HotbarSlot(HotbarSlotType.FightSkill, BreakArmorSkillId) }));
        var input = world.Hud.ChatPanel.InputEdit;

        await WaitForFrames(SceneChangeFrames);
        PressKey(world, Key.Enter);
        input.Text = "hold on";
        PressKey(world, Key.F1);
        world.GetViewport().PushInput(new InputEventKey { Keycode = Key.E, AltPressed = true, Pressed = true });

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(world.Hud.IsInventoryOpen).IsFalse();

        PressKey(world, Key.Escape);

        AssertThat(input.HasFocus()).IsFalse();
        AssertThat(input.Text).IsEqual("hold on");

        PressKey(world, Key.F1);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);
    }

    [TestCase]
    public async Task A_local_message_of_a_character_in_view_shows_in_the_chat_panel_and_stays_through_a_map_change()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world), SeeType.New, null));
        _connection.Publish(new LocalMessageReceivedEvent(StrangerId, "[b]hi[/b] <r>"));
        _connection.Publish(new LocalMessageReceivedEvent(UnseenSenderId, "lost"));
        world.Hud.ChatPanel.InputEdit.Text = "half a message";

        AssertThat(ChatMessageTexts(world)).ContainsExactly("[Local] Drifter: [b]hi[/b] <r>");

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, SameMapPosition));

        AssertThat(ChatMessageTexts(world)).ContainsExactly("[Local] Drifter: [b]hi[/b] <r>");
        AssertThat(world.Hud.ChatPanel.InputEdit.Text).IsEqual("half a message");
    }

    [TestCase]
    public async Task A_local_message_shows_a_speech_bubble_over_its_speaker_and_other_messages_show_none()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world), SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;

        _connection.Publish(new LocalMessageReceivedEvent(StrangerId, "wait for me\nat the gate"));
        _connection.Publish(new LocalMessageReceivedEvent(StartPlayerId, "on my way"));
        _connection.Publish(new LocalMessageReceivedEvent(UnseenSenderId, "lost"));
        _connection.Publish(new SystemMessageReceivedEvent("Obtained Apple x 1"));

        AssertThat(SpeechBubbles(world).Select(bubble => bubble.Speaker))
            .ContainsExactly(stranger.Nameplate, world.Player!.Nameplate);
        AssertThat(SpeechBubbles(world).Select(bubble => bubble.TextLabel.GetParsedText()))
            .ContainsExactly("wait for me at the gate", "on my way");

        await WaitUntil(() => stranger.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForSeconds(0.2);

        var strangerBubble = SpeechBubbles(world)[0];
        var bottomCentre = strangerBubble.GetGlobalTransform()
                           * new Vector2(strangerBubble.Size.X / 2f, strangerBubble.Size.Y);

        AssertThat(strangerBubble.Visible).IsTrue();
        AssertThat(bottomCentre.X).IsEqualApprox(stranger.Nameplate.Position.X, 0.5f);
        AssertThat(bottomCentre.Y).IsLess(stranger.Nameplate.Position.Y);
    }

    [TestCase]
    public async Task A_second_local_message_of_the_same_speaker_replaces_the_text_and_starts_the_grow_again()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world), SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => stranger.IsBodyShown);
        _connection.Publish(new LocalMessageReceivedEvent(StrangerId, "first"));
        await WaitForSeconds(0.3);

        var bubble = SpeechBubbles(world).Single();
        var fullScale = bubble.Scale.X;

        _connection.Publish(new LocalMessageReceivedEvent(StrangerId, "second"));

        AssertThat(SpeechBubbles(world)).ContainsExactly(bubble);
        AssertThat(bubble.TextLabel.GetParsedText()).IsEqual("second");
        AssertThat(bubble.Scale.X).IsLess(fullScale * 0.2f);

        _connection.Publish(new LocalMessageReceivedEvent(StrangerId,
            "Selling 40 Sashimi and 12 Elven Fruit Juice, cheap. I am at the fountain in Argent City near the bank, "
            + "pm me before I go to sea or just come here and trade with me"));
        await WaitForFrames(2);

        AssertThat(bubble.TextLabel.GetLineCount()).IsEqual(3);
        AssertThat(bubble.TextLabel.GetParsedText()).StartsWith("Selling 40 Sashimi").EndsWith("...");
        AssertThat(bubble.TextLabel.Size.X).IsEqual(240f);
    }

    [TestCase]
    public async Task An_emoticon_code_in_a_speech_bubble_shows_as_a_picture_and_counts_in_the_three_lines()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new LocalMessageReceivedEvent(StartPlayerId, "hello #05 #21"));

        var bubble = SpeechBubbles(world).Single();

        AssertThat(bubble.TextLabel.GetParsedText()).IsEqual("hello   #21");

        _connection.Publish(new LocalMessageReceivedEvent(StartPlayerId, string.Concat(Enumerable.Repeat("#05", 60))));

        AssertThat(bubble.TextLabel.GetLineCount()).IsEqual(3);
        AssertThat(bubble.TextLabel.GetParsedText()).EndsWith("...").NotContains("#");
    }

    [TestCase]
    public async Task A_speech_bubble_shows_the_hidden_name_of_its_speaker_for_5_seconds()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with { GuildName = "Sea Wolves" },
            SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => stranger.IsBodyShown);

        AssertThat(stranger.Nameplate.NameLabel.Visible).IsFalse();
        AssertThat(stranger.Nameplate.GuildLine.Visible).IsFalse();

        var start = Stopwatch.GetTimestamp();

        _connection.Publish(new LocalMessageReceivedEvent(StrangerId, "hello"));

        AssertThat(stranger.Nameplate.NameLabel.Visible).IsTrue();
        AssertThat(stranger.Nameplate.GuildLine.Visible).IsFalse();

        await WaitUntil(() => SpeechBubbles(world).Count == 0);

        AssertThat(Stopwatch.GetElapsedTime(start).TotalSeconds).IsGreaterEqual(4.9);
        AssertThat(stranger.Nameplate.NameLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_blocked_speaker_gives_no_chat_message_and_no_speech_bubble_and_the_old_message_stays()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world), SeeType.New, null));
        _connection.Publish(new LocalMessageReceivedEvent(StrangerId, "hi"));
        RightClickChatName(world, StrangerName);
        await WaitForFrames(1);
        await ClickControl(world, world.Hud.PlayerMenu.BlockButton);

        _connection.Publish(new LocalMessageReceivedEvent(StrangerId, "still here"));
        _connection.Publish(new SystemMessageReceivedEvent($"{StrangerName} is online."));

        AssertThat(ChatMessageTexts(world))
            .ContainsExactly($"[Local] {StrangerName}: hi", $"[System] {StrangerName} is online.");
        AssertThat(SpeechBubbles(world).Select(bubble => bubble.TextLabel.GetParsedText())).ContainsExactly("hi");
    }

    private static List<SpeechBubble> SpeechBubbles(WorldScene world)
    {
        return [.. world.SpeechBubbles.GetChildren().OfType<SpeechBubble>()];
    }

    [TestCase]
    public async Task A_map_entry_outside_the_safe_area_writes_the_battle_zone_notice()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        AssertThat(AllSystemMessageTexts(world)).ContainsExactly("Entered Battle Zone");
    }

    [TestCase]
    public async Task System_messages_add_system_lines_that_stay_and_show_no_screen_text()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world), SeeType.New, null));
        _connection.Publish(new LocalMessageReceivedEvent(StrangerId, "hi"));
        _connection.Publish(new SystemMessageReceivedEvent("Obtained Apple x 1"));
        _connection.Publish(new SystemMessageReceivedEvent("The treasure is at 2024, 2779"));

        AssertThat(ChatMessageTexts(world)).ContainsExactly("[Local] Drifter: hi", "[System] Obtained Apple x 1",
            "[System] The treasure is at 2024, 2779");
        AssertThat(world.Hud.ScreenText.Visible).IsFalse();

        ChatTabButton(world, "System").ButtonPressed = true;

        AssertThat(ChatMessageTexts(world)).ContainsExactly("Obtained Apple x 1", "The treasure is at 2024, 2779");

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, SameMapPosition));

        AssertThat(ChatTabButton(world, "System").ButtonPressed).IsTrue();
        AssertThat(ChatMessageTexts(world)).ContainsExactly("Obtained Apple x 1", "The treasure is at 2024, 2779");
    }

    [TestCase]
    public async Task A_screen_notice_adds_a_system_line_and_shows_its_screen_text()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new ScreenNoticeReceivedEvent("Quest slots are all taken."));

        AssertThat(ChatMessageTexts(world)).ContainsExactly("[System] Quest slots are all taken.");
        AssertThat(world.Hud.ScreenText.Text).IsEqual("Quest slots are all taken.");
    }

    [TestCase]
    public async Task A_party_message_has_the_name_from_the_party_and_a_sender_out_of_the_party_adds_nothing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Joined, StrangerName,
            [new PartyMemberMessage(StartPlayerId, PlayerName), new PartyMemberMessage(StrangerId, StrangerName)]));
        _connection.Publish(new PartyMessageReceivedEvent(StrangerId, "meet at the gate"));
        _connection.Publish(new PartyMessageReceivedEvent(StartPlayerId, "on my way"));
        _connection.Publish(new PartyMessageReceivedEvent(UnseenSenderId, "lost"));
        _connection.Publish(new ChatMessageReceivedEvent(ChatChannel.World, "Barracuda", "LF party"));

        AssertThat(ChatMessageTexts(world)).ContainsExactly("[System] Party is created with [Sailor] as the leader",
            "[Party] Drifter: meet at the gate", "[Party] Sailor: on my way", "[World] Barracuda: LF party");
        AssertThat(ChatTabTexts(world)).ContainsExactly("All", "Party", "System");
        AssertThat(SpeechBubbles(world)).IsEmpty();
    }

    [TestCase]
    public async Task When_the_party_ends_while_its_tab_is_selected_the_tab_goes_away_and_all_is_selected()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Joined, StrangerName,
            [new PartyMemberMessage(StartPlayerId, PlayerName), new PartyMemberMessage(StrangerId, StrangerName)]));
        ChatTabButton(world, "Party").ButtonPressed = true;
        _connection.Publish(new SystemMessageReceivedEvent("Obtained Apple x 1"));

        AssertThat(ChatTabButton(world, "System").Icon).IsNotNull();
        AssertThat(ChatTabButton(world, "All").Icon).IsNull();
        AssertThat(world.Hud.ChatPanel.SendChannelButton.Text).IsEqual("Party");

        _connection.Publish(new PartyChangedEvent(PartyChangeKind.Left, PlayerName,
            [new PartyMemberMessage(StrangerId, StrangerName)]));

        AssertThat(ChatTabTexts(world)).ContainsExactly("All", "System");
        AssertThat(ChatTabButton(world, "All").ButtonPressed).IsTrue();
        AssertThat(ChatMessageTexts(world)).ContainsExactly("[System] Party is created with [Sailor] as the leader",
            "[System] Obtained Apple x 1", "[System] Party has been disbanded.");
        AssertThat(world.Hud.ChatPanel.SendChannelButton.Text).IsEqual("Local");
    }

    [TestCase]
    public async Task A_guild_join_of_the_own_character_adds_the_guild_tab_and_a_guild_leave_removes_it()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterGuildChangedEvent(StartPlayerId, 5, "Crew", "Yarr", 2));

        AssertThat(ChatTabTexts(world)).ContainsExactly("All", "Guild", "System");
        AssertThat(world.Player!.State.GuildName).IsEqual("Crew");

        ChatTabButton(world, "Guild").ButtonPressed = true;
        _connection.Publish(new CharacterGuildChangedEvent(StartPlayerId, 0, string.Empty, string.Empty, 0));

        AssertThat(ChatTabTexts(world)).ContainsExactly("All", "System");
        AssertThat(ChatTabButton(world, "All").ButtonPressed).IsTrue();
    }

    [TestCase]
    public async Task A_world_prefix_below_level_10_sends_nothing_keeps_the_text_and_shows_a_toast()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var input = world.Hud.ChatPanel.InputEdit;

        await WaitForFrames(SceneChangeFrames);
        PressKey(world, Key.Enter);
        TypeText(world, "*LF party");
        await WaitForFrames(1);

        AssertThat(world.Hud.ChatPanel.SendChannelButton.Text).IsEqual("World");

        PressKey(world, Key.Enter);

        AssertThat(_connection.Sent.OfType<SendWorldMessageCommand>()).IsEmpty();
        AssertThat(input.Text).IsEqual("*LF party");
        AssertThat(LastSystemMessageText(world)).IsEqual("World chat needs level 10");

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Level = 10 }));
        PressKey(world, Key.Enter);
        PressKey(world, Key.Enter);

        AssertThat(_connection.Sent.OfType<SendWorldMessageCommand>().Select(command => command.Text))
            .ContainsExactly("LF party");
        AssertThat(_connection.Sent.OfType<SendLocalMessageCommand>()).IsEmpty();
        AssertThat(input.Text).IsEmpty();
        AssertThat(world.Hud.ChatPanel.SendChannelButton.Text).IsEqual("Local");
    }

    [TestCase]
    public async Task A_broadcast_opens_the_box_and_a_second_broadcast_opens_a_closed_box()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var box = world.Hud.BroadcastBox;

        _connection.Publish(new BroadcastReceivedEvent("The server restarts at 06:00"));

        AssertThat(box.Visible).IsTrue();
        AssertThat(box.TextLabel.GetParsedText()).IsEqual("The server restarts at 06:00");

        box.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(box.Visible).IsFalse();

        _connection.Publish(new BroadcastReceivedEvent("Dream Island starts in 10 minutes"));

        AssertThat(box.Visible).IsTrue();
        AssertThat(box.TextLabel.GetParsedText()).IsEqual("Dream Island starts in 10 minutes");
        AssertThat(ChatMessageTexts(world)).IsEmpty();

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, SameMapPosition));

        AssertThat(box.Visible).IsTrue();
        AssertThat(box.TextLabel.GetParsedText()).IsEqual("Dream Island starts in 10 minutes");
    }

    [TestCase]
    public async Task A_broadcast_of_one_line_shows_in_a_box_of_45_px_at_y_46()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var box = world.Hud.BroadcastBox;

        _connection.Publish(new BroadcastReceivedEvent("test"));
        await WaitForFrames(2);

        var rect = box.GetGlobalRect();

        AssertThat(rect).IsEqual(new Rect2(rect.Position.X, 46f, 776f, 45f));
        AssertThat(box.TextLabel.GetLineCount()).IsEqual(1);
    }

    [TestCase]
    public async Task An_emoticon_code_in_a_broadcast_and_in_a_scroll_text_shows_as_a_picture()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new BroadcastReceivedEvent("Happy new year #05 #21"));
        _connection.Publish(new ScrollTextReceivedEvent("Happy new year #05 #21", 1));

        AssertThat(world.Hud.BroadcastBox.TextLabel.GetParsedText()).IsEqual("Happy new year   #21");
        AssertThat(world.Hud.ScrollLine.TextLabel.GetParsedText()).IsEqual("Happy new year   #21");
        AssertThat(world.Hud.ScrollLine.TextLabel.Size.X).IsGreater(0f);
    }

    [TestCase]
    public async Task A_popup_notice_opens_the_notice_popup_and_a_second_notice_replaces_its_text()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var popup = world.Hud.NoticePopup;

        _connection.Publish(new PopupNoticeReceivedEvent("Inventory is locked."));

        AssertThat(popup.Visible).IsTrue();
        AssertThat(popup.Frame.Title).IsEqual("Notice");
        AssertThat(popup.MessageLabel.Text).IsEqual("Inventory is locked.");

        _connection.Publish(new PopupNoticeReceivedEvent("Only players lv8 and above can volunteer!"));

        AssertThat(popup.Visible).IsTrue();
        AssertThat(popup.MessageLabel.Text).IsEqual("Only players lv8 and above can volunteer!");
        AssertThat(ChatMessageTexts(world)).IsEmpty();

        popup.OkButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(popup.Visible).IsFalse();
    }

    [TestCase]
    public async Task Enter_closes_an_open_notice_popup_and_gives_no_focus_to_the_chat_input()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await WaitForFrames(SceneChangeFrames);
        _connection.Publish(new PopupNoticeReceivedEvent("Inventory is locked."));
        PressKey(world, Key.Enter);

        AssertThat(world.Hud.NoticePopup.Visible).IsFalse();
        AssertThat(world.Hud.ChatPanel.InputEdit.HasFocus()).IsFalse();

        PressKey(world, Key.Enter);

        AssertThat(world.Hud.ChatPanel.InputEdit.HasFocus()).IsTrue();
    }

    [TestCase]
    public async Task The_zone_banner_moves_to_8_px_below_an_open_broadcast_box()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var hud = world.Hud;

        _connection.Publish(new BroadcastReceivedEvent(string.Join(" ", Enumerable.Repeat("Dear pirates,", 40))));
        await WaitForFrames(2);

        var boxBottom = hud.BroadcastBox.GetGlobalRect().End.Y;

        AssertThat(boxBottom).IsGreater(128f);
        AssertThat(hud.ZoneBanner.Position.Y).IsEqualApprox(boxBottom + 8f, 0.01f);

        hud.BroadcastBox.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(1);

        AssertThat(hud.ZoneBanner.Position.Y).IsEqualApprox(128f, 0.01f);
    }

    private static IEnumerable<string> ChatTabTexts(WorldScene world)
    {
        return world.Hud.ChatPanel.Tabs.GetChildren().OfType<Button>().Where(button => button.Visible)
            .Select(button => button.Text);
    }

    private static Button ChatTabButton(WorldScene world, string text)
    {
        return world.Hud.ChatPanel.Tabs.GetChildren().OfType<Button>().Single(button => button.Text == text);
    }

    private static IEnumerable<string> ChatMessageTexts(WorldScene world)
    {
        return world.Hud.ChatPanel.Messages.GetChildren().OfType<RichTextLabel>()
            .Where(label => label is not ChatMessageLabel { Message: SystemChatMessage message }
                            || !ZoneNotices.Contains(message.Text))
            .Select(label => label.GetParsedText());
    }

    private static List<string> SystemMessageTexts(WorldScene world)
    {
        return [.. AllSystemMessageTexts(world).Where(text => !ZoneNotices.Contains(text))];
    }

    private static List<string> AllSystemMessageTexts(WorldScene world)
    {
        return
        [
            .. world.Hud.ChatPanel.Messages.GetChildren().OfType<ChatMessageLabel>()
                .Select(label => label.Message).OfType<SystemChatMessage>().Select(message => message.Text)
        ];
    }

    private static string? LastSystemMessageText(WorldScene world)
    {
        return SystemMessageTexts(world).LastOrDefault();
    }

    private IEnumerable<SentHotbarSlot> SentHotbarSlots()
    {
        return _connection.Sent.OfType<SetHotbarSlotCommand>()
            .Select(command => new SentHotbarSlot(command.Index, command.Slot));
    }

    private static MapEnteredEvent EnterWithHotbarSlots(IReadOnlyList<BagSkill> skills,
        IReadOnlyDictionary<int, HotbarSlot> slots, BagSync? bag = null)
    {
        var entered = Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId, skills);

        return new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character, bag ?? entered.Bag,
            entered.IsBagLocked, entered.Equipment, entered.Ships, entered.MainCharacterId)
        {
            SkillBag = entered.SkillBag,
            HotbarSlots = Enumerable.Range(0, Hotbar.SlotCount)
                .Select(index => slots.GetValueOrDefault(index, HotbarSlot.Empty)).ToArray(),
        };
    }

    private static SkillRow RowOf(WorldScene world, int skillId)
    {
        return world.Hud.SkillWindow.Rows.GetChildren().OfType<SkillRow>()
            .Single(row => row.Visible && row.Skill.Id == skillId);
    }

    private static void PressKey(WorldScene world, Key key)
    {
        world.GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = true });
    }

    private static void TypeText(WorldScene world, string text)
    {
        foreach (var character in text)
        {
            world.GetViewport().PushInput(new InputEventKey { Unicode = character, Pressed = true });
        }
    }

    private static Vector2 Center(Control control)
    {
        return control.GetGlobalRect().GetCenter();
    }

    private async Task ClickControl(WorldScene world, Control control, MouseButton button = MouseButton.Left)
    {
        var viewport = world.GetViewport();
        var center = Center(control);

        await PushMouseMotion(viewport, center, center, 0);
        viewport.PushInput(MouseButtonAt(center, isPressed: true, button), true);
        viewport.PushInput(MouseButtonAt(center, isPressed: false, button), true);
        await WaitForFrames(1);
    }

    private async Task AltClickControl(WorldScene world, Control control)
    {
        var viewport = world.GetViewport();
        var center = Center(control);

        await PushMouseMotion(viewport, center, center, 0);

        foreach (var isPressed in new[] { true, false })
        {
            var click = MouseButtonAt(center, isPressed);

            click.AltPressed = true;
            viewport.PushInput(click, true);
        }

        await WaitForFrames(1);
    }

    private async Task DragControl(WorldScene world, Control source, Vector2 target)
    {
        var viewport = world.GetViewport();
        var start = Center(source);
        var previous = start;

        await PushMouseMotion(viewport, start, start, 0);
        viewport.PushInput(MouseButtonAt(start, isPressed: true), true);

        for (var step = 1; step <= DragSteps; step++)
        {
            var position = start.Lerp(target, step / (float)DragSteps) + new Vector2(0, step == 1 ? 12 : 0);

            await PushMouseMotion(viewport, previous, position, MouseButtonMask.Left);

            previous = position;
        }

        await PushMouseMotion(viewport, previous, target, MouseButtonMask.Left);
        viewport.PushInput(MouseButtonAt(target, isPressed: false), true);
        await WaitForFrames(1);
    }

    private async Task PushMouseMotion(Viewport viewport, Vector2 from, Vector2 to, MouseButtonMask mask)
    {
        viewport.PushInput(new InputEventMouseMotion
        {
            Position = to, GlobalPosition = to, Relative = to - from, ButtonMask = mask,
        }, true);
        await WaitForFrames(1);
    }

    private static InputEventMouseButton MouseButtonAt(Vector2 position, bool isPressed,
        MouseButton button = MouseButton.Left)
    {
        return new InputEventMouseButton
        {
            Position = position, GlobalPosition = position, ButtonIndex = button, Pressed = isPressed,
            ButtonMask = isPressed ? (MouseButtonMask)(1 << ((int)button - 1)) : 0,
        };
    }

    private static string FirstChanceText(MonsterInfoWindow window)
    {
        return window.LootCells.GetChild(0).GetChild<CheckBox>(1).Text;
    }

    private async Task ClickPlayerWithHeal(WorldScene world)
    {
        var player = world.Player!;

        world.PlayerAttack.UseSkill(HealSkillId);
        await WaitForFrames(SceneChangeFrames);
        await MoveMouse(world, PointAt(world, player));
        world.PlayerController._Process(0);

        AssertThat(world.PlayerController.HighlightedCharacter).IsSame(player);

        ClickMouse(world, PointAt(world, player), isPressed: true);
        ClickMouse(world, PointAt(world, player), isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(HealSkillId);
        AssertThat(cast.TargetId).IsEqual(StartPlayerId);
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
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

    private async Task<Character> AddResource(WorldScene world, uint worldId, int handle, int typeId,
        CharacterControlType controlType, System.Numerics.Vector2? position = null, int hp = ResourceMaxHp,
        CharacterLifeState lifeState = CharacterLifeState.Idle, bool waitsForBody = true)
    {
        var resource = world.Player!.State with
        {
            WorldId = worldId, ControlType = controlType, TypeId = typeId, Name = $"Resource {worldId}",
            Position = position ?? StartPosition + new System.Numerics.Vector2(1.5f, 0f), Handle = handle, OwnerId = 0,
            Hp = hp, MaxHp = ResourceMaxHp, LifeState = lifeState,
        };

        _connection.Publish(new CharacterAppearedEvent(resource, SeeType.New, null));

        var character = world.CharacterRegistry.Find(worldId)!;

        if (waitsForBody)
        {
            await WaitUntil(() => character.IsBodyShown && world.Player!.IsBodyShown);
            await WaitForFrames(SceneChangeFrames);
        }

        return character;
    }

    private static List<int> ListStartedActions(Character character)
    {
        var startedActions = new List<int>();

        character.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin)
            {
                startedActions.Add(action);
            }
        };

        return startedActions;
    }

    private static IEnumerable<GeometryInstance3D> BodyMeshes(Character character)
    {
        return character.GetNode("Body").FindChildren("*", nameof(GeometryInstance3D), owned: false)
            .Cast<GeometryInstance3D>();
    }

    private static IEnumerable<GeometryInstance3D> MountMeshes(Character character)
    {
        return character.GetNodeOrNull($"{MountName}/Body")?.FindChildren("*", nameof(GeometryInstance3D), owned: false)
            .Cast<GeometryInstance3D>() ?? [];
    }

    private static void ClickGround(WorldScene world, System.Numerics.Vector2 mapPoint)
    {
        var screenPoint = PointAtGround(world, mapPoint);

        ClickMouse(world, screenPoint, isPressed: true);
        ClickMouse(world, screenPoint, isPressed: false);
    }

    private static void ClickMouse(WorldScene world, Vector2 position, bool isPressed, bool isAltPressed = false,
        bool isShiftPressed = false, bool isCtrlPressed = false)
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
            AltPressed = isAltPressed, ShiftPressed = isShiftPressed, CtrlPressed = isCtrlPressed
        });
    }

    private static void PressRestKey(WorldScene world)
    {
        world.GetViewport().PushInput(new InputEventAction { Action = RestAction, Pressed = true });
    }

    [TestCase]
    public async Task A_click_on_the_ship_portrait_asks_for_the_ship_info_and_the_reply_opens_the_ship_info_window()

    {
        var world = await EnterWorld(EnterOnShipWithCargo());

        world.Hud.ShipFrame.EmitSignal(ShipFrame.SignalName.InfoRequested);

        AssertThat(_connection.Sent.OfType<RequestShipInfoCommand>().Count()).IsEqual(1);
        AssertThat(world.Hud.IsShipInfoOpen).IsFalse();

        _connection.Publish(new ShipInfoReceivedEvent(BuildShipInfo(StartShipId)));

        AssertThat(world.Hud.IsShipInfoOpen).IsTrue();
        AssertThat(world.Hud.ShipInfoWindow.Title).IsEqual(ShipName);
        AssertThat(world.Hud.ShipInfoWindow.CargoCount.Text).IsEqual($"1 / {CargoCapacity}");
    }

    [TestCase]

    public async Task A_second_click_on_the_ship_portrait_closes_the_ship_info_window_with_no_request()

    {
        var world = await EnterWorld(EnterOnShipWithCargo());

        world.Hud.ShipFrame.EmitSignal(ShipFrame.SignalName.InfoRequested);
        _connection.Publish(new ShipInfoReceivedEvent(BuildShipInfo(StartShipId)));
        world.Hud.ShipFrame.EmitSignal(ShipFrame.SignalName.InfoRequested);

        AssertThat(world.Hud.IsShipInfoOpen).IsFalse();
        AssertThat(_connection.Sent.OfType<RequestShipInfoCommand>().Count()).IsEqual(1);
    }

    [TestCase]

    public async Task A_ship_info_of_another_ship_does_not_open_the_ship_info_window()

    {
        var world = await EnterWorld(EnterOnShipWithCargo());

        _connection.Publish(new ShipInfoReceivedEvent(BuildShipInfo(OtherMapShipId)));

        AssertThat(world.Hud.IsShipInfoOpen).IsFalse();
    }

    [TestCase]

    public async Task A_change_of_the_main_character_closes_the_ship_info_window()

    {
        var world = await EnterWorld(EnterOnShipWithCargo());

        world.Hud.ShipFrame.EmitSignal(ShipFrame.SignalName.InfoRequested);
        _connection.Publish(new ShipInfoReceivedEvent(BuildShipInfo(StartShipId)));

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, SameMapPosition));

        AssertThat(world.Hud.IsShipInfoOpen).IsFalse();
    }

    [TestCase]

    public async Task A_bag_change_of_the_ship_updates_the_cargo_of_the_open_ship_info_window()

    {
        var world = await EnterWorld(EnterOnShipWithCargo());

        world.Hud.ShipFrame.EmitSignal(ShipFrame.SignalName.InfoRequested);
        _connection.Publish(new ShipInfoReceivedEvent(BuildShipInfo(StartShipId)));
        _connection.Publish(new BagChangedEvent(StartShipId, new BagSync(null, [new BagSlot(2, BuildRum(3))])));

        AssertThat(world.Hud.ShipInfoWindow.CargoCount.Text).IsEqual($"2 / {CargoCapacity}");
    }

    [TestCase]

    public async Task A_bag_capacity_change_shows_the_new_capacity_in_the_bag_count()

    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new BagCapacityChangedEvent(StartPlayerId, 28));

        AssertThat(world.Hud.InventoryWindow.BagCount.Text).EndsWith("/ 28");
    }

    [TestCase]

    public async Task A_cargo_move_is_sent_for_the_ship()

    {
        var world = await EnterWorld(EnterOnShipWithCargo());

        world.Hud.EmitSignal(HudScreen.SignalName.CargoItemMoveRequested, 0, 3);

        var move = _connection.Sent.OfType<MoveBagItemCommand>().Single();

        AssertThat(move.WorldId).IsEqual(StartShipId);
        AssertThat(move.SourceSlot).IsEqual(0);
        AssertThat(move.DestinationSlot).IsEqual(3);
        AssertThat(move.Count).IsEqual(5);
    }

    [TestCase]
    public async Task The_skill_bag_takes_the_skill_bag_changes_of_the_player_only_and_empties_at_a_character_change()
    {
        var entered = Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(BareHandSkillId, 1), BagSkillAt(SlashSkillId, 2)]);
        var world = await EnterWorld(entered);

        _connection.Publish(new SkillBagChangedEvent(StartPlayerId, SkillBagSyncType.Modify, SlashSkillId,
            [BagSkillAt(SlashSkillId, 3)]));
        _connection.Publish(new SkillBagChangedEvent(StartShipId, SkillBagSyncType.Modify, BareHandSkillId,
            [BagSkillAt(BareHandSkillId, 9)]));

        AssertThat(world.SkillBag.Skills).ContainsExactly(BagSkillAt(BareHandSkillId, 1), BagSkillAt(SlashSkillId, 3));
        AssertThat(world.PlayerAttack.DefaultSkillId).IsEqual(SlashSkillId);

        world.GameMenu.EmitSignal(GameMenu.SignalName.SwitchCharacterConfirmed);

        AssertThat(world.SkillBag.Skills).IsEmpty();
    }

    [TestCase]
    public async Task A_character_change_with_an_armed_skill_cancels_it_and_releases_the_skill_pointer()
    {
        var world = await EnterWithArmedSkill();

        world.GameMenu.EmitSignal(GameMenu.SignalName.SwitchCharacterConfirmed);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(_cursorService.IsHolding).IsFalse();
    }

    [TestCase]
    public async Task A_log_out_with_an_armed_skill_releases_the_skill_pointer()
    {
        var world = await EnterWithArmedSkill();

        world.GameMenu.EmitSignal(GameMenu.SignalName.LogOutConfirmed);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_cursorService.IsHolding).IsFalse();
    }

    [TestCase]
    public async Task Entering_a_map_that_shows_area_names_plays_the_music_of_the_area()
    {
        await EnterWorldWithAudio(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, ArgentCityPosition));
        await WaitUntil(() => _audio!.MusicTrack != null);

        AssertThat(_audio!.MusicTrack).IsEqual(ArgentCityTrack);
        AssertThat(_audio!.MusicFade).IsEqual(MusicFade.FadingIn);
    }

    [TestCase]
    public async Task A_walk_into_a_different_area_fades_to_the_music_of_that_area()
    {
        var world = await EnterWorldWithAudio(
            EnterOnFoot(StartMapName, StartPlayerId, StartShipId, ArgentCityPosition));
        await WaitUntil(() => _audio!.MusicTrack == ArgentCityTrack);

        await SwitchMap(world, EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        await WaitUntil(() => _audio!.RequestedMusicTrack == BelmontPlainsTrack);

        AssertThat(_audio!.RequestedMusicTrack).IsEqual(BelmontPlainsTrack);
        AssertThat(_audio!.MusicTrack).IsEqual(ArgentCityTrack);
        AssertThat(_audio!.MusicFade).IsEqual(MusicFade.FadingOut);

        await WaitUntil(() => _audio!.MusicTrack == BelmontPlainsTrack);

        AssertThat(_audio!.MusicTrack).IsEqual(BelmontPlainsTrack);
        AssertThat(_audio!.MusicFade).IsEqual(MusicFade.FadingIn);
    }

    [TestCase]
    public async Task An_area_with_no_music_fades_the_music_to_silence()
    {
        var world = await EnterWorldWithAudio(
            EnterOnFoot(StartMapName, StartPlayerId, StartShipId, ArgentCityPosition));
        await WaitUntil(() => _audio!.MusicTrack == ArgentCityTrack);

        await SwitchMap(world, EnterOnFoot(NoMusicMapName, StartPlayerId, StartShipId, XmasVillagePosition));
        await WaitUntil(() => _audio!.RequestedMusicTrack == null);

        AssertThat(_audio!.RequestedMusicTrack).IsNull();
        AssertThat(_audio!.MusicFade).IsEqual(MusicFade.FadingOut);

        await WaitUntil(() => _audio!.MusicTrack == null);

        AssertThat(_audio!.MusicTrack).IsNull();
    }

    [TestCase]
    public async Task An_area_change_on_a_map_that_shows_no_area_names_keeps_the_track()
    {
        var world = await EnterWorldWithAudio(
            EnterOnFoot(StartMapName, StartPlayerId, StartShipId, ArgentCityPosition));
        await WaitUntil(() => _audio!.MusicTrack == ArgentCityTrack);

        await SwitchMap(world, EnterOnFoot(NoAreaNamesMapName, StartPlayerId, StartShipId, DarkSwampPosition));
        await WaitForFrames(HoverFrames);

        AssertThat(_audio!.RequestedMusicTrack).IsEqual(ArgentCityTrack);
        AssertThat(_audio!.MusicTrack).IsEqual(ArgentCityTrack);
        AssertThat(_audio!.MusicFade).IsNotEqual(MusicFade.FadingOut);
    }

    [TestCase]
    public async Task At_sea_the_last_track_continues()
    {
        var world = await EnterWorldWithAudio(
            EnterOnFoot(StartMapName, StartPlayerId, StartShipId, ArgentCityPosition));
        await WaitUntil(() => _audio!.MusicTrack == ArgentCityTrack);

        await SwitchMap(world, EnterOnShip(StartMapName, StartPlayerId, StartShipId, StartPosition));
        await WaitForFrames(HoverFrames);

        AssertThat(_audio!.RequestedMusicTrack).IsEqual(ArgentCityTrack);
        AssertThat(_audio!.MusicTrack).IsEqual(ArgentCityTrack);
        AssertThat(_audio!.MusicFade).IsNotEqual(MusicFade.FadingOut);
    }

    [TestCase]
    public async Task A_character_change_stops_the_music_at_once_and_character_select_plays_track_1()
    {
        var world = await EnterWorldWithAudio(
            EnterOnFoot(StartMapName, StartPlayerId, StartShipId, ArgentCityPosition));
        await WaitUntil(() => _audio!.MusicTrack == ArgentCityTrack);

        world.GameMenu.EmitSignal(GameMenu.SignalName.SwitchCharacterConfirmed);

        AssertThat(_audio!.MusicTrack).IsNull();
        AssertThat(_audio!.RequestedMusicTrack).IsNull();
        AssertThat(_audio!.MusicFade).IsEqual(MusicFade.None);

        _connection.Publish(new PlayEndedEvent([], 3));
        await WaitUntil(() => _tree.CurrentScene is CharacterSelectScene);

        AssertThat(_audio!.MusicTrack).IsEqual(AudioSystem.LoginTrack);
        AssertThat(_audio!.MusicFade).IsEqual(MusicFade.FadingIn);
    }

    [TestCase]
    public async Task A_log_out_stops_the_music_at_once_and_the_login_screen_plays_track_1()
    {
        var world = await EnterWorldWithAudio(
            EnterOnFoot(StartMapName, StartPlayerId, StartShipId, ArgentCityPosition));
        await WaitUntil(() => _audio!.MusicTrack == ArgentCityTrack);

        world.GameMenu.EmitSignal(GameMenu.SignalName.LogOutConfirmed);

        AssertThat(_audio!.MusicTrack).IsNull();
        AssertThat(_audio!.RequestedMusicTrack).IsNull();
        AssertThat(_audio!.MusicFade).IsEqual(MusicFade.None);

        await WaitUntil(() => _tree.CurrentScene is MainMenuScene);

        AssertThat(_audio!.MusicTrack).IsEqual(AudioSystem.LoginTrack);
        AssertThat(_audio!.MusicFade).IsEqual(MusicFade.FadingIn);
    }

    [TestCase]
    public async Task A_lost_connection_with_an_armed_skill_releases_the_skill_pointer()
    {
        await EnterWithArmedSkill();

        _router.LeaveServer("The connection was lost.");
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_cursorService.IsHolding).IsFalse();
    }

    [TestCase]
    public async Task The_skill_window_key_opens_the_skill_window_and_a_click_on_the_upgrade_button_sends_one_upgrade()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(TempestBladeSkillId, 3)]));

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.PointReassign,
            new ChangedAttributes { SkillPoints = 2 }));
        world.GetViewport().PushInput(new InputEventAction { Action = SkillWindowAction, Pressed = true });

        AssertThat(world.Hud.IsSkillWindowOpen).IsTrue();

        var row = world.Hud.SkillWindow.Rows.GetChildren().OfType<SkillRow>().Single(shown => shown.Visible);

        AssertThat(row.LevelLabel.Text).IsEqual("LV 3 · SP 0");

        row.UpgradeButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_connection.Sent.OfType<UpgradeSkillCommand>().Select(command => command.SkillId))
            .ContainsExactly(TempestBladeSkillId);
        AssertThat(row.UpgradeButton.Visible).IsTrue();

        _connection.Publish(new SkillBagChangedEvent(StartPlayerId, SkillBagSyncType.Modify, BareHandSkillId,
            [BagSkillAt(TempestBladeSkillId, 4)]));

        AssertThat(row.LevelLabel.Text).IsEqual("LV 4 · SP 0");

        world.GetViewport().PushInput(new InputEventAction { Action = SkillWindowAction, Pressed = true });

        AssertThat(world.Hud.IsSkillWindowOpen).IsFalse();
    }

    [TestCase]
    public async Task The_character_info_key_opens_the_character_info_window_that_shows_each_attribute_sync_and_closes_with_all_windows()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId));

        world.GetViewport().PushInput(new InputEventAction { Action = CharacterInfoAction, Pressed = true });

        AssertThat(world.Hud.IsCharacterInfoOpen).IsTrue();

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.PointReassign,
            new ChangedAttributes
            {
                StatPoints = 4,
                Stats = new Dictionary<CharacterStat, int> { [CharacterStat.Strength] = 12 },
                BaseStats = new Dictionary<CharacterStat, int> { [CharacterStat.Strength] = 10 },
            }));

        AssertThat(world.Hud.CharacterInfoWindow.StatPointsValue.Text).IsEqual("4");
        AssertThat(((Label)world.Hud.CharacterInfoWindow.BaseStats.GetChild(0).GetChild(2)).Text).IsEqual("+2");

        world.GetViewport().PushInput(new InputEventAction { Action = CharacterInfoAction, Pressed = true });

        AssertThat(world.Hud.IsCharacterInfoOpen).IsFalse();

        world.GetViewport().PushInput(new InputEventAction { Action = CharacterInfoAction, Pressed = true });
        world.Hud.CloseWindows();

        AssertThat(world.Hud.IsCharacterInfoOpen).IsFalse();
    }

    [TestCase]
    public async Task A_click_on_the_spend_point_button_of_a_base_stat_sends_one_point_to_that_stat()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId));

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.PointReassign,
            new ChangedAttributes { StatPoints = 1 }));
        world.GetViewport().PushInput(new InputEventAction { Action = CharacterInfoAction, Pressed = true });

        var agilityButton = world.Hud.CharacterInfoWindow.BaseStats.GetChild(1).GetChild(4).GetChild<Button>(0);

        AssertThat(agilityButton.Visible).IsTrue();

        agilityButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_connection.Sent.OfType<SpendStatPointCommand>().Select(command => command.Stat))
            .ContainsExactly(CharacterStat.Agility);
    }

    [TestCase]
    public async Task The_cooldown_starts_again_at_the_server_answer_so_it_does_not_end_before_the_server_cooldown()
    {
        var world = await EnterNearBandit();
        var bandit = world.CharacterRegistry.Find(BanditId)!;

        await CastBreakArmorOn(world, bandit);
        await WaitUntil(() => world.SkillBag.CooldownClock.IsRunning(BreakArmorSkillId, DateTime.UtcNow));

        var wait = Stopwatch.StartNew();

        await WaitUntil(() => wait.Elapsed > TimeSpan.FromSeconds(ServerAnswerDelay));

        var answeredAt = DateTime.UtcNow;

        AnswerBreakArmor();

        AssertThat(world.SkillBag.CooldownClock.IsRunning(BreakArmorSkillId,
            answeredAt + TimeSpan.FromSeconds(BreakArmorCooldown - ClockTolerance))).IsTrue();
    }

    [TestCase]
    public async Task A_click_that_stops_a_cast_before_the_server_answer_stops_the_cooldown_until_a_late_answer()
    {
        var world = await EnterNearBandit();
        var bandit = world.CharacterRegistry.Find(BanditId)!;

        await CastBreakArmorOn(world, bandit);
        await WaitUntil(() => world.SkillBag.CooldownClock.IsRunning(BreakArmorSkillId, DateTime.UtcNow));

        ClickGround(world, LandPosition + new System.Numerics.Vector2(-4f, 0f));

        AssertThat(world.SkillBag.CooldownClock.IsRunning(BreakArmorSkillId, DateTime.UtcNow)).IsFalse();

        AnswerBreakArmor();

        AssertThat(world.SkillBag.CooldownClock.IsRunning(BreakArmorSkillId, DateTime.UtcNow)).IsTrue();
    }

    [TestCase]
    public async Task A_ground_click_during_a_cast_walks_to_the_click_after_the_server_answer()
    {
        var world = await EnterNearBandit();
        var bandit = world.CharacterRegistry.Find(BanditId)!;
        var clickPoint = LandPosition + new System.Numerics.Vector2(-4f, 0f);

        await CastBreakArmorOn(world, bandit);
        ClickGround(world, clickPoint);
        AnswerBreakArmor();
        await WaitForFrames(SceneChangeFrames);

        var moveEnd = _connection.Sent.OfType<MoveCommand>().Single().Path[^1];

        AssertThat(System.Numerics.Vector2.Distance(moveEnd, clickPoint))
            .IsLess(System.Numerics.Vector2.Distance(moveEnd, LandPosition));
    }

    [TestCase]
    public async Task A_stop_that_the_server_ends_with_a_cancel_in_range_and_no_fight_sends_the_click_move_at_once()
    {
        var world = await EnterNearBandit();
        var bandit = world.CharacterRegistry.Find(BanditId)!;
        var clickPoint = LandPosition + new System.Numerics.Vector2(-4f, 0f);

        await CastBreakArmorOn(world, bandit);
        ClickGround(world, clickPoint);

        AssertThat(_connection.Sent.OfType<StopMoveCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();

        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [LandPosition, LandPosition],
            MoveStates.Cancel | MoveStates.InRange, null));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(1);
    }

    private async Task<WorldScene> EnterNearBandit()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1) with { Cooldown = BreakArmorCooldown }]));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        return world;
    }

    private async Task CastBreakArmorOn(WorldScene world, Character target)
    {
        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);
        ClickMouse(world, PointAt(world, target), isPressed: true);
        ClickMouse(world, PointAt(world, target), isPressed: false);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>().Last().SkillId).IsEqual(BreakArmorSkillId);
    }

    private void AnswerBreakArmor()
    {
        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [LandPosition, LandPosition], MoveStates.InRange,
            null));
        _connection.Publish(new CharacterCastEvent(StartPlayerId, CastFightId, BreakArmorSkillId,
            TimeSpan.FromSeconds(BreakArmorCooldown), BanditId, null, FightStates.Stop, new ChangedAttributes(), []));
    }

    [TestCase]
    public async Task A_cast_that_the_server_starts_starts_the_cooldown_also_when_a_click_ends_the_walk_before_the_swing()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1) with { Cooldown = BreakArmorCooldown }]));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(14f, 0f));

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);
        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);
        await WaitForFrames(SceneChangeFrames);
        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [LandPosition, LandPosition], MoveStates.InRange,
            null));
        _connection.Publish(new CharacterCastEvent(StartPlayerId, CastFightId, BreakArmorSkillId,
            TimeSpan.FromSeconds(BreakArmorCooldown), BanditId, null, FightStates.Stop, new ChangedAttributes(), []));
        ClickGround(world, LandPosition + new System.Numerics.Vector2(-4f, 0f));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(1);
        AssertThat(world.SkillBag.CooldownClock.IsRunning(BreakArmorSkillId, DateTime.UtcNow)).IsTrue();
    }

    [TestCase]
    public async Task A_skill_armed_from_the_window_during_an_attack_casts_on_the_click_and_the_attack_goes_on()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1) with { Cooldown = BreakArmorCooldown }]));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var poses = new List<PoseEvent>();

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.Player!.AnimationEvent += (action, name) => poses.Add(new PoseEvent(action, name, AnimationClock.Now));
        world.PlayerController.RepeatWindow = LongRepeatWindow;

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);
        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [StartPosition, StartPosition], MoveStates.InRange,
            null));
        _connection.Publish(new CharacterCastEvent(StartPlayerId, FightId, BareHandSkillId, AttackTime, BanditId, null,
            FightStates.None, new ChangedAttributes(), []));

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(world.PlayerAttack.Target).IsSame(bandit);

        await MoveMouse(world, PointAt(world, bandit));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Skill);
        AssertThat(world.PlayerController.HighlightedCharacter).IsSame(bandit);

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(_connection.Sent.OfType<StopMoveCommand>()).HasSize(1);

        _connection.Publish(new CharacterCastEvent(StartPlayerId, FightId, BareHandSkillId, AttackTime, BanditId, null,
            FightStates.Cancel, new ChangedAttributes(), []));

        var cast = _connection.Sent.OfType<CastSkillCommand>().Last();

        AssertThat(cast.SkillId).IsEqual(BreakArmorSkillId);
        AssertThat(cast.TargetId).IsEqual(BanditId);
        AssertThat(cast.TargetHandle).IsEqual(BanditHandle);

        await WaitUntil(() => poses.Any(pose => pose.Action == BreakArmorAction && pose.Name == AnimationEvent.Begin));

        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [StartPosition, StartPosition], MoveStates.InRange,
            null));
        _connection.Publish(new CharacterCastEvent(StartPlayerId, CastFightId, BreakArmorSkillId,
            TimeSpan.FromSeconds(BreakArmorCooldown), BanditId, null, FightStates.Stop, new ChangedAttributes(), []));

        await WaitUntil(() => _connection.Sent.OfType<CastSkillCommand>().Count() >= 3);

        var attack = _connection.Sent.OfType<CastSkillCommand>().Last();
        var swing = poses.Where(pose => pose.Action == BreakArmorAction).ToList();

        AssertThat(attack.SkillId).IsEqual(BareHandSkillId);
        AssertThat(attack.TargetId).IsEqual(BanditId);
        AssertThat(world.PlayerAttack.Target).IsSame(bandit);
        AssertThat(swing.Count(pose => pose.Name == AnimationEvent.Begin)).IsEqual(1);
        AssertThat(swing.Last(pose => pose.Name == AnimationEvent.End).Seconds - swing[0].Seconds)
            .IsLess(BreakArmorCooldown / 2);
    }

    [TestCase]
    public async Task A_self_skill_casts_at_once_and_a_short_right_click_or_esc_cancels_an_armed_skill()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
        [
            BagSkillAt(WillOfSteelSkillId, 1), BagSkillAt(TigerRoarSkillId, 1), BagSkillAt(TempestSlashSkillId, 1),
            BagSkillAt(BreakArmorSkillId, 1),
        ]));
        var stranger = world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId,
            Position = LandPosition + new System.Numerics.Vector2(1.5f, 0f),
        };

        _connection.Publish(new CharacterAppearedEvent(stranger, SeeType.New, null));

        var strangerCharacter = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => strangerCharacter.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleSkillWindow(world);
        DoubleClickRow(world, WillOfSteelSkillId);

        var selfCast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(selfCast.SkillId).IsEqual(WillOfSteelSkillId);
        AssertThat(selfCast.TargetId).IsEqual(StartPlayerId);
        AssertThat(selfCast.TargetHandle).IsEqual(world.Player.State.Handle);
        AssertThat(selfCast.Path).ContainsExactly(LandPosition, LandPosition);

        EndCast(WillOfSteelSkillId, LandPosition);
        DoubleClickRow(world, TigerRoarSkillId);

        var groundCast = _connection.Sent.OfType<CastSkillOnGroundCommand>().Single();

        AssertThat(groundCast.SkillId).IsEqual(TigerRoarSkillId);
        AssertThat(groundCast.GroundPoint).IsEqual(LandPosition);
        AssertThat(groundCast.Path).ContainsExactly(LandPosition, LandPosition);

        EndCast(TigerRoarSkillId, LandPosition);
        DoubleClickRow(world, TempestSlashSkillId);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();

        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<CastSkillOnGroundCommand>()).HasSize(1);

        await MoveMouse(world, PointAt(world, strangerCharacter));
        world.PlayerController._Process(0);

        AssertThat(world.PlayerController.HighlightedCharacter).IsNull();

        ClickMouse(world, PointAt(world, strangerCharacter), isPressed: true);
        ClickMouse(world, PointAt(world, strangerCharacter), isPressed: false);

        AssertThat(world.PlayerController.MoveTargetMarker.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<MoveCommand>().Single().Path[0]).IsEqual(LandPosition);
        AssertThat(world.Player.Motion.IsMoving).IsTrue();
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);

        ClickRightMouse(world, isPressed: true);
        ClickRightMouse(world, isPressed: false);
        world.PlayerController._Process(0);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(_cursorService.Resolve(null, false)).IsNotEqual(CursorKey.Skill);

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        world.GetViewport().PushInput(new InputEventAction { Action = CancelAction, Pressed = true });

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(world.Hud.IsSkillWindowOpen).IsTrue();

        world.GetViewport().PushInput(new InputEventAction { Action = CancelAction, Pressed = true });

        AssertThat(world.Hud.IsSkillWindowOpen).IsFalse();
    }

    [TestCase]
    public async Task Read_from_the_hotbar_or_the_skill_window_sends_no_skill_and_shows_the_fallback()
    {
        var world = await EnterWorld(EnterWithHotbarSlots(
            [BagSkillAt(SetStallSkillId, 1), BagSkillAt(ReadSkillId, 1), BagSkillAt(BreakArmorSkillId, 1)],
            new Dictionary<int, HotbarSlot>
            {
                [0] = new HotbarSlot(HotbarSlotType.LifeSkill, SetStallSkillId),
                [1] = new HotbarSlot(HotbarSlotType.LifeSkill, ReadSkillId),
            }));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.PlayerAttack.UseSkill(BreakArmorSkillId);
        PressKey(world, Key.F2);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();

        await ClickControl(world, world.Hud.HotbarView.MainSlots[1]);
        ToggleSkillWindow(world);
        world.Hud.SkillWindow.LifeTab.ButtonPressed = true;
        world.Hud.SkillWindow.LifeTab.EmitSignal(BaseButton.SignalName.Pressed);
        DoubleClickRow(world, ReadSkillId);

        AssertThat(SystemMessageTexts(world)).ContainsExactly(NotAvailableText, NotAvailableText, NotAvailableText);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<CastSkillOnGroundCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(world.Hud.HotbarView.MainSlots[0].CooldownFill.Visible).IsFalse();
        AssertThat(world.Hud.HotbarView.MainSlots[1].CooldownFill.Visible).IsFalse();
    }

    [TestCase]
    public async Task Set_stall_above_the_job_maximum_shows_no_message_and_sends_nothing()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(SetStallSkillId, AboveSetStallJobMaximum)]));

        await WaitUntil(() => world.Player!.IsBodyShown);

        world.PlayerAttack.UseSkill(SetStallSkillId);

        AssertThat(SystemMessageTexts(world)).IsEmpty();
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<CastSkillOnGroundCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(world.PlayerAttack.Target).IsNull();
    }

    [TestCase]
    public async Task Set_stall_that_fails_a_cast_check_shows_only_the_cast_check_message()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(SetStallSkillId, 1) with { SpCost = AbovePlayerSp }]));

        await WaitUntil(() => world.Player!.IsBodyShown);

        world.PlayerAttack.UseSkill(SetStallSkillId);

        AssertThat(SystemMessageTexts(world)).ContainsExactly("Insufficient SP to cast [Set Stall]");
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<CastSkillOnGroundCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task Set_stall_opens_the_setup_window_with_six_slots_for_each_level_at_the_left_of_the_bag()
    {
        var world = await EnterWorld(EnterWithStallSkill(2));

        await WaitUntil(() => world.Player!.IsBodyShown);

        world.PlayerAttack.UseSkill(SetStallSkillId);
        await WaitForFrames(1);

        var window = world.Hud.StallSetupWindow;

        AssertThat(window.Visible).IsTrue();
        AssertThat(world.Hud.InventoryWindow.Visible).IsTrue();
        AssertThat(StallSlots(window.SlotGrid).Count(slot => slot.Visible)).IsEqual(12);
        AssertThat(window.Position.X + window.Size.X).IsLessEqual(world.Hud.InventoryWindow.Position.X);
        AssertThat(window.SetUpButton.Disabled).IsTrue();
        AssertThat(SystemMessageTexts(world)).IsEmpty();
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_stall_setup_sends_the_name_and_the_items_and_the_start_opens_the_stall_until_close_stall()
    {
        var world = await EnterWorld(EnterWithStallSkill(1, new BagSlot(5, BuildStack(AppleItemId, 20))));

        await WaitUntil(() => world.Player!.IsBodyShown);

        world.PlayerAttack.UseSkill(SetStallSkillId);

        var window = world.Hud.StallSetupWindow;

        window.EmitSignal(StallSetupWindow.SignalName.ItemPutRequested, 0, 5, 5, 120L);
        await WaitForFrames(1);

        AssertThat(StallSlots(window.SlotGrid)[0].PriceLabel.Text).IsEqual("120");
        AssertThat(StallSlots(window.SlotGrid)[0].Cell.Count.Text).IsEqual("5");

        TypeStallName(window, "GM goods");
        await ClickControl(world, window.SetUpButton);

        AssertThat(window.MessagePopup.Visible).IsTrue();
        AssertThat(window.MessagePopup.MessageLabel.Text).IsEqual("Illegal Stall name. Please input again");
        AssertThat(_connection.Sent.OfType<SetUpStallCommand>()).IsEmpty();

        window.MessagePopup.Hide();
        TypeStallName(window, "Fresh fruit");
        await ClickControl(world, window.SetUpButton);

        var setup = _connection.Sent.OfType<SetUpStallCommand>().Single();

        AssertThat(setup.Name).IsEqual("Fresh fruit");
        AssertThat(setup.Items).ContainsExactly(new SetUpStallItem(0, 5, 5, 120));

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(SetStallStateId, 1));
        _connection.Publish(new StallOpenedEvent(StartPlayerId));
        await WaitForFrames(1);

        AssertThat(window.Note).IsEqual("Open");
        AssertThat(window.SetUpButton.Visible).IsFalse();
        AssertThat(window.CloseStallButton.Visible).IsTrue();
        AssertThat(window.NameEdit.Editable).IsFalse();
        AssertThat(world.Player!.StallStand.ModelPath).IsEqual("models/item/baitan1.glb");

        _connection.Publish(new StallItemSoldEvent(StartPlayerId, 0, 2));
        await WaitForFrames(1);

        AssertThat(StallSlots(window.SlotGrid)[0].Cell.Count.Text).IsEqual("3");

        await ClickControl(world, window.CloseStallButton);

        AssertThat(_connection.Sent.OfType<CloseStallCommand>()).HasSize(1);
        AssertThat(window.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_offline_mode_button_of_an_open_stall_asks_first_then_sends_and_shows_the_close_progress()
    {
        var world = await OpenStallForOfflineMode();
        var window = world.Hud.StallSetupWindow;

        await ClickControl(world, window.OfflineModeButton);

        AssertThat(window.ConfirmPopup.Visible).IsTrue();
        AssertThat(window.ConfirmPopup.MessageLabel.Text).Contains("The connection to the server closes");

        window.ConfirmPopup.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(1);

        AssertThat(_connection.Sent.OfType<StartOfflineModeCommand>()).IsEmpty();
        AssertThat(window.OfflinePopup.Visible).IsFalse();

        await ClickControl(world, window.OfflineModeButton);
        window.ConfirmPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(1);

        AssertThat(_connection.Sent.OfType<StartOfflineModeCommand>()).HasSize(1);
        AssertThat(window.OfflinePopup.Visible).IsTrue();
        AssertThat(window.OfflinePopup.MessageLabel.Text).IsEqual("The server is starting offline mode.");
        AssertThat(window.OfflinePopup.ProgressLine.Indeterminate).IsTrue();
        AssertThat(window.OfflinePopup.OkButton.Visible).IsFalse();

        _connection.Publish(new OfflineModeStartedEvent());
        await WaitForFrames(3);

        AssertThat(window.OfflinePopup.MessageLabel.Text)
            .IsEqual("Offline mode is on. The connection to the server closes in a few seconds.");
        AssertThat(window.OfflinePopup.ProgressLine.Indeterminate).IsFalse();
        AssertThat(window.OfflinePopup.ProgressLine.Value).IsGreater(0);
        AssertThat(window.OfflinePopup.OkButton.Visible).IsFalse();
    }

    [TestCase]
    public async Task An_offline_mode_with_no_answer_tells_that_the_stall_stays_open()
    {
        var world = await OpenStallForOfflineMode();
        var window = world.Hud.StallSetupWindow;

        window.OfflinePopup.AnswerSeconds = 0.05;
        await ClickControl(world, window.OfflineModeButton);
        window.ConfirmPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => window.OfflinePopup.OkButton.Visible);

        AssertThat(window.OfflinePopup.MessageLabel.Text)
            .IsEqual("The server did not start offline mode. Your stall stays open.");
        AssertThat(window.OfflinePopup.ProgressLine.Visible).IsFalse();

        window.OfflinePopup.OkButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => !window.OfflinePopup.Visible);

        AssertThat(window.Visible).IsTrue();
    }

    [TestCase]
    public async Task The_set_stall_state_blocks_the_rest_key_npc_talk_and_the_change_of_character()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        _connection.Publish(new CharacterAppearedEvent(world.Player!.State with
        {
            WorldId = NpcId, ControlType = CharacterControlType.Npc, Name = "Trader", OwnerId = 0,
            Position = StartPosition + new System.Numerics.Vector2(-1.5f, 0f),
        }, SeeType.New, null));
        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(SetStallStateId, 2));
        await WaitForFrames(1);

        PressRestKey(world);
        world.PlayerController.EmitSignal(PlayerController.SignalName.NpcClicked, NpcId);
        world.GameMenu.EmitSignal(GameMenu.SignalName.SwitchCharacterConfirmed);

        AssertThat(_connection.Sent.OfType<RestCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<OpenNpcDialogCommand>()).IsEmpty();
        AssertThat(_connection.Sent.OfType<EndPlayCommand>()).IsEmpty();
        AssertThat(world.Hud.ScreenText.Text).IsEqual("Please close your stall before switching characters.");
    }

    [TestCase]
    public async Task A_seller_shows_the_stall_model_and_the_stall_sign_and_the_sign_key_hides_both()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var seller = await AddSeller(world, StartPosition + new System.Numerics.Vector2(2f, 0f), 3);

        AssertThat(seller.StallStand.ModelPath).IsEqual("models/item/baitan3.glb");
        AssertThat(seller.Nameplate.HasStallSign).IsTrue();
        AssertThat(seller.Nameplate.StallSignLabel.Text).IsEqual("Fresh fruit");
        AssertThat(seller.Nameplate.StallSignLabel.ThemeTypeVariation).IsEqual(StallSignStyle.HighestLevelName);

        _connection.Publish(new StallNameChangedEvent(StrangerId, "Blades"));
        PressStallSignsKey(world);

        AssertThat(seller.Nameplate.StallSignLabel.Text).IsEqual("Blades");
        AssertThat(seller.Nameplate.HasStallSign).IsFalse();
        AssertThat(seller.StallStand.ModelPath).IsNull();
        AssertThat(SystemMessageTexts(world)).ContainsExactly("Stall signs are hidden");

        PressStallSignsKey(world);

        AssertThat(seller.Nameplate.HasStallSign).IsTrue();
        AssertThat(seller.StallStand.ModelPath).IsEqual("models/item/baitan3.glb");
    }

    [TestCase]
    public async Task A_click_on_a_stall_sign_views_the_stall_and_a_buy_sends_the_slot_the_count_and_the_bag_slot()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var seller = await AddSeller(world, LandPosition + new System.Numerics.Vector2(2f, 0f), 1);

        ClickMouse(world, StallSignPoint(seller), isPressed: true);
        ClickMouse(world, StallSignPoint(seller), isPressed: false);

        AssertThat(_connection.Sent.OfType<ViewStallCommand>()).ContainsExactly(new ViewStallCommand(StrangerId));

        _connection.Publish(new StallShownEvent(StrangerId, "Fresh fruit",
            [
                new StallItem(0, 5, 120, BuildStack(AppleItemId, 5)),
                new StallItem(4, 1, 4500, BuildItem(ShortSwordItemId)),
            ]));
        await WaitForFrames(1);

        var window = world.Hud.StallWindow;

        AssertThat(window.Visible).IsTrue();
        AssertThat(window.Title).IsEqual("Fresh fruit");
        AssertThat(window.SellerNameLabel.Text).IsEqual(StrangerName);
        AssertThat(StallSlots(window.SlotGrid)).HasSize(18);
        AssertThat(StallSlots(window.SlotGrid)[4].PriceLabel.Text).IsEqual("4,500");

        window.OpenBuy(4, 7);
        window.BuyPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_connection.Sent.OfType<BuyStallItemCommand>())
            .ContainsExactly(new BuyStallItemCommand(StrangerId, 4, 1, 7));

        _connection.Publish(new StallItemSoldEvent(StrangerId, 4, 1));
        await WaitForFrames(1);

        AssertThat(StallSlots(window.SlotGrid)[4].PriceRow.Visible).IsFalse();

        window.OpenBuy(0, 7);
        _connection.Publish(new StallItemSoldEvent(StrangerId, 0, 5));
        await WaitForFrames(1);
        window.BuyPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.MessagePopup.Visible).IsTrue();
        AssertThat(window.MessagePopup.MessageLabel.Text).IsEqual("Item has already been bought by another player");
        AssertThat(window.BuyPopup.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<BuyStallItemCommand>()).HasSize(1);

        _connection.Publish(new StallClosedEvent(StrangerId));
        await WaitForFrames(1);

        AssertThat(window.Visible).IsFalse();
        AssertThat(world.Hud.ScreenText.Text).IsEqual($"{StrangerName} closed the stall");
    }

    [TestCase]
    public async Task The_pointer_on_a_stall_sign_hovers_no_character_and_a_click_there_views_the_stall()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var seller = await AddSeller(world, LandPosition + new System.Numerics.Vector2(2f, 0f), 1);

        AssertThat(seller.Nameplate.NameLabel.Visible).IsTrue();

        var signPoint = StallSignPoint(seller);

        await MoveMouse(world, PointAt(world, seller));
        world.PlayerController._Process(0);

        AssertThat(world.PlayerController.HoveredCharacter).IsSame(seller);
        AssertThat(StallSignPoint(seller)).IsEqual(signPoint);

        await MoveMouse(world, signPoint);
        world.PlayerController._Process(0);

        AssertThat(world.PlayerController.HoveredCharacter).IsNull();
        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Active);
        AssertThat(seller.Nameplate.StallSign.ThemeTypeVariation).OverrideFailureMessage(
                $"DIAG mouse {world.GetViewport().GetMousePosition()} sign {signPoint} found "
                + $"{world.Nameplates.FindStallSign(world.GetViewport().GetMousePosition())} has {seller.Nameplate.HasStallSign} "
                + $"visible {seller.Nameplate.Visible} hovered {world.PlayerController.HoveredCharacter?.State.Name}")
            .IsEqual(StallSignStyle.HoveredSign);
        AssertThat(StallSignPoint(seller)).IsEqual(signPoint);

        ClickMouse(world, signPoint, isPressed: true);
        ClickMouse(world, signPoint, isPressed: false);

        AssertThat(_connection.Sent.OfType<ViewStallCommand>()).ContainsExactly(new ViewStallCommand(StrangerId));
    }

    [TestCase]
    public async Task View_stall_of_the_player_menu_walks_to_a_seller_further_than_3_meters_and_then_sends_the_view()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var seller = await AddSeller(world, LandPosition + new System.Numerics.Vector2(8f, 0f), 2);
        var menu = world.Hud.PlayerMenu;

        RightClickMouse(world, PointAt(world, seller));
        await WaitForFrames(1);

        AssertThat(VisibleEntryTexts(menu)).Contains("View Stall");

        await ClickControl(world, menu.ViewStallButton);

        AssertThat(_connection.Sent.OfType<ViewStallCommand>()).IsEmpty();
        AssertThat(world.Player!.Motion.IsMoving).IsTrue();

        await WaitUntil(() => _connection.Sent.OfType<ViewStallCommand>().Any());

        AssertThat(_connection.Sent.OfType<ViewStallCommand>()).ContainsExactly(new ViewStallCommand(StrangerId));
        AssertThat(world.Player.Motion.MapPosition.DistanceTo(seller.Motion.MapPosition)).IsLessEqual(5f);
    }

    [TestCase]
    public async Task View_stall_during_the_walk_to_trade_ends_the_trade_walk()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var seller = await AddSeller(world, LandPosition + new System.Numerics.Vector2(12f, 0f), 2);
        var menu = world.Hud.PlayerMenu;

        SetPlayerLevel(TradeLevel);
        RightClickMouse(world, PointAt(world, seller));
        await WaitForFrames(1);
        await ClickControl(world, menu.TradeButton);
        RightClickMouse(world, PointAt(world, seller));
        await WaitForFrames(1);
        await ClickControl(world, menu.ViewStallButton);

        await WaitUntil(() => _connection.Sent.OfType<ViewStallCommand>().Any());

        AssertThat(_connection.Sent.OfType<ViewStallCommand>()).ContainsExactly(new ViewStallCommand(StrangerId));
        AssertThat(_connection.Sent.OfType<RequestTradeCommand>()).IsEmpty();
    }

    private static MapEnteredEvent EnterWithStallSkill(int level, params BagSlot[] slots)
    {
        var entered = Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(SetStallSkillId, level)]);

        return new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character, new BagSync(24, slots),
            entered.IsBagLocked, entered.Equipment, entered.Ships, entered.MainCharacterId)
        {
            SkillBag = entered.SkillBag,
        };
    }

    private async Task<Character> AddSeller(WorldScene world, System.Numerics.Vector2 position, int level)
    {
        _connection.Publish(new CharacterAppearedEvent(world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId, OwnerName = StrangerName,
            Handle = StrangerHandle, Position = position, StallName = "Fresh fruit",
        }, SeeType.New, null)
        {
            SkillStates = [new CharacterSkillState(SetStallStateId, level)],
        });

        var seller = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => seller.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        return seller;
    }

    private async Task<WorldScene> OpenStallForOfflineMode()
    {
        var world = await EnterWorld(EnterWithStallSkill(1, new BagSlot(5, BuildStack(AppleItemId, 20))));

        await WaitUntil(() => world.Player!.IsBodyShown);

        world.PlayerAttack.UseSkill(SetStallSkillId);

        var window = world.Hud.StallSetupWindow;

        window.EmitSignal(StallSetupWindow.SignalName.ItemPutRequested, 0, 5, 5, 120L);
        await WaitForFrames(1);
        TypeStallName(window, "Fresh fruit");

        AssertThat(window.OfflineModeButton.Visible).IsFalse();

        await ClickControl(world, window.SetUpButton);

        AssertThat(window.OfflineModeButton.Visible).IsFalse();

        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(SetStallStateId, 1));
        _connection.Publish(new StallOpenedEvent(StartPlayerId));
        await WaitForFrames(1);

        AssertThat(window.OfflineModeButton.Visible).IsTrue();
        AssertThat(window.OfflineModeButton.GetParent()).IsSame(window.CloseStallButton.GetParent());

        return world;
    }

    private static List<StallSlot> StallSlots(GridContainer grid)
    {
        return [.. grid.GetChildren().OfType<StallSlot>()];
    }

    private static void TypeStallName(StallSetupWindow window, string name)
    {
        window.NameEdit.Text = name;
        window.NameEdit.EmitSignal(LineEdit.SignalName.TextChanged, name);
    }

    private static Vector2 StallSignPoint(Character seller)
    {
        var nameplate = seller.Nameplate;
        var rect = nameplate.StallSign.GetGlobalRect();

        return nameplate.Position + ((rect.GetCenter() - nameplate.Position) * nameplate.DrawScale);
    }

    private static void PressStallSignsKey(WorldScene world)
    {
        world.GetViewport().PushInput(new InputEventAction { Action = StallSignsAction, Pressed = true });
    }

    private static BagItem BuildStack(int itemId, int count)
    {
        return BuildItem(itemId) with { Count = count };
    }

    [TestCase]
    public async Task Sit_from_the_skill_bar_sends_a_self_cast_of_202()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(SitSkillId, 1)]));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.PlayerAttack.UseSkill(SitSkillId);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(SitSkillId);
        AssertThat(cast.TargetId).IsEqual(StartPlayerId);
        AssertThat(SystemMessageTexts(world)).IsEmpty();
    }

    [TestCase]
    public async Task A_cast_starts_the_cooldown_fill_a_press_in_the_cooldown_shows_the_seconds_and_a_refused_cast_stops_it()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(WillOfSteelSkillId, 1) with { Cooldown = WillOfSteelCooldown }]));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleSkillWindow(world);

        var row = world.Hud.SkillWindow.Rows.GetChildren().OfType<SkillRow>()
            .Single(shown => shown.Visible && shown.Skill.Id == WillOfSteelSkillId);
        var notReady = $"{row.Entry.Name} is not ready: {(int)WillOfSteelCooldown - 1} s";

        DoubleClickRow(world, WillOfSteelSkillId);
        await WaitUntil(() => row.IconCell.CooldownFill.Visible);

        AssertThat(row.IconCell.CooldownFill.Visible).IsTrue();

        DoubleClickRow(world, WillOfSteelSkillId);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(LastSystemMessageText(world)).IsEqual(notReady);

        var systemMessageCount = SystemMessageTexts(world).Count;
        DoubleClickRow(world, WillOfSteelSkillId);

        AssertThat(SystemMessageTexts(world)).HasSize(systemMessageCount);

        _connection.Publish(new CharacterCastEvent(StartPlayerId, CastFightId, WillOfSteelSkillId, TimeSpan.Zero,
            StartPlayerId, null, FightStates.Off, new ChangedAttributes(), []));
        await WaitUntil(() => !row.IconCell.CooldownFill.Visible);

        AssertThat(row.IconCell.CooldownFill.Visible).IsFalse();

        DoubleClickRow(world, WillOfSteelSkillId);
        await WaitUntil(() => row.IconCell.CooldownFill.Visible);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(2);
        AssertThat(row.IconCell.CooldownFill.Visible).IsTrue();

        _connection.Publish(new ActionFailedEvent(StartPlayerId, 0, ActionFailureReason.AlreadyActing));
        await WaitUntil(() => !row.IconCell.CooldownFill.Visible);

        AssertThat(row.IconCell.CooldownFill.Visible).IsFalse();

        DoubleClickRow(world, WillOfSteelSkillId);
        await WaitUntil(() => row.IconCell.CooldownFill.Visible);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(3);

        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [StartPosition, StartPosition], MoveStates.Cancel,
            null));
        await WaitUntil(() => !row.IconCell.CooldownFill.Visible);

        AssertThat(row.IconCell.CooldownFill.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_skill_that_fails_a_cast_check_shows_its_message_and_does_not_arm_or_cast()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
        [
            BagSkillAt(BreakArmorSkillId, 1) with { SpCost = AbovePlayerSp },
            BagSkillAt(HealSkillId, 1) with { SpCost = HealSpCost },
        ]));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(LastSystemMessageText(world)).IsEqual("Insufficient SP to cast [Break Armor]");

        DoubleClickRow(world, HealSkillId);
        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(HealSkillId);

        await MoveMouse(world, PointAt(world, bandit));
        world.PlayerController._Process(0);

        AssertThat(world.PlayerController.HighlightedCharacter).IsNull();

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Sp = HealSpCost - 1 }));
        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(LastSystemMessageText(world)).IsEqual("Insufficient SP to cast [Heal]");

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Sp = HealSpCost }));
        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(LastSystemMessageText(world)).IsEqual("Beneficial skill [Heal] cannot be casted on monsters");
        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(HealSkillId);
        AssertThat(world.PlayerController.MoveTargetMarker.Visible).IsFalse();
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_grenade_in_the_bag_arms_its_skill_casts_it_and_its_bag_cell_shows_the_skill_cooldown()
    {
        var entered = Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId);
        var world = await EnterWorld(new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character,
            new BagSync(24, [new BagSlot(0, BuildItem(GrenadeItemId))]), entered.IsBagLocked, entered.Equipment,
            entered.Ships, entered.MainCharacterId) { SkillBag = entered.SkillBag });
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleInventory(world);
        DoubleClickBagCell(world, 0);
        ToggleInventory(world);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(GrenadeSkillId);
        AssertThat(_connection.Sent.OfType<UseBagItemCommand>()).IsEmpty();

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(GrenadeSkillId);
        AssertThat(cast.TargetId).IsEqual(BanditId);

        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [LandPosition, LandPosition], MoveStates.InRange,
            null));
        ToggleInventory(world);

        var cell = world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(0);
        await WaitUntil(() => cell.CooldownFill.Visible);

        AssertThat(cell.CooldownFill.Visible).IsTrue();

        DoubleClickBagCell(world, 0);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(LastSystemMessageText(world)).StartsWith("Grenade is not ready: ");
        AssertThat(_connection.Sent.OfType<UseBagItemCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task Boarding_greys_the_land_skills_a_press_shows_149_and_the_cannon_shot_is_the_default_skill()
    {
        var world = await EnterWorld(EnterWithHotbarSlots(
            [BagSkillAt(BareHandSkillId, 1), BagSkillAt(BreakArmorSkillId, 1)],
            new Dictionary<int, HotbarSlot> { [0] = new HotbarSlot(HotbarSlotType.FightSkill, BreakArmorSkillId) }));

        await Board(world);

        var slot = world.Hud.HotbarView.MainSlots[0];

        await WaitUntil(() => slot.Icon.Texture != null);

        AssertThat(world.PlayerAttack.DefaultSkillId).IsEqual(CannonShotSkillId);
        AssertThat(slot.Icon.SelfModulate).IsEqual(TestTheme.LoadedNavy.Theme.Get(ThemeRegistry.ItemCellIconDisabled));

        PressKey(world, Key.F1);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(LastSystemMessageText(world)).IsEqual("[Break Armor] cannot be casted");

        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(RowOf(world, BreakArmorSkillId).NameLabel.ThemeTypeVariation).IsEqual(SkillRowStyle.DisabledName);
        AssertThat(world.Hud.SkillWindow.Rows.GetChildren().OfType<SkillRow>().Where(row => row.Visible)
            .Select(row => row.Skill.Id)).NotContains(CannonShotSkillId);

        _connection.Publish(new SkillBagChangedEvent(StartPlayerId, SkillBagSyncType.Modify, BareHandSkillId,
        [
            BagSkillAt(BareHandSkillId, 1), BagSkillAt(BreakArmorSkillId, 1),
            BagSkillAt(CannonShotSkillId, 1) with { IsActive = false },
        ]));

        AssertThat(world.PlayerAttack.DefaultSkillId).IsEqual(BareHandSkillId);
    }

    [TestCase]
    public async Task A_click_on_a_far_sea_monster_sails_into_cannon_range_and_fires_the_cannon_shot_at_the_sail_end()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ship = await Board(world);
        var monsterPosition = StartPosition - new System.Numerics.Vector2(16f, 0f);
        var monster = AddMonster(world, BanditId, BanditHandle, "Sea Monster", monsterPosition);
        var movesAtSwing = new List<bool>();

        await WaitUntil(() => monster.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ship.AnimationEvent += (action, name) =>
        {
            if (action == CannonShotAction && name == AnimationEvent.Begin)
            {
                movesAtSwing.Add(ship.Motion.IsMoving);
            }
        };

        ClickMouse(world, PointAt(world, monster), isPressed: true);
        ClickMouse(world, PointAt(world, monster), isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillOnGroundCommand>().Single();

        AssertThat(cast.WorldId).IsEqual(StartShipId);
        AssertThat(cast.SkillId).IsEqual(CannonShotSkillId);
        AssertThat(cast.GroundPoint).IsEqual(monsterPosition);
        AssertThat(cast.Path[0]).IsEqual(StartPosition);
        AssertThat(System.Numerics.Vector2.Distance(cast.Path[^1], monsterPosition)).IsLess(PathCellSize);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
        AssertThat(ship.Motion.IsMoving).IsTrue();

        await WaitUntil(() => movesAtSwing.Count > 0);

        var range = ship.Entry.Size.Radius + CannonShotDistance;
        var stopDistance = ship.Motion.MapPosition.DistanceTo(new Vector2(monsterPosition.X, monsterPosition.Y));

        AssertThat(movesAtSwing).ContainsExactly(false);
        AssertThat(stopDistance).IsLess(range);
        AssertThat(stopDistance).IsGreater(range - ServerStepLength);
        AssertThat(_connection.Sent.OfType<CastSkillOnGroundCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task A_ship_fires_the_cannon_shot_again_after_each_shot_that_the_server_ends_with_a_stop()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await Board(world);

        var monsterPosition = StartPosition + new System.Numerics.Vector2(5f, 0f);
        var monster = AddMonster(world, BanditId, BanditHandle, "Sea Monster", monsterPosition);

        await WaitUntil(() => monster.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ClickMouse(world, PointAt(world, monster), isPressed: true);
        ClickMouse(world, PointAt(world, monster), isPressed: false);

        for (var shot = 1; shot <= world.PlayerAttack.MaximumSendsWithoutFight + 1; shot++)
        {
            var sends = _connection.Sent.OfType<CastSkillOnGroundCommand>().Count();

            _connection.Publish(new CharacterCastEvent(StartShipId, shot, CannonShotSkillId, TimeSpan.Zero, null,
                monsterPosition, FightStates.Stop, new ChangedAttributes(), []));

            await WaitUntil(() => _connection.Sent.OfType<CastSkillOnGroundCommand>().Count() > sends);
        }

        var lastSend = _connection.Sent.OfType<CastSkillOnGroundCommand>().Last();

        AssertThat(lastSend.GroundPoint).IsEqual(monsterPosition);
        AssertThat(world.PlayerAttack.Target).IsSame(monster);
    }

    [TestCase]
    public async Task A_ship_plays_the_cannon_pose_for_each_shot_and_shows_its_damage_after_the_pose_begins()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ship = await Board(world);
        var monsterPosition = StartPosition + new System.Numerics.Vector2(5f, 0f);
        var monster = AddMonster(world, BanditId, BanditHandle, "Sea Monster", monsterPosition);
        var swings = 0;

        await WaitUntil(() => monster.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ship.AnimationEvent += (action, name) =>
        {
            if (action == CannonShotAction && name == AnimationEvent.Begin)
            {
                swings++;
            }
        };

        ClickMouse(world, PointAt(world, monster), isPressed: true);
        ClickMouse(world, PointAt(world, monster), isPressed: false);

        for (var shot = 1; shot <= 3; shot++)
        {
            var hp = monster.State.Hp - shot;

            _connection.Publish(new CharacterCastEvent(StartShipId, shot, CannonShotSkillId, TimeSpan.Zero, null,
                monsterPosition, FightStates.None, new ChangedAttributes(), []));
            _connection.Publish(new CharacterHitEvent(BanditId, StartShipId, CannonShotSkillId,
                new HitResult(IsDead: false, new ChangedAttributes { Hp = hp }), null, isCritical: false,
                isMissed: false, knockBackPosition: null) { FightId = shot });

            await WaitUntil(() => monster.State.Hp == hp);

            AssertThat(swings).IsEqual(shot);

            _connection.Publish(new CharacterCastEvent(StartShipId, shot, CannonShotSkillId, TimeSpan.Zero, null,
                monsterPosition, FightStates.Stop, new ChangedAttributes(), []));
        }
    }

    [TestCase]
    public async Task A_click_from_a_ship_on_a_wreck_or_on_another_ship_sails_to_it_and_fires_nothing()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ship = await Board(world);
        var wreckPosition = StartPosition - new System.Numerics.Vector2(6f, 0f);
        var otherShipPosition = StartPosition - new System.Numerics.Vector2(14f, 0f);

        _connection.Publish(new CharacterAppearedEvent(ship.State with
        {
            WorldId = WreckId, ControlType = CharacterControlType.MonsterDeadShip, Name = "Wreck",
            Position = wreckPosition, Handle = WreckHandle, OwnerId = 0, ShipLook = null,
        }, SeeType.New, null));
        _connection.Publish(new CharacterAppearedEvent(ship.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId, OwnerName = StrangerName,
            Position = otherShipPosition,
        }, SeeType.New, null));

        var wreck = world.CharacterRegistry.Find(WreckId)!;
        var otherShip = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => wreck.IsBodyShown && otherShip.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        foreach (var target in new[] { wreck, otherShip })
        {
            var bodyPoint = PointAt(world, target);

            await MoveMouse(world, bodyPoint);
            world.PlayerController._Process(0);

            AssertThat(world.PlayerController.HoveredCharacter).IsSame(target);
            AssertThat(new GroundPicker(world.Map.Grid, world.WorldRoot)
                .TryPick(world.Camera, bodyPoint, out var groundPoint)).IsTrue();

            ClickMouse(world, bodyPoint, isPressed: true);
            ClickMouse(world, bodyPoint, isPressed: false);

            var move = _connection.Sent.OfType<MoveCommand>().Last();

            AssertThat(move.WorldId).IsEqual(StartShipId);
            AssertThat(new Vector2(move.Path[^1].X, move.Path[^1].Y).DistanceTo(groundPoint))
                .IsLess(ClickGroundTolerance);
            AssertThat(world.PlayerAttack.Target).IsNull();

            _connection.Publish(new CharacterMovedEvent(StartShipId, move.Path, MoveStates.Arrive, null));
        }

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(2);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task A_click_from_a_ship_with_the_map_flag_on_a_pk_enemy_ship_fires_the_cannon_shot()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ship = await Board(world);
        var enemyPosition = StartPosition - new System.Numerics.Vector2(6f, 0f);

        _connection.Publish(new CharacterAppearedEvent(ship.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId, OwnerName = StrangerName,
            Position = enemyPosition,
        }, SeeType.New, null));
        _connection.Publish(new PlayerKillingChangedEvent(StartShipId, PlayerKillingFlags.Map));

        var enemyShip = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => enemyShip.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        await MoveMouse(world, PointAt(world, enemyShip));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Attack);
        AssertThat(enemyShip.Nameplate.NameLabel.GetThemeColor(FontColorName))
            .IsEqual(TestTheme.LoadedNavy.Theme.Get(ThemeRegistry.WorldTextEnemy));

        ClickMouse(world, PointAt(world, enemyShip), isPressed: true);
        ClickMouse(world, PointAt(world, enemyShip), isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillOnGroundCommand>().Single();

        AssertThat(cast.WorldId).IsEqual(StartShipId);
        AssertThat(cast.SkillId).IsEqual(CannonShotSkillId);
        AssertThat(cast.GroundPoint).IsEqual(enemyPosition);
        AssertThat(world.PlayerAttack.Target).IsSame(enemyShip);
    }

    [TestCase]
    public async Task A_ship_fires_while_it_still_turns_and_plays_the_cannon_pose_at_the_normal_speed()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var ship = await Board(world, ShortSkillTime);
        var monster = AddMonster(world, BanditId, BanditHandle, "Sea Monster",
            StartPosition + new System.Numerics.Vector2(5f, 0f));
        var poses = new List<PoseEvent>();
        var turnsAtSwing = new List<bool>();

        await WaitUntil(() => monster.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ship.AnimationEvent += (action, name) =>
        {
            if (action != CannonShotAction)
            {
                return;
            }

            poses.Add(new PoseEvent(action, name, AnimationClock.Now));

            if (name == AnimationEvent.Begin)
            {
                turnsAtSwing.Add(ship.Motion.IsTurning);
            }
        };

        ship.Motion.TurnRate = SlowTurnRate;
        ship.Motion.TurnTo(ship.Motion.Yaw + HalfTurn);
        ClickMouse(world, PointAt(world, monster), isPressed: true);
        ClickMouse(world, PointAt(world, monster), isPressed: false);

        AssertThat(_connection.Sent.OfType<CastSkillOnGroundCommand>().Single().SkillId).IsEqual(CannonShotSkillId);

        await WaitUntil(() => poses.Any(pose => pose.Name == AnimationEvent.End));

        var begin = poses.First(pose => pose.Name == AnimationEvent.Begin);
        var end = poses.First(pose => pose.Name == AnimationEvent.End);

        AssertThat(turnsAtSwing.FirstOrDefault()).IsTrue();
        AssertThat(end.Seconds - begin.Seconds).IsGreater(NormalCannonPoseSeconds);
    }

    [TestCase]
    public async Task A_ship_skill_with_an_sp_cost_checks_the_sp_of_the_player_character_and_not_the_ship_fuel()
    {
        var world = await EnterWorld(EnterWithHotbarSlots(
            [BagSkillAt(BareHandSkillId, 1), BagSkillAt(CannonShotSkillId, 1)],
            new Dictionary<int, HotbarSlot> { [0] = new HotbarSlot(HotbarSlotType.FightSkill, CannonShotSkillId) }));

        await Board(world, cannonShotSpCost: HealSpCost);

        _connection.Publish(new CharacterAttributesChangedEvent(StartShipId, AttributeChangeReason.Combat,
            new ChangedAttributes { Sp = 0 }));
        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Sp = HealSpCost - 1 }));
        PressKey(world, Key.F1);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(LastSystemMessageText(world)).IsEqual("Insufficient SP to cast [Cannon Shot]");

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Sp = HealSpCost }));
        PressKey(world, Key.F1);

        var castPoint = PointAtGround(world, StartPosition + new System.Numerics.Vector2(5f, 0f));

        ClickMouse(world, castPoint, isPressed: true);
        ClickMouse(world, castPoint, isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillOnGroundCommand>().Single();

        AssertThat(cast.WorldId).IsEqual(StartShipId);
        AssertThat(cast.SkillId).IsEqual(CannonShotSkillId);
    }

    private async Task<Character> Board(WorldScene world, float cannonShotCooldown = CannonShotCooldown,
        int cannonShotSpCost = 0)
    {
        var ship = Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartShipId).Ships[0];

        PublishSwitch(StartPlayerId, ship);
        _connection.Publish(new SkillBagChangedEvent(StartPlayerId, SkillBagSyncType.Modify, CannonShotSkillId,
        [
            BagSkillAt(CannonShotSkillId, 1) with { Cooldown = cannonShotCooldown, SpCost = cannonShotSpCost },
            BagSkillAt(BareHandSkillId, 1) with { IsActive = false },
            BagSkillAt(BreakArmorSkillId, 1) with { IsActive = false },
        ]));

        var shipCharacter = world.CharacterRegistry.Find(StartShipId)!;

        await WaitUntil(() => shipCharacter.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        return shipCharacter;
    }

    private void PublishSwitch(uint previousId, CharacterState appeared)
    {
        _connection.Publish(new CharacterAppearedEvent(appeared, SeeType.Switch, null));
        _connection.Publish(new MainCharacterChangedEvent(previousId, appeared.WorldId));
        _connection.Publish(new CharacterDisappearedEvent(previousId, SeeType.Switch));
    }

    private static void ToggleInventory(WorldScene world)
    {
        world.GetViewport().PushInput(new InputEventAction { Action = InventoryAction, Pressed = true });
    }

    private static void ToggleNpcList(WorldScene world)
    {
        world.GetViewport().PushInput(new InputEventAction { Action = NpcListAction, Pressed = true });
    }

    private static void DoubleClickBagCell(WorldScene world, int slot)
    {
        world.Hud.InventoryWindow.BagGrid.GetChild<ItemCell>(slot).EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, DoubleClick = true });
    }

    private static BagItem BuildItem(int itemId)
    {
        return new BagItem(itemId, 0, 1, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    [TestCase]
    public async Task A_far_click_with_an_armed_skill_walks_into_attack_range_and_swings_at_the_walk_end()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1)]));
        var banditPosition = LandPosition + new System.Numerics.Vector2(12f, 0f);
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit", banditPosition);
        var movesAtSwing = new List<bool>();

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.Player!.AnimationEvent += (action, name) =>
        {
            if (action == BreakArmorAction && name == AnimationEvent.Begin)
            {
                movesAtSwing.Add(world.Player.Motion.IsMoving);
            }
        };

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(BreakArmorSkillId);
        AssertThat(cast.TargetId).IsEqual(BanditId);
        AssertThat(cast.Path[0]).IsEqual(LandPosition);
        AssertThat(System.Numerics.Vector2.Distance(cast.Path[^1], banditPosition)).IsLess(PathCellSize);
        AssertThat(world.Player.Motion.IsMoving).IsTrue();

        await WaitUntil(() => movesAtSwing.Count > 0);

        var range = world.Player.Entry.Size.Radius + bandit.Entry.Size.Radius + BreakArmorDistance;
        var stopDistance = world.Player.Motion.MapPosition.DistanceTo(new Vector2(banditPosition.X, banditPosition.Y));

        AssertThat(movesAtSwing).ContainsExactly(false);
        AssertThat(stopDistance).IsLess(range);
        AssertThat(stopDistance).IsGreater(range - ServerStepLength);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task A_far_ground_click_with_an_armed_area_skill_walks_into_attack_range_and_casts_on_the_point()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(TrueSightSkillId, 1)]));
        var groundPoint = LandPosition + new System.Numerics.Vector2(11f, 0f);
        var movesAtSwing = new List<bool>();

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.Player!.AnimationEvent += (action, name) =>
        {
            if (action == TrueSightAction && name == AnimationEvent.Begin)
            {
                movesAtSwing.Add(world.Player.Motion.IsMoving);
            }
        };

        ToggleSkillWindow(world);
        DoubleClickRow(world, TrueSightSkillId);
        ToggleSkillWindow(world);
        ClickGround(world, groundPoint);

        var cast = _connection.Sent.OfType<CastSkillOnGroundCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(TrueSightSkillId);
        AssertThat(System.Numerics.Vector2.Distance(cast.GroundPoint, groundPoint)).IsLess(GroundPickTolerance);
        AssertThat(cast.Path[0]).IsEqual(LandPosition);
        AssertThat(System.Numerics.Vector2.Distance(cast.Path[^1], cast.GroundPoint)).IsLess(PathCellSize);
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(world.Player.Motion.IsMoving).IsTrue();

        await WaitUntil(() => movesAtSwing.Count > 0);

        var range = world.Player.Entry.Size.Radius + TrueSightDistance;
        var stopDistance = world.Player.Motion.MapPosition.DistanceTo(new Vector2(cast.GroundPoint.X,
            cast.GroundPoint.Y));

        AssertThat(movesAtSwing).ContainsExactly(false);
        AssertThat(stopDistance).IsLess(range);
        AssertThat(stopDistance).IsGreater(range - ServerStepLength);
    }

    [TestCase]
    public async Task An_armed_area_skill_marks_its_area_under_the_pointer_and_the_characters_in_it_until_the_cancel()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [
                BagSkillAt(GreaterHealSkillId, 1) with
                {
                    Area = new CastArea(AreaShape.Circle) { Radius = GreaterHealRadius },
                },
            ]));
        var pointer = LandPosition + new System.Numerics.Vector2(6.5f, 0f);
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit", LandPosition + new System.Numerics.Vector2(6f, 0f));
        var raider = AddMonster(world, RaiderId, RaiderHandle, "Raider",
            LandPosition + new System.Numerics.Vector2(12f, 0f));

        await WaitUntil(() => bandit.IsBodyShown && raider.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        world.PlayerAttack.UseSkill(GreaterHealSkillId);
        await MoveMouse(world, PointAtGround(world, pointer));

        var marker = world.PlayerController.AreaMarker;

        AssertThat(marker.Visible).IsTrue();
        AssertThat(marker.IsHelpful).IsTrue();
        AssertThat(marker.Area!.Value.Origin.DistanceTo(new Vector2(pointer.X, pointer.Y))).IsLess(GroundPickTolerance);
        AssertThat(marker.GetAabb().Size.X).IsEqualApprox(GreaterHealRadius * 2f, 0.01f);
        AssertThat(bandit.Nameplate.NameLabel.Visible).IsTrue();
        AssertThat(raider.Nameplate.NameLabel.Visible).IsFalse();
        AssertThat(IsHighlighted(bandit)).IsTrue();
        AssertThat(IsHighlighted(raider)).IsFalse();

        ClickRightMouse(world, isPressed: true);
        ClickRightMouse(world, isPressed: false);
        await WaitForFrames(HoverFrames);

        AssertThat(marker.Visible).IsFalse();

        await MoveMouse(world, PointAtGround(world, LandPosition + new System.Numerics.Vector2(-4f, -4f)));

        AssertThat(bandit.Nameplate.NameLabel.Visible).IsFalse();
        AssertThat(IsHighlighted(bandit)).IsFalse();
    }

    private static bool IsHighlighted(GeometryInstance3D mesh)
    {
        return mesh.GetInstanceShaderParameter("highlight").AsVector3() != Vector3.Zero;
    }

    private static bool IsHighlighted(Character character)
    {
        return character.FindChildren("*", nameof(GeometryInstance3D), owned: false).OfType<GeometryInstance3D>()
            .Any(mesh => mesh.GetInstanceShaderParameter("highlight").AsVector3() != Vector3.Zero);
    }

    [TestCase]
    public async Task A_shift_click_repeats_the_skill_after_each_cooldown_until_a_different_left_click()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1) with { Cooldown = RepeatCooldown }]));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(3f, 0f));

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        ClickMouse(world, PointAt(world, bandit), isPressed: true, isShiftPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false, isShiftPressed: true);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();

        for (var castCount = 2; castCount <= RepeatedCastCount; castCount++)
        {
            var lastCastEnd = Stopwatch.GetTimestamp();

            EndCast(BreakArmorSkillId, LandPosition);

            await WaitUntil(() => _connection.Sent.OfType<CastSkillCommand>().Count() >= castCount);

            var repeat = _connection.Sent.OfType<CastSkillCommand>().Last();

            AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(castCount);
            AssertThat(Stopwatch.GetElapsedTime(lastCastEnd).TotalSeconds).IsGreaterEqual(RepeatCooldown);
            AssertThat(world.SkillBag.CooldownClock.IsRunning(BreakArmorSkillId, DateTime.UtcNow)).IsFalse();
            AssertThat(repeat.SkillId).IsEqual(BreakArmorSkillId);
            AssertThat(repeat.TargetId).IsEqual(BanditId);
            AssertThat(repeat.TargetHandle).IsEqual(BanditHandle);

            await WaitUntil(() => world.SkillBag.CooldownClock.IsRunning(BreakArmorSkillId, DateTime.UtcNow));

            AssertThat(world.SkillBag.CooldownClock.IsRunning(BreakArmorSkillId, DateTime.UtcNow)).IsTrue();
        }

        ClickGround(world, LandPosition + new System.Numerics.Vector2(-3f, 0f));
        EndCast(BreakArmorSkillId, LandPosition);

        var waitEnd = Stopwatch.GetTimestamp() + (long)(RepeatCooldown * 3 * Stopwatch.Frequency);

        await WaitUntil(() => Stopwatch.GetTimestamp() > waitEnd);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(RepeatedCastCount);
    }

    [TestCase]
    public async Task The_skill_range_indicator_shows_from_the_arm_until_the_cast_or_the_cancel_and_not_for_the_default_skill()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1), BagSkillAt(BareHandSkillId, 1)]));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(3f, 0f));
        var indicator = world.PlayerController.SkillRangeIndicator;

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(indicator.Visible).IsFalse();

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(indicator.Visible).IsTrue();
        AssertThat(indicator.Fill.Size.X / 2f)
            .IsEqualApprox(world.Player!.Entry.Size.Radius + BreakArmorDistance, RangeTolerance);

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(indicator.Visible).IsFalse();

        EndCast(BreakArmorSkillId, LandPosition);
        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(indicator.Visible).IsTrue();

        ClickRightMouse(world, isPressed: true);
        ClickRightMouse(world, isPressed: false);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill).IsNull();
        AssertThat(indicator.Visible).IsFalse();

        world.PlayerAttack.UseSkill(BareHandSkillId);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BareHandSkillId);
        AssertThat(indicator.Visible).IsFalse();
    }

    [TestCase]
    public async Task Out_of_attack_range_the_skill_range_indicator_shows_a_walk_line_to_the_stop_point_and_the_fallback_indicator_shows_only_then()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1), BagSkillAt(TrueSightSkillId, 1)]));
        var near = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(3f, 0f));
        var farPosition = LandPosition + new System.Numerics.Vector2(14f, 0f);
        var far = AddMonster(world, RaiderId, RaiderHandle, "Raider", farPosition);
        var indicator = world.PlayerController.SkillRangeIndicator;

        await WaitUntil(() => near.IsBodyShown && far.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        await MoveMouse(world, PointAt(world, near));

        var range = world.Player!.Entry.Size.Radius + near.Entry.Size.Radius + BreakArmorDistance;

        AssertThat(indicator.Visible).IsTrue();
        AssertThat(indicator.WalkLine.Visible).IsFalse();
        AssertThat(indicator.Fill.Size.X / 2f)
            .IsEqualApprox(world.Player!.Entry.Size.Radius + BreakArmorDistance, RangeTolerance);

        await MoveMouse(world, PointAt(world, far));

        var lineEnd = indicator.WalkLine.Mesh.GetAabb().End.X - indicator.StopRadius;

        AssertThat(indicator.WalkLine.Visible).IsTrue();
        AssertThat(lineEnd).IsGreater(farPosition.X - range - RangeTolerance);
        AssertThat(lineEnd).IsLess(farPosition.X - range + ServerStepLength);

        indicator.HidesInRange = true;
        await MoveMouse(world, PointAt(world, near));

        AssertThat(indicator.Visible).IsFalse();

        await MoveMouse(world, PointAt(world, far));

        AssertThat(indicator.Visible).IsTrue();

        indicator.HidesInRange = false;
        world.PlayerAttack.ArmedSkill.Cancel();
        ToggleSkillWindow(world);
        DoubleClickRow(world, TrueSightSkillId);
        ToggleSkillWindow(world);
        await MoveMouse(world, PointAtGround(world, LandPosition + new System.Numerics.Vector2(0f, 3f)));

        AssertThat(indicator.Visible).IsTrue();
        AssertThat(indicator.WalkLine.Visible).IsFalse();
        AssertThat(indicator.Fill.Size.X / 2f)
            .IsEqualApprox(world.Player.Entry.Size.Radius + TrueSightDistance, RangeTolerance);

        await MoveMouse(world, PointAtGround(world, LandPosition + new System.Numerics.Vector2(0f, 11f)));

        AssertThat(indicator.WalkLine.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_skill_click_shows_the_attack_sign_red_on_an_enemy_and_blue_on_an_ally_and_not_on_hover()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1), BagSkillAt(HealSkillId, 1)]));
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            LandPosition + new System.Numerics.Vector2(3f, 0f));
        var stranger = world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId,
            Position = LandPosition + new System.Numerics.Vector2(0f, 2f),
        };

        _connection.Publish(new CharacterAppearedEvent(stranger, SeeType.New, null));

        var ally = world.CharacterRegistry.Find(StrangerId)!;
        var sign = world.PlayerController.AttackSign;

        await WaitUntil(() => bandit.IsBodyShown && ally.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        await MoveMouse(world, PointAt(world, bandit));

        AssertThat(world.PlayerController.HighlightedCharacter).IsEqual(bandit);
        AssertThat(sign.Visible).IsFalse();

        ClickMouse(world, PointAt(world, bandit), isPressed: true);
        ClickMouse(world, PointAt(world, bandit), isPressed: false);

        AssertThat(sign.Visible).IsTrue();
        AssertThat(sign.Ring.Color.IsEqualApprox(new Color("e0281e", 0.9f))).IsTrue();

        EndCast(BreakArmorSkillId, LandPosition);
        ToggleSkillWindow(world);
        DoubleClickRow(world, HealSkillId);
        ToggleSkillWindow(world);
        await MoveMouse(world, PointAt(world, ally));
        ClickMouse(world, PointAt(world, ally), isPressed: true);
        ClickMouse(world, PointAt(world, ally), isPressed: false);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>().Last().TargetId).IsEqual(StrangerId);
        AssertThat(sign.Visible).IsTrue();
        AssertThat(sign.Ring.Color.IsEqualApprox(new Color("0037ff", 0.9f))).IsTrue();
    }

    [TestCase]
    public async Task Ctrl_shows_the_attack_pointer_on_an_npc_and_on_a_player_with_no_mouse_move_and_no_tint()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var npc = AddNpc(world, StartPosition + new System.Numerics.Vector2(-1.5f, 0f));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        await WaitUntil(() => npc.IsBodyShown);
        await MoveMouse(world, PointAt(world, npc));
        world.PlayerController._Process(0);

        AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Chat);

        try
        {
            await HoldCtrl(isPressed: true);
            world.PlayerController._Process(0);

            AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Attack);
            AssertThat(world.PlayerController.HoveredCharacter).IsSame(npc);
            AssertThat(world.PlayerController.HighlightedCharacter).IsNull();
            AssertThat(npc.Nameplate.BarGroup.Visible).IsFalse();

            await HoldCtrl(isPressed: false);
            world.PlayerController._Process(0);

            AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Chat);

            await MoveMouse(world, PointAt(world, stranger));
            _cursorService.EndFrame();
            world.PlayerController._Process(0);

            AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Player);
            AssertThat(world.PlayerController.HighlightedCharacter).IsSame(stranger);

            await HoldCtrl(isPressed: true);
            world.PlayerController._Process(0);

            AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Attack);
            AssertThat(world.PlayerController.HoveredCharacter).IsSame(stranger);
            AssertThat(world.PlayerController.HighlightedCharacter).IsNull();
            AssertThat(stranger.Nameplate.BarGroup.Visible).IsTrue();
        }
        finally
        {
            await HoldCtrl(isPressed: false);
        }
    }

    [TestCase]
    public async Task Ctrl_click_on_an_npc_sends_the_attack_with_no_dialog_and_no_new_send_after_the_stop()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));
        var npc = AddNpc(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        await WaitUntil(() => npc.IsBodyShown && world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        CtrlClickMouse(world, PointAt(world, npc));
        await WaitForFrames(SceneChangeFrames);

        var attack = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(attack.SkillId).IsEqual(BareHandSkillId);
        AssertThat(attack.TargetId).IsEqual(NpcId);
        AssertThat(_connection.Sent.OfType<OpenNpcDialogCommand>()).IsEmpty();
        AssertThat(world.PlayerAttack.Target).IsSame(npc);
        AssertThat(world.PlayerController.AttackSign.Ring.Color.IsEqualApprox(new Color("e0281e", 0.9f))).IsTrue();

        EndCast(BareHandSkillId, LandPosition);
        await WaitUntil(() => world.PlayerAttack.Target == null);

        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(SystemMessageTexts(world)).IsEmpty();

        CtrlClickMouse(world, PointAtGround(world, LandPosition + new System.Numerics.Vector2(0f, -4f)));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.OfType<MoveCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
    }

    [TestCase]
    public async Task Ctrl_click_with_too_little_sp_casts_the_armed_skill_on_a_player_that_is_not_a_pk_enemy()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1) with { SpCost = HealSpCost }]));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Sp = HealSpCost - 1 }));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);

        var systemMessageCount = SystemMessageTexts(world).Count;
        CtrlClickMouse(world, PointAt(world, stranger));

        var cast = _connection.Sent.OfType<CastSkillCommand>().Single();

        AssertThat(cast.SkillId).IsEqual(BreakArmorSkillId);
        AssertThat(cast.TargetId).IsEqual(StrangerId);
        AssertThat(world.PlayerAttack.Target).IsSame(stranger);
        AssertThat(SystemMessageTexts(world)).HasSize(systemMessageCount);
    }

    [TestCase]
    public async Task Ctrl_click_at_sea_fires_the_cannon_shot_at_the_point_and_sends_nothing_while_it_cools_down()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await Board(world, cannonShotCooldown: BreakArmorCooldown);

        var point = StartPosition + new System.Numerics.Vector2(5f, 0f);

        CtrlClickMouse(world, PointAtGround(world, point));

        var cast = _connection.Sent.OfType<CastSkillOnGroundCommand>().Single();

        AssertThat(cast.WorldId).IsEqual(StartShipId);
        AssertThat(cast.SkillId).IsEqual(CannonShotSkillId);
        AssertThat(System.Numerics.Vector2.Distance(cast.GroundPoint, point)).IsLess(ClickGroundTolerance);

        _connection.Publish(new CharacterCastEvent(StartShipId, CastFightId, CannonShotSkillId, TimeSpan.Zero, null,
            null, FightStates.Stop, new ChangedAttributes(), []));
        await WaitUntil(() => world.SkillBag.CooldownClock.IsRunning(CannonShotSkillId, DateTime.UtcNow));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.SkillBag.CooldownClock.IsRunning(CannonShotSkillId, DateTime.UtcNow)).IsTrue();

        CtrlClickMouse(world, PointAtGround(world, point));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.OfType<CastSkillOnGroundCommand>()).HasSize(1);
        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
    }

    [TestCase]
    public async Task Ctrl_click_on_a_character_while_the_default_skill_cools_down_sends_nothing()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, LandPosition, StartPlayerId,
            [BagSkillAt(BareHandSkillId, 1) with { Cooldown = BreakArmorCooldown }]));
        var npc = AddNpc(world, LandPosition + new System.Numerics.Vector2(-1.5f, 0f));
        var stranger = await AddStranger(world, LandPosition + new System.Numerics.Vector2(1.5f, 0f));

        await WaitUntil(() => npc.IsBodyShown);

        CtrlClickMouse(world, PointAt(world, npc));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>().Single().TargetId).IsEqual(NpcId);

        EndCast(BareHandSkillId, LandPosition);
        await WaitUntil(() => world.PlayerAttack.Target == null);

        AssertThat(world.SkillBag.CooldownClock.IsRunning(BareHandSkillId, DateTime.UtcNow)).IsTrue();

        var systemMessageCount = SystemMessageTexts(world).Count;
        CtrlClickMouse(world, PointAt(world, stranger));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_connection.Sent.OfType<CastSkillCommand>()).HasSize(1);
        AssertThat(world.PlayerAttack.Target).IsNull();
        AssertThat(SystemMessageTexts(world)).HasSize(systemMessageCount + 1);
        AssertThat(LastSystemMessageText(world)).StartsWith("Bare Hand is not ready");
    }

    [TestCase]
    public async Task Ctrl_click_while_a_state_stops_the_walk_sends_nothing_and_the_pointer_stays_forbid()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var npc = AddNpc(world, StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        await WaitUntil(() => npc.IsBodyShown && world.Player!.IsBodyShown);
        _connection.PublishStateList(StartPlayerId, new CharacterSkillState(WaterMineStateId, 1));
        await WaitForFrames(SceneChangeFrames);
        await MoveMouse(world, PointAt(world, npc));

        try
        {
            await HoldCtrl(isPressed: true);
            world.PlayerController._Process(0);

            AssertThat(_cursorService.Resolve(null, false)).IsEqual(CursorKey.Forbid);

            CtrlClickMouse(world, PointAt(world, npc));
            await WaitForFrames(SceneChangeFrames);

            AssertThat(_connection.Sent.OfType<CastSkillCommand>()).IsEmpty();
            AssertThat(_connection.Sent.OfType<OpenNpcDialogCommand>()).IsEmpty();
            AssertThat(world.PlayerAttack.Target).IsNull();
        }
        finally
        {
            await HoldCtrl(isPressed: false);
        }
    }

    [TestCase(Key.A, "CharacterInfoWindow")]
    [TestCase(Key.E, "InventoryWindow")]
    [TestCase(Key.S, "SkillWindow")]
    [TestCase(Key.Q, "QuestWindow")]
    [TestCase(Key.W, "MapWindow")]
    [TestCase(Key.Z, "NpcListWindow")]
    public async Task A_window_key_opens_its_window_and_a_second_press_closes_it(Key key, string windowName)
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.GetNode<WindowFrame>(windowName);

        PressAltKey(world, key);

        AssertThat(window.Visible).IsTrue();

        PressAltKey(world, key);

        AssertThat(window.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_settings_item_of_the_game_menu_opens_the_settings_window()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        PressKey(world, Key.Escape);
        world.GameMenu.SettingsItem.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(world.SettingsWindow.Visible).IsTrue();
        AssertThat(world.GameMenu.IsOpen).IsFalse();
    }

    [TestCase]
    public async Task The_settings_item_is_the_first_item_of_the_game_menu()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        AssertThat(world.GameMenu.SettingsItem.GetIndex()).IsEqual(0);
        AssertThat(world.GameMenu.SwitchCharacterItem.GetIndex()).IsEqual(1);
    }

    [TestCase]
    public async Task The_settings_key_opens_and_closes_the_settings_window()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        PressAltKey(world, Key.O);

        AssertThat(world.SettingsWindow.Visible).IsTrue();

        PressAltKey(world, Key.O);

        AssertThat(world.SettingsWindow.Visible).IsFalse();
    }

    [TestCase]
    public async Task Escape_closes_the_settings_window_and_does_not_open_the_game_menu()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        PressAltKey(world, Key.O);
        PressKey(world, Key.Escape);

        AssertThat(world.SettingsWindow.Visible).IsFalse();
        AssertThat(world.GameMenu.IsOpen).IsFalse();
    }

    [TestCase]
    public async Task Show_mounts_on_the_game_tab_hides_and_shows_the_mounts_in_view_and_is_saved()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var equipment = new int[EquipmentSlotCount];

        equipment[(int)EquipmentSlot.Mount] = CuddlyLambMountItemId;
        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with
        {
            Look = new CharacterLook(0, equipment),
        }, SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => stranger.GetNodeOrNull(MountName) != null);

        AssertThat(stranger.GetNodeOrNull(MountName)).IsNotNull();

        PressAltKey(world, Key.O);
        world.SettingsWindow.GameTab.MountsCheckBox.ButtonPressed = false;
        await WaitForFrames(1);

        AssertThat(stranger.GetNodeOrNull(MountName)).IsNull();
        AssertThat(new ClientSettings(_settingsPath).AreMountsShown).IsFalse();

        world.SettingsWindow.GameTab.MountsCheckBox.ButtonPressed = true;

        AssertThat(stranger.GetNodeOrNull(MountName)).IsNotNull();
        AssertThat(new ClientSettings(_settingsPath).AreMountsShown).IsTrue();
    }

    [TestCase]
    public async Task Shadow_quality_on_the_graphics_tab_sets_the_shadows_of_the_map_sun_and_is_saved()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var sun = world.Map.Sun;

        AssertThat(sun.ShadowEnabled).IsTrue();
        AssertThat(sun.DirectionalShadowMode).IsEqual(DirectionalLight3D.ShadowMode.Parallel4Splits);

        PressAltKey(world, Key.O);

        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("Off");

        AssertThat(sun.ShadowEnabled).IsFalse();
        AssertThat(sun.DirectionalShadowMaxDistance).IsEqual(SunShadowDistance);
        AssertThat(new ClientSettings(_settingsPath).ShadowQuality).IsEqual(ShadowQuality.Off);

        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("Low");

        AssertThat(sun.ShadowEnabled).IsTrue();
        AssertThat(sun.DirectionalShadowMode).IsEqual(DirectionalLight3D.ShadowMode.Parallel2Splits);
        AssertThat(sun.DirectionalShadowMaxDistance).IsEqual(SunShadowDistance);
        AssertThat(new ClientSettings(_settingsPath).ShadowQuality).IsEqual(ShadowQuality.Low);

        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("Medium");

        AssertThat(sun.ShadowEnabled).IsTrue();
        AssertThat(sun.DirectionalShadowMode).IsEqual(DirectionalLight3D.ShadowMode.Parallel4Splits);
        AssertThat(sun.DirectionalShadowMaxDistance).IsEqual(SunShadowDistance);
        AssertThat(new ClientSettings(_settingsPath).ShadowQuality).IsEqual(ShadowQuality.Medium);

        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("High");

        AssertThat(sun.ShadowEnabled).IsTrue();
        AssertThat(sun.DirectionalShadowMode).IsEqual(DirectionalLight3D.ShadowMode.Parallel4Splits);
        AssertThat(sun.DirectionalShadowMaxDistance).IsEqual(SunShadowDistance);
        AssertThat(new ClientSettings(_settingsPath).ShadowQuality).IsEqual(ShadowQuality.High);
    }

    [TestCase]
    public async Task A_map_that_loads_after_a_shadow_quality_change_uses_the_level()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        PressAltKey(world, Key.O);
        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("Low");
        await SwitchMap(world, EnterOnShip(OtherMapName, OtherMapPlayerId, OtherMapShipId, OtherMapPosition));

        AssertThat(world.Map.Sun.ShadowEnabled).IsTrue();
        AssertThat(world.Map.Sun.DirectionalShadowMode).IsEqual(DirectionalLight3D.ShadowMode.Parallel2Splits);

        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("Off");

        var entered = EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition);
        _router.GoToWorld(new WorldPayload(entered));
        await WaitForFrames(SceneChangeFrames);

        var nextWorld = (WorldScene)_tree.CurrentScene;
        await WaitForPlacement(nextWorld, null, entered.MapName);

        AssertThat(nextWorld).IsNotSame(world);
        AssertThat(nextWorld.Map.Sun.ShadowEnabled).IsFalse();
        AssertThat(nextWorld.Map.Sun.DirectionalShadowMaxDistance).IsEqual(SunShadowDistance);
    }

    [TestCase]
    public async Task Shadow_quality_off_on_the_graphics_tab_turns_the_shadows_of_the_characters_in_view_off_and_back_on()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(0f, 1.5f));
        var characters = new[] { world.Player!, stranger };

        AssertThat(characters.SelectMany(BodyMeshes).Select(mesh => mesh.CastShadow).Distinct())
            .ContainsExactly(GeometryInstance3D.ShadowCastingSetting.On);

        PressAltKey(world, Key.O);
        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("Off");

        AssertThat(characters.SelectMany(BodyMeshes).Select(mesh => mesh.CastShadow).Distinct())
            .ContainsExactly(GeometryInstance3D.ShadowCastingSetting.Off);

        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("Low");

        AssertThat(characters.SelectMany(BodyMeshes).Select(mesh => mesh.CastShadow).Distinct())
            .ContainsExactly(GeometryInstance3D.ShadowCastingSetting.On);
    }

    [TestCase]
    public async Task A_graphics_preset_on_the_graphics_tab_sets_the_sun_and_the_shadows_of_the_characters_in_view()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var stranger = await AddStranger(world, StartPosition + new System.Numerics.Vector2(0f, 1.5f));
        var characters = new[] { world.Player!, stranger };
        var sun = world.Map.Sun;

        PressAltKey(world, Key.O);
        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("Off");
        world.SettingsWindow.GraphicsTab.PresetDropdown.Choose("Low");

        AssertThat(sun.ShadowEnabled).IsTrue();
        AssertThat(sun.DirectionalShadowMode).IsEqual(DirectionalLight3D.ShadowMode.Parallel2Splits);
        AssertThat(characters.SelectMany(BodyMeshes).Select(mesh => mesh.CastShadow).Distinct())
            .ContainsExactly(GeometryInstance3D.ShadowCastingSetting.On);

        world.SettingsWindow.GraphicsTab.PresetDropdown.Choose("High");

        AssertThat(sun.ShadowEnabled).IsTrue();
        AssertThat(sun.DirectionalShadowMode).IsEqual(DirectionalLight3D.ShadowMode.Parallel4Splits);
        AssertThat(characters.SelectMany(BodyMeshes).Select(mesh => mesh.CastShadow).Distinct())
            .ContainsExactly(GeometryInstance3D.ShadowCastingSetting.On);
        AssertThat(GraphicsSettings.FindPreset(new ClientSettings(_settingsPath)))
            .IsEqual(GraphicsPreset.High);
    }

    [TestCase]
    public async Task A_character_and_its_mount_that_appear_after_shadow_quality_off_cast_no_shadows()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var equipment = new int[EquipmentSlotCount];

        PressAltKey(world, Key.O);
        world.SettingsWindow.GraphicsTab.ShadowQualityDropdown.Choose("Off");

        equipment[(int)EquipmentSlot.Mount] = CuddlyLambMountItemId;
        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with
        {
            Look = new CharacterLook(0, equipment),
        }, SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => stranger.IsBodyShown && MountMeshes(stranger).Any());

        AssertThat(BodyMeshes(stranger).Concat(MountMeshes(stranger)).Select(mesh => mesh.CastShadow).Distinct())
            .ContainsExactly(GeometryInstance3D.ShadowCastingSetting.Off);
    }

    [TestCase]
    public async Task A_window_key_does_nothing_while_the_game_menu_is_open()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        PressKey(world, Key.Escape);
        PressAltKey(world, Key.E);

        AssertThat(world.GameMenu.IsOpen).IsTrue();
        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_window_key_does_nothing_while_the_loading_screen_shows()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        world.LoadingScreen.Show();
        PressAltKey(world, Key.E);

        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_window_key_does_nothing_after_a_log_out_confirm()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var viewport = world.GetViewport();

        PressKey(world, Key.Escape);
        world.GameMenu.LogOutItem.EmitSignal(BaseButton.SignalName.Pressed);
        world.GameMenu.Confirmation.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        viewport.PushInput(new InputEventKey { Keycode = Key.E, AltPressed = true, Pressed = true });

        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();

        await WaitForFrames(SceneChangeFrames);
    }

    [TestCase]
    public async Task Alt_shift_e_does_not_open_the_inventory()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        world.GetViewport().PushInput(new InputEventKey
        {
            Keycode = Key.E, AltPressed = true, ShiftPressed = true, Pressed = true,
        });

        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();
    }

    [TestCase]
    public async Task Ctrl_a_picks_up_the_ground_items_and_does_not_open_the_character_info_window()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(new GroundItemAppearedEvent(GroundAppleWorldId, GroundAppleHandle, AppleItemId,
            StartPosition + new System.Numerics.Vector2(1f, 0f), 0, 1, GroundItemAppearType.Natural, 0, null));

        world.GetViewport().PushInput(new InputEventKey { Keycode = Key.A, CtrlPressed = true, Pressed = true });

        AssertThat(_connection.Sent.OfType<PickUpItemCommand>().Select(command => command.ItemWorldId))
            .ContainsExactly(GroundAppleWorldId);
        AssertThat(world.Hud.CharacterInfoWindow.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_quest_log_key_opens_the_quest_log_and_asks_for_the_selected_quest()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(ListedQuests(721, 726));
        var sentCount = _connection.Sent.OfType<SyncQuestDetailsCommand>().Count();

        PressAltKey(world, Key.Q);

        AssertThat(world.Hud.QuestWindow.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<SyncQuestDetailsCommand>().Skip(sentCount)
            .Select(command => command.QuestId)).ContainsExactly(721);
    }

    [TestCase("CharacterButton", "CharacterInfoWindow")]
    [TestCase("InventoryButton", "InventoryWindow")]
    [TestCase("SkillsButton", "SkillWindow")]
    [TestCase("QuestsButton", "QuestWindow")]
    [TestCase("MapButton", "MapWindow")]
    public async Task A_click_on_a_window_bar_button_opens_its_window_and_a_second_click_closes_it(string buttonName,
        string windowName)
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var window = world.Hud.GetNode<WindowFrame>(windowName);

        await ClickWindowBarButton(world, buttonName);

        AssertThat(window.Visible).IsTrue();

        await ClickWindowBarButton(world, buttonName);

        AssertThat(window.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_window_key_and_a_window_bar_click_close_the_window_that_the_other_opened()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await ClickWindowBarButton(world, "InventoryButton");
        PressAltKey(world, Key.E);

        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();

        PressAltKey(world, Key.E);
        await ClickWindowBarButton(world, "InventoryButton");

        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_window_bar_button_stays_pressed_while_its_window_is_open()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var button = world.Hud.WindowBar.GetNode<Button>("InventoryButton");

        PressAltKey(world, Key.E);

        AssertThat(button.ButtonPressed).IsTrue();

        PressKey(world, Key.Escape);

        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();
        AssertThat(button.ButtonPressed).IsFalse();
    }

    [TestCase]
    public async Task A_window_bar_click_does_nothing_while_the_game_menu_is_open()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        PressKey(world, Key.Escape);
        await ClickWindowBarButton(world, "InventoryButton");

        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();
        AssertThat(world.Hud.WindowBar.GetNode<Button>("InventoryButton").ButtonPressed).IsFalse();
    }

    [TestCase]
    public async Task A_window_bar_click_does_nothing_while_the_loading_screen_shows()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        world.LoadingScreen.Show();
        await ClickWindowBarButton(world, "InventoryButton");

        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_window_bar_click_does_nothing_after_a_log_out_confirm()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var viewport = world.GetViewport();

        await WaitForFrames(LayoutFrames);

        var center = Center(world.Hud.WindowBar.GetNode<Control>("InventoryButton"));

        PressKey(world, Key.Escape);
        world.GameMenu.LogOutItem.EmitSignal(BaseButton.SignalName.Pressed);
        world.GameMenu.Confirmation.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        viewport.PushInput(MouseButtonAt(center, isPressed: true), true);
        viewport.PushInput(MouseButtonAt(center, isPressed: false), true);

        AssertThat(world.Hud.InventoryWindow.Visible).IsFalse();

        await WaitForFrames(SceneChangeFrames);
    }

    [TestCase]
    public async Task A_click_on_the_game_menu_button_opens_the_game_menu_while_a_window_is_open()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        PressAltKey(world, Key.E);
        await ClickWindowBarButton(world, "GameMenuButton");

        AssertThat(world.GameMenu.IsOpen).IsTrue();
        AssertThat(world.Hud.InventoryWindow.Visible).IsTrue();
    }

    [TestCase]
    public async Task A_click_on_the_window_bar_does_not_walk()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, LandPosition));

        await WaitUntil(() => world.Player!.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);
        await ClickControl(world, world.Hud.WindowBar.GetNode<Control>("SkillsButton"));

        AssertThat(world.Hud.SkillWindow.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<MoveCommand>()).IsEmpty();
    }

    private static string WithPlatformAltName(string tooltip)
    {
        return OS.GetName() == "macOS" ? tooltip.Replace("Alt+", "Option+") : tooltip;
    }

    [TestCase("CharacterButton", "Character (Alt+A)")]
    [TestCase("InventoryButton", "Inventory (Alt+E)")]
    [TestCase("SkillsButton", "Skills (Alt+S)")]
    [TestCase("QuestsButton", "Quests (Alt+Q)")]
    [TestCase("MapButton", "Map (Alt+W)")]
    [TestCase("GuildButton", "Guild (Alt+C)")]
    [TestCase("GameMenuButton", "Game menu (Esc)")]
    public async Task A_window_bar_tooltip_shows_the_window_name_and_its_key(string buttonName, string tooltip)
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        AssertThat(world.Hud.WindowBar.GetNode<Control>(buttonName).TooltipText).IsEqual(WithPlatformAltName(tooltip));
    }

    [TestCase]
    public async Task A_language_change_rebuilds_the_window_bar_tooltip_from_the_input_bindings()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var boundEvents = InputMap.ActionGetEvents(InventoryAction);

        InputMap.ActionEraseEvents(InventoryAction);
        InputMap.ActionAddEvent(InventoryAction, new InputEventKey { Keycode = Key.Escape, AltPressed = true });

        try
        {
            _localizer.Select("en");

            AssertThat(world.Hud.WindowBar.GetNode<Control>("InventoryButton").TooltipText)
                .IsEqual(WithPlatformAltName("Inventory (Alt+Esc)"));
        }
        finally
        {
            InputMap.ActionEraseEvents(InventoryAction);

            foreach (var boundEvent in boundEvents)
            {
                InputMap.ActionAddEvent(InventoryAction, boundEvent);
            }
        }
    }

    [TestCase]
    public async Task The_help_and_friend_places_of_the_window_bar_are_hidden()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        AssertThat(world.Hud.WindowBar.GetNode<Control>("HelpButton").Visible).IsFalse();
        AssertThat(world.Hud.WindowBar.GetNode<Control>("FriendButton").Visible).IsFalse();
    }

    [TestCase]
    public async Task The_quests_button_opens_the_quest_log_and_asks_for_the_selected_quest()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        _connection.Publish(ListedQuests(721, 726));
        var sentCount = _connection.Sent.OfType<SyncQuestDetailsCommand>().Count();

        await ClickWindowBarButton(world, "QuestsButton");

        AssertThat(world.Hud.QuestWindow.Visible).IsTrue();
        AssertThat(_connection.Sent.OfType<SyncQuestDetailsCommand>().Skip(sentCount)
            .Select(command => command.QuestId)).ContainsExactly(721);
    }

    [TestCase]
    public async Task The_guild_button_asks_for_the_guild_and_stays_pressed_while_its_window_is_open()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var button = world.Hud.WindowBar.GetNode<Button>("GuildButton");

        _connection.Publish(new CharacterGuildChangedEvent(StartPlayerId, 5, "Crew", "Yarr", 2));
        await ClickWindowBarButton(world, "GuildButton");

        AssertThat(_connection.Sent.OfType<ListGuildApplicantsCommand>()).HasSize(1);
        AssertThat(button.ButtonPressed).IsFalse();

        ShowGuildDetails();

        AssertThat(world.Hud.GuildWindow.Visible).IsTrue();
        AssertThat(button.ButtonPressed).IsTrue();

        await ClickWindowBarButton(world, "GuildButton");

        AssertThat(world.Hud.GuildWindow.Visible).IsFalse();
        AssertThat(button.ButtonPressed).IsFalse();
    }

    [TestCase]
    public async Task With_no_guild_the_guild_button_opens_nothing_and_writes_the_reason()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));

        await ClickWindowBarButton(world, "GuildButton");

        AssertThat(LastSystemMessageText(world)).IsEqual("You are not in a guild");
        AssertThat(_connection.Sent.OfType<ListGuildApplicantsCommand>()).IsEmpty();
        AssertThat(world.Hud.WindowBar.GetNode<Button>("GuildButton").ButtonPressed).IsFalse();
    }

    private async Task ClickWindowBarButton(WorldScene world, string buttonName)
    {
        await WaitForFrames(LayoutFrames);

        var center = Center(world.Hud.WindowBar.GetNode<Control>(buttonName));

        world.GetViewport().PushInput(MouseButtonAt(center, isPressed: true), true);
        world.GetViewport().PushInput(MouseButtonAt(center, isPressed: false), true);
    }

    private static void PressAltKey(WorldScene world, Key key)
    {
        world.GetViewport().PushInput(new InputEventKey { Keycode = key, AltPressed = true, Pressed = true });
    }

    private static void CtrlClickMouse(WorldScene world, Vector2 position)
    {
        ClickMouse(world, position, isPressed: true, isCtrlPressed: true);
        ClickMouse(world, position, isPressed: false, isCtrlPressed: true);
    }

    private Character AddNpc(WorldScene world, System.Numerics.Vector2 position)
    {
        _connection.Publish(new CharacterAppearedEvent(world.Player!.State with
        {
            WorldId = NpcId, ControlType = CharacterControlType.Npc, Name = "Trader", OwnerId = 0,
            Position = position,
        }, SeeType.New, null));

        return world.CharacterRegistry.Find(NpcId)!;
    }

    private async Task HoldCtrl(bool isPressed)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Ctrl, Pressed = isPressed });

        await WaitForFrames(1);
    }

    private static Vector2 PointAtGround(WorldScene world, System.Numerics.Vector2 mapPoint)
    {
        return world.Camera.UnprojectPosition(world.WorldRoot.ToGlobal(
            world.Map.Grid.GroundPointAt(new Vector2(mapPoint.X, mapPoint.Y) + InsideTileOffset)));
    }

    private void EndCast(int skillId, System.Numerics.Vector2 position)
    {
        _connection.Publish(new CharacterMovedEvent(StartPlayerId, [position, position], MoveStates.InRange, null));
        _connection.Publish(new CharacterCastEvent(StartPlayerId, CastFightId, skillId, TimeSpan.Zero, StartPlayerId,
            null, FightStates.Stop, new ChangedAttributes(), []));
    }

    private async Task<WorldScene> EnterWithArmedSkill()
    {
        var world = await EnterWorld(Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartPlayerId,
            [BagSkillAt(BreakArmorSkillId, 1)]));

        ToggleSkillWindow(world);
        DoubleClickRow(world, BreakArmorSkillId);
        ToggleSkillWindow(world);
        world.PlayerController._Process(0);

        AssertThat(world.PlayerAttack.ArmedSkill.Skill?.Id).IsEqual(BreakArmorSkillId);
        AssertThat(_cursorService.IsHolding).IsTrue();

        return world;
    }

    private static void ToggleSkillWindow(WorldScene world)
    {
        world.GetViewport().PushInput(new InputEventAction { Action = SkillWindowAction, Pressed = true });
    }

    private static void DoubleClickRow(WorldScene world, int skillId)
    {
        world.Hud.SkillWindow.Rows.GetChildren().OfType<SkillRow>()
            .Single(row => row.Visible && row.Skill.Id == skillId)
            .EmitSignal(Control.SignalName.GuiInput, new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = true, DoubleClick = true,
            });
    }

    private static void ClickRightMouse(WorldScene world, bool isPressed, Vector2 position = default)
    {
        world.PlayerController._UnhandledInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Right, Pressed = isPressed, Position = position, GlobalPosition = position,
        });
    }

    private static BagSkill BagSkillAt(int skillId, int level)
    {
        return new BagSkill(skillId, true, level, 0, 0, 0, 0f, CastArea.None);
    }

    private static void AssertOnlyShipInWorld(WorldScene world, uint shipId, System.Numerics.Vector2 position)
    {
        var ship = world.CharacterRegistry.Find(shipId)!;

        AssertCharactersInWorld(world, shipId);
        AssertThat(world.Nameplates.GetChildren().OfType<Nameplate>()).ContainsExactly(ship.Nameplate);
        AssertThat(world.Player!.IsInsideTree()).IsFalse();
        AssertThat(ship.Motion.MapPosition).IsEqual(new Vector2(position.X, position.Y));
        AssertThat(ship.Motion.IsMoving).IsFalse();
        AssertThat(world.Hud.ShipFrame.Visible).IsTrue();
        AssertThat(world.Hud.ShipFrame.NameLabel.Text).IsEqual(ShipName);
        AssertThat(world.Hud.PlayerFrame.NameLabel.Text).IsEqual(PlayerName);
    }

    private static int[] ListStateIds(Character character)
    {
        return character.SkillStates.States.Select(state => state.Id).ToArray();
    }

    private static int[] ListIconStateIds(StateIconRow row)
    {
        return row.Icons.Select(icon => icon.State.Id).ToArray();
    }

    private static bool AreIconsShown(StateIconRow row, int count)
    {
        return row.Icons.Count == count && row.Icons.All(icon => icon.Visible);
    }

    private static CharacterState BuildStranger(WorldScene world)
    {
        return world.Player!.State with
        {
            WorldId = StrangerId, Name = StrangerName, OwnerId = StrangerId,
            Position = StartPosition + new System.Numerics.Vector2(3f, 0f),
        };
    }

    private Character AddNearStranger(WorldScene world)
    {
        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with
        {
            Position = StartPosition + new System.Numerics.Vector2(1.5f, 0f),
        }, SeeType.New, null));

        return world.CharacterRegistry.Find(StrangerId)!;
    }

    private static void AssertCharactersInWorld(WorldScene world, params uint[] worldIds)
    {
        AssertThat(world.Characters.GetChildren().OfType<Character>().Select(character => character.State.WorldId))
            .ContainsExactly(worldIds);
    }

    private void AssertMainCharacterDiesWithTitle(WorldScene world, uint worldId, string title)
    {
        _connection.Publish(new CharacterHitEvent(worldId, AttackerId, 0,
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null));

        AssertThat(world.Hud.DeathWindow.Frame.Visible).IsTrue();
        AssertThat(world.Hud.DeathWindow.Frame.TitleLabel.Text).IsEqual(title);
    }

    [TestCase]
    public async Task A_click_on_a_window_bar_button_plays_the_click()
    {
        var world = await EnterWorldWithAudio();

        world.Hud.WindowBar.GameMenuButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_audio!.PlayingSounds).ContainsExactly(AudioSystem.ClickSound);
    }

    [TestCase]
    public async Task A_click_on_a_bag_slot_or_on_the_ground_plays_no_click()
    {
        var world = await EnterWorldWithAudio();

        ClickBagCell(world, 0);
        ClickGround(world, StartPosition + new System.Numerics.Vector2(2f, 0f));

        AssertThat(_audio!.PlayingSounds).IsEmpty();
    }

    [TestCase]
    public async Task A_level_up_of_the_player_plays_the_level_up_sound()
    {
        await EnterWorldWithAudio();

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Level = 2 }));

        AssertThat(_audio!.PlayingSounds).ContainsExactly(AudioSystem.LevelUpSound);
    }

    [TestCase]
    public async Task A_level_in_the_first_attribute_sync_plays_no_sound()
    {
        await EnterWorldWithAudio();

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Initial,
            new ChangedAttributes { Level = 2 }));

        AssertThat(_audio!.PlayingSounds).IsEmpty();
    }

    [TestCase]
    public async Task A_level_up_of_another_character_plays_the_level_up_sound_only_from_a_skill()
    {
        var world = await EnterWorldWithAudio();
        AddNearStranger(world);

        _connection.Publish(new CharacterAttributesChangedEvent(StrangerId, AttributeChangeReason.Combat,
            new ChangedAttributes { Level = 2 }));

        AssertThat(_audio!.PlayingSounds).IsEmpty();

        _connection.Publish(new CharacterAttributesChangedEvent(StrangerId, AttributeChangeReason.SkillState,
            new ChangedAttributes { Level = 3 }));
        _connection.Publish(new CharacterCastEvent(StrangerId, 1, BareHandSkillId, AttackTime, null, null,
            FightStates.None, new ChangedAttributes { Level = 4 }, []));

        AssertThat(_audio.PlayingSounds).ContainsExactly(AudioSystem.LevelUpSound, AudioSystem.LevelUpSound);
    }

    [TestCase]
    public async Task A_rebirth_level_up_of_the_player_plays_the_level_up_sound()
    {
        var world = await EnterWorldWithAudio();
        AddNearStranger(world);

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { RebirthLevel = 1 }));
        _connection.Publish(new CharacterAttributesChangedEvent(StrangerId, AttributeChangeReason.Combat,
            new ChangedAttributes { RebirthLevel = 1, RebirthExperience = 10 }));

        AssertThat(_audio!.PlayingSounds).IsEmpty();

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Combat,
            new ChangedAttributes { RebirthLevel = 2, RebirthExperience = 10 }));

        AssertThat(_audio.PlayingSounds).ContainsExactly(AudioSystem.LevelUpSound);
    }

    [TestCase]
    public async Task A_potion_of_the_player_plays_the_potion_sound()
    {
        var world = await EnterWorldWithAudio();
        AddNearStranger(world);

        _connection.Publish(new CharacterAttributesChangedEvent(StrangerId, AttributeChangeReason.ItemUse,
            new ChangedAttributes { Hp = 90 }));
        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.ItemUse,
            new ChangedAttributes { MaxHp = 120 }));
        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.Regeneration,
            new ChangedAttributes { Hp = 95 }));

        AssertThat(_audio!.PlayingSounds).IsEmpty();

        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.ItemUse,
            new ChangedAttributes { Hp = 100 }));
        _connection.Publish(new CharacterAttributesChangedEvent(StartPlayerId, AttributeChangeReason.ItemUse,
            new ChangedAttributes { Sp = 100 }));

        AssertThat(_audio.PlayingSounds).ContainsExactly(AudioSystem.PotionSound, AudioSystem.PotionSound);
    }

    [TestCase]
    public async Task An_item_pick_or_throw_plays_the_item_sound()
    {
        await EnterWorldWithAudio();

        PublishBagChange(StartPlayerId, BagSyncType.Pick);
        PublishBagChange(StartPlayerId, BagSyncType.Throw);

        AssertThat(_audio!.PlayingSounds)
            .ContainsExactly(AudioSystem.ItemPickOrThrowSound, AudioSystem.ItemPickOrThrowSound);
    }

    [TestCase]
    public async Task A_bag_switch_and_the_other_bag_changes_play_the_bag_sound()
    {
        await EnterWorldWithAudio();

        BagSyncType[] types =
        [
            BagSyncType.Switch, BagSyncType.Unequip, BagSyncType.Trade, BagSyncType.FromNpc, BagSyncType.ToNpc,
            BagSyncType.System, BagSyncType.ForgeSuccess, BagSyncType.ForgeFailure, BagSyncType.Bank,
        ];

        foreach (var type in types)
        {
            PublishBagChange(StartPlayerId, type);
        }

        AssertThat(_audio!.PlayingSounds).ContainsExactly(types.Select(_ => AudioSystem.BagChangeSound).ToArray());
    }

    [TestCase]
    public async Task An_equip_and_the_first_and_attribute_bag_syncs_play_no_sound()
    {
        await EnterWorldWithAudio();

        PublishBagChange(StartPlayerId, BagSyncType.Equip);
        PublishBagChange(StartPlayerId, BagSyncType.Initial);
        PublishBagChange(StartPlayerId, BagSyncType.Attribute);

        AssertThat(_audio!.PlayingSounds).IsEmpty();
    }

    [TestCase]
    public async Task The_cargo_and_the_temporary_bag_play_the_bag_sounds_and_a_bag_of_another_character_does_not()
    {
        var world = await EnterWorldWithAudio(EnterOnShipWithCargo());
        AddNearStranger(world);

        PublishBagChange(StrangerId, BagSyncType.Switch);

        AssertThat(_audio!.PlayingSounds).IsEmpty();

        PublishBagChange(StartShipId, BagSyncType.Switch);
        _connection.Publish(new TemporaryBagChangedEvent(new BagSync(null, []) { Type = BagSyncType.Pick }));

        AssertThat(_audio.PlayingSounds)
            .ContainsExactly(AudioSystem.BagChangeSound, AudioSystem.ItemPickOrThrowSound);
    }

    [TestCase]
    public async Task A_monster_plays_its_death_sound_when_it_dies()
    {
        var world = await EnterWorldWithAudio();
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        await KillByUnseenAttacker(bandit);

        AssertThat(_audio!.PlayingSounds).Contains(BanditDeathSound);
    }

    [TestCase]
    public async Task A_sound_at_14_m_from_the_camera_focus_plays_as_in_the_original()
    {
        var world = await EnterWorldWithAudio();
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(0f, 14f));

        await KillByUnseenAttacker(bandit);

        AssertThat(_audio!.PlayingSounds).Contains(BanditDeathSound);
    }

    [TestCase]
    public async Task A_sound_more_than_14_m_from_the_camera_focus_does_not_play()
    {
        var world = await EnterWorldWithAudio();
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(0f, 14.02f));

        await KillByUnseenAttacker(bandit);

        AssertThat(_audio!.PlayingSounds).NotContains(BanditDeathSound);
    }

    [TestCase]
    public async Task A_triggered_scene_event_plays_its_sound()
    {
        var world = await EnterWorldWithAudio();
        AddPortal(StartPosition + new System.Numerics.Vector2(1f, 0f));

        world.PlayerController.EmitSignal(PlayerController.SignalName.SceneEventClicked, PortalWorldId);

        AssertThat(_connection.Sent.OfType<TriggerSceneEventCommand>().Count()).IsEqual(1);
        AssertThat(_audio!.PlayingSounds).ContainsExactly(PortalSound);
    }

    [TestCase]
    public async Task A_triggered_scene_event_plays_its_effect_on_the_main_character()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var portalKeys = (await TestContent.ServerContent.EffectLibrary.ReadParticleEffect(PortalEffect))!
            .Systems.SelectMany(system => system.ModelEffect?.SubEffects.SelectMany(subEffect => subEffect.DrawKeys)
                                          ?? [system.DrawKey!.Value])
            .ToHashSet();
        AddPortal(StartPosition + new System.Numerics.Vector2(1f, 0f));
        await WaitForSeconds(OneShotEffectSeconds);
        var running = world.EffectRenderer.Manager.EffectCount;

        world.PlayerController.EmitSignal(PlayerController.SignalName.SceneEventClicked, PortalWorldId);
        await WaitUntil(() => world.EffectRenderer.Manager.EffectCount > running);

        AssertThat(world.EffectRenderer.Manager.EffectCount).IsEqual(running + 1);
        AssertThat(world.EffectRenderer.Manager.Batches.Where(batch => batch.Count > 0).Select(batch => batch.Key))
            .Contains(portalKeys.ToArray());
    }

    [TestCase(PortalSceneEventId, LandPortalBornEffect)]
    [TestCase(SeaPortalSceneEventId, SeaPortalBornEffect)]
    public async Task A_portal_loops_its_born_effect_until_it_goes_out_of_sight(int sceneEventId, string effectName)
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var modelKeys = (await TestContent.ServerContent.EffectLibrary.ReadParticleEffect(effectName))!
            .Systems.SelectMany(system => system.ModelEffect?.SubEffects.SelectMany(subEffect => subEffect.DrawKeys)
                                          ?? [])
            .ToHashSet();
        await WaitForSeconds(OneShotEffectSeconds);
        var running = world.EffectRenderer.Manager.EffectCount;

        AddPortal(StartPosition + new System.Numerics.Vector2(1f, 0f), sceneEventId, PortalItemId);
        await WaitUntil(() => world.EffectRenderer.Manager.EffectCount > running);
        await WaitForSeconds(OneShotEffectSeconds);

        AssertThat(world.EffectRenderer.Manager.EffectCount).IsEqual(running + 1);
        AssertThat(world.EffectRenderer.Manager.Batches.Where(batch => batch.Count > 0).Select(batch => batch.Key))
            .Contains(modelKeys.ToArray());

        _connection.Publish(new GroundItemDisappearedEvent(PortalWorldId));

        AssertThat(world.EffectRenderer.Manager.EffectCount).IsEqual(running);
    }

    [TestCase]
    public async Task A_map_change_ends_the_born_effect_of_a_portal()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        var running = world.EffectRenderer.Manager.EffectCount;

        AddPortal(StartPosition + new System.Numerics.Vector2(1f, 0f), PortalSceneEventId, PortalItemId);
        await WaitUntil(() => world.EffectRenderer.Manager.EffectCount > running);

        var modelKeys = (await TestContent.ServerContent.EffectLibrary.ReadParticleEffect(LandPortalBornEffect))!
            .Systems.SelectMany(system => system.ModelEffect?.SubEffects.SelectMany(subEffect => subEffect.DrawKeys)
                                          ?? [])
            .ToHashSet();

        await SwitchMap(world, EnterOnFoot(OtherMapName, OtherMapPlayerId, OtherMapShipId, OtherMapPosition));
        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.SceneEvents.GetChildCount()).IsEqual(0);
        AssertThat(world.EffectRenderer.Manager.Batches
            .Any(batch => batch.Count > 0 && modelKeys.Contains(batch.Key))).IsFalse();
    }

    [TestCase]
    public async Task A_scene_event_with_no_born_effect_shows_the_model_of_its_ground_item()
    {
        var world = await EnterWorld(EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
        await WaitForSeconds(OneShotEffectSeconds);
        var running = world.EffectRenderer.Manager.EffectCount;

        AddPortal(StartPosition + new System.Numerics.Vector2(1f, 0f), SurveySceneEventId, PortalItemId);

        var marker = world.SceneEvents.GetChildren().OfType<SceneEventMarker>().Single();

        await WaitUntil(() => marker.Body.GetChildCount() > 0);

        AssertThat(marker.Body.GetChildCount()).IsEqual(1);
        AssertThat(world.EffectRenderer.Manager.EffectCount).IsEqual(running);
    }

    [TestCase]
    public async Task A_scene_event_out_of_trigger_range_plays_no_sound_when_the_player_starts_to_walk_to_it()
    {
        var world = await EnterWorldWithAudio();
        AddPortal(StartPosition + new System.Numerics.Vector2(5f, 0f));

        world.PlayerController.EmitSignal(PlayerController.SignalName.SceneEventClicked, PortalWorldId);

        AssertThat(_connection.Sent.OfType<TriggerSceneEventCommand>()).IsEmpty();
        AssertThat(_audio!.PlayingSounds).IsEmpty();
    }

    [TestCase]
    public async Task A_monster_plays_its_breath_when_its_fight_waiting_starts()
    {
        var world = await EnterWorldWithAudio();

        AddMonster(world, BanditId, BanditHandle, "Bandit", StartPosition + new System.Numerics.Vector2(1.5f, 0f));

        AssertThat(_audio!.PlayingSounds).ContainsExactly(BanditBreathSound);
    }

    [TestCase]
    public async Task A_running_monster_plays_its_footstep_at_the_footstep_key_of_its_run()
    {
        var world = await EnterWorldWithAudio();
        var start = StartPosition + new System.Numerics.Vector2(1.5f, 0f);
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit", start);
        var footstepFrame = 0UL;

        await WaitUntil(() => bandit.IsBodyShown);

        bandit.AnimationEvent += (_, name) =>
        {
            if (name == AnimationEvent.Footstep && footstepFrame == 0)
            {
                footstepFrame = Engine.GetProcessFrames();
            }
        };

        _connection.Publish(new CharacterMovedEvent(BanditId, [start, start + new System.Numerics.Vector2(6f, 0f)],
            MoveStates.None, null));
        await WaitUntil(() => _audio!.PlayingSounds.Contains(BanditFootstepSound));

        AssertThat(footstepFrame).IsNotEqual(0UL);
        AssertThat(Engine.GetProcessFrames() - footstepFrame).IsLessEqual(1UL);
    }

    [TestCase]
    public async Task A_mount_plays_its_footstep_when_its_rider_runs()
    {
        var world = await EnterWorldWithAudio();
        var start = StartPosition + new System.Numerics.Vector2(1.5f, 0f);

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with
        {
            Position = start, Look = WearMount(CuddlyLambMountId),
        }, SeeType.New, null));

        var rider = world.CharacterRegistry.Find(StrangerId)!;

        await WaitUntil(() => rider.GetNodeOrNull<Node3D>("Mount") != null && rider.IsBodyShown);

        _connection.Publish(new CharacterMovedEvent(StrangerId, [start, start + new System.Numerics.Vector2(6f, 0f)],
            MoveStates.None, null));
        await WaitUntil(() => _audio!.PlayingSounds.Contains(CuddlyLambFootstepSound));

        AssertThat(_audio!.PlayingSounds).Contains(CuddlyLambFootstepSound);
    }

    [TestCase]
    public async Task A_skill_plays_its_cast_sound_at_the_cast_event_and_its_hit_sound_at_the_impact()
    {
        var world = await EnterWorldWithAudio();
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var hitFrame = 0UL;

        await WaitUntil(() => bandit.IsBodyShown && world.Player!.IsBodyShown);

        bandit.AnimationEvent += (_, name) =>
        {
            if (name == AnimationEvent.Hit && hitFrame == 0)
            {
                hitFrame = Engine.GetProcessFrames();
            }
        };

        _connection.Publish(new CharacterCastEvent(BanditId, FightId, BareHandSkillId, AttackTime, StartPlayerId,
            StartPosition, FightStates.None, new ChangedAttributes(), []));
        _connection.Publish(new CharacterHitEvent(StartPlayerId, BanditId, BareHandSkillId,
            new HitResult(IsDead: false, new ChangedAttributes { Hp = 70 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = FightId });
        await WaitUntil(() => _audio!.PlayingSounds.Contains(BareHandCastSound));

        AssertThat(hitFrame).IsNotEqual(0UL);
        AssertThat(Engine.GetProcessFrames() - hitFrame).IsLessEqual(1UL);
        AssertThat(_audio!.PlayingSounds).Contains(BareHandHitSound);
    }

    [TestCase]
    public async Task A_cast_sound_plays_at_the_caster_and_a_hit_sound_at_the_impact_point()
    {
        var world = await EnterWorldWithAudio();
        var banditPosition = StartPosition + new System.Numerics.Vector2(13f, 0f);
        var impactPoint = StartPosition + new System.Numerics.Vector2(14.5f, 0f);
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit", banditPosition);

        _connection.Publish(new CharacterAppearedEvent(BuildStranger(world) with { Position = impactPoint },
            SeeType.New, null));

        var stranger = world.CharacterRegistry.Find(StrangerId)!;
        var isHitShown = false;

        await WaitUntil(() => bandit.IsBodyShown && stranger.IsBodyShown);

        bandit.AnimationEvent += (_, name) => isHitShown |= name == AnimationEvent.Hit;

        _connection.Publish(new CharacterCastEvent(BanditId, FightId, BareHandSkillId, AttackTime, StrangerId,
            impactPoint, FightStates.None, new ChangedAttributes(), []));
        _connection.Publish(new CharacterHitEvent(StrangerId, BanditId, BareHandSkillId,
            new HitResult(IsDead: false, new ChangedAttributes { Hp = 70 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = FightId });
        await WaitUntil(() => isHitShown);
        await WaitForFrames(1);

        AssertThat(_audio!.PlayingSounds).Contains(BareHandCastSound);
        AssertThat(_audio.PlayingSounds).NotContains(BareHandHitSound);
    }

    [TestCase]
    public async Task A_skill_with_no_target_plays_its_cast_sound()
    {
        var world = await EnterWorldWithAudio();
        var bandit = AddMonster(world, BanditId, BanditHandle, "Bandit",
            StartPosition + new System.Numerics.Vector2(1.5f, 0f));
        var isHitShown = false;

        await WaitUntil(() => bandit.IsBodyShown);

        bandit.AnimationEvent += (_, name) => isHitShown |= name == AnimationEvent.Hit;

        _connection.Publish(new CharacterCastEvent(BanditId, FightId, BareHandSkillId, AttackTime, null,
            StartPosition, FightStates.None, new ChangedAttributes(), []));
        await WaitUntil(() => isHitShown);
        await WaitForFrames(1);

        AssertThat(_audio!.PlayingSounds).Contains(BareHandCastSound);
    }

    private static CharacterLook WearMount(int mountId)
    {
        var equipment = new int[LookSlotCount];

        equipment[(int)EquipmentSlot.Mount] = mountId;

        return new CharacterLook(0, equipment);
    }

    private async Task KillByUnseenAttacker(Character character)
    {
        _connection.Publish(new CharacterHitEvent(character.State.WorldId, AttackerId, 0,
            new HitResult(IsDead: true, new ChangedAttributes { Hp = 0 }), null, isCritical: false,
            isMissed: false, knockBackPosition: null));

        await WaitUntil(() => character.IsDead);
    }

    private async Task<WorldScene> EnterWorldWithAudio(MapEnteredEvent? entered = null)
    {
        _audio = TestAudioSystem.Create();

        return await EnterWorld(entered ?? EnterOnFoot(StartMapName, StartPlayerId, StartShipId, StartPosition));
    }

    private void AddPortal(System.Numerics.Vector2 position, int sceneEventId = PortalSceneEventId,
        int itemId = AppleItemId)
    {
        _connection.Publish(new GroundItemAppearedEvent(PortalWorldId, PortalHandle, itemId, position, 0, 1,
            GroundItemAppearType.Natural, 0, new SceneEvent(sceneEventId, "Portal")));
    }

    private void PublishBagChange(uint worldId, BagSyncType type)
    {
        _connection.Publish(new BagChangedEvent(worldId, new BagSync(null, []) { Type = type }));
    }

    private static MapEnteredEvent EnterOnShip(string mapName, uint playerId, uint shipId,
        System.Numerics.Vector2 position)
    {
        return Enter(mapName, playerId, shipId, position, shipId);
    }

    private static MapEnteredEvent EnterOnShipWithCargo()
    {
        var entered = Enter(StartMapName, StartPlayerId, StartShipId, StartPosition, StartShipId);

        return new MapEnteredEvent(entered.MapName, entered.EnterType, entered.Character, entered.Bag,
            entered.IsBagLocked, entered.Equipment, entered.Ships, entered.MainCharacterId,
            new Dictionary<uint, BagSync>
            {
                [StartShipId] = new BagSync(CargoCapacity, [new BagSlot(0, BuildRum(5))]),
            });
    }

    private static BagItem BuildRum(int count)
    {
        return new BagItem(RumItemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static ShipBuild BuildShipBuild(int bowIndex, int cost)
    {
        return new ShipBuild(ShipTypeName, "Titanic Hull", new ShipBuildPart(bowIndex, $"bow {bowIndex}"),
            new ShipBuildPart(0, "Mobility Engine"), new ShipBuildPart(0, "Cannon"), new ShipBuildPart(0, "Net"),
            new ShipBuildStats(cost, 100, 150, 4286, 400, 0, 78, 2300, 2, 100, 32));
    }

    private static ShipInfo BuildShipInfo(uint shipId)
    {
        return new ShipInfo(shipId, ShipName, "Galley", 10, 20, 50, 60, 70, 100, CargoCapacity);
    }

    private static MapEnteredEvent EnterOnFoot(string mapName, uint playerId, uint shipId,
        System.Numerics.Vector2 position)
    {
        return Enter(mapName, playerId, shipId, position, playerId);
    }

    private static MapEnteredEvent Enter(string mapName, uint playerId, uint shipId, System.Numerics.Vector2 position,
        uint mainCharacterId, IReadOnlyList<BagSkill>? skills = null,
        IReadOnlyDictionary<uint, IReadOnlyList<CharacterSkillState>>? shipSkillStates = null, int gmLevel = 0,
        bool canParty = true, int defaultSkillId = BareHandSkillId)
    {
        var player = new CharacterState(playerId, CharacterControlType.Player, LanceTypeId, PlayerName, position, 0, 0,
            0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, 1,
            PlayerName) { AttackTime = AttackTime, GmLevel = gmLevel };
        var ship = new CharacterState(shipId, CharacterControlType.Player, Ship01TypeId, ShipName, position, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 2400, 2400, 900, 900, 0, 0, 0, 0, 0, 4.8f, null,
            new ShipLook(ShipId, BowPartId, 0), playerId, PlayerName);

        return new MapEnteredEvent(mapName, EnterType.Edge, player, new BagSync(null, []), isBagLocked: false, [],
            [ship], mainCharacterId)
        {
            SkillBag = new SkillBagChangedEvent(playerId, SkillBagSyncType.Initial, defaultSkillId, skills ?? []),
            ShipSkillStates = shipSkillStates ?? new Dictionary<uint, IReadOnlyList<CharacterSkillState>>(),
            CanParty = canParty,
        };
    }

    private static QuestLogListedEvent ListedQuests(params int[] questIds)
    {
        return new QuestLogListedEvent(questIds
            .Select(questId => new QuestLogEntry(questId, QuestLogState.InProgress)).ToList());
    }

    private static int[] PinnedCardIds(WorldScene world)
    {
        return world.Hud.QuestCards.GetChildren().OfType<QuestCard>()
            .Where(card => card.Visible)
            .Select(card => card.QuestId)
            .ToArray();
    }

    private async Task<WorldScene> EnterWorld(MapEnteredEvent entered)
    {
        _cursorService = new WorldCursorService(new CursorSkin());
        _localizer = new Localizer("en");
        _settingsPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        var session = new Session
        {
            CurrentServer = new ServerEntry { Name = "Test", Host = "127.0.0.1", Port = ServerEntry.DefaultPort },
        };
        var settings = new ClientSettings(_settingsPath);
        var mainWindow = AutoFree(new MainWindow())!;
        mainWindow.Setup(settings, _tree.Root, isVsyncDisabledForRun: false, areFpsLimitsIgnored: false);
        _router = new SceneRouter(_tree,
            new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
            Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())), session, _connection,
            TestContent.ServerContent, _cursorService, _localizer, settings, mainWindow,
            new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders), _audio ?? TestAudioSystem.Shared, []);

        _router.GoToWorld(new WorldPayload(entered));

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

    private async Task WaitForSeconds(double seconds)
    {
        var end = Stopwatch.GetTimestamp() + (long)(seconds * Stopwatch.Frequency);

        await WaitUntil(() => Stopwatch.GetTimestamp() > end);
    }

    private async Task WaitForFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    public enum BagItemWindow
    {
        Bank,
        NpcShop,
        Trade,
        Stall,
        Blacksmith,
        Craft,
        SeaTrade,
        BlackMarket,
    }

    private record StartedAction(int Action, double Seconds);

    private record SentHotbarSlot(int Index, HotbarSlot Slot);

    private record SentEquip(int BagSlot, bool IsSecondSlot);

    private record PoseEvent(int Action, string Name, double Seconds);
}
