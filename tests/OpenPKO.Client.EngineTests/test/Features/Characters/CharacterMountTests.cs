using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Rigs;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class CharacterMountTests
{
    private const int LanceTypeId = 1;

    private const int ArgentMapId = 1;

    private const uint PlayerWorldId = 1;

    private const uint StrangerWorldId = 2;

    private const int SlotCount = 34;

    private const int CuddlyLambMount = 9501;

    private const int RebirthWings = 128;

    private const int FlyingWingEnergy = 954;

    private const int WingDurability = 100;

    private const int LanceRiderAction = 30;

    private const int WaitingAction = 1;

    private const int FightWaitingAction = 4;

    private const int FlyWaitingAction = 42;

    private const int AttackAction = 7;

    private const float LanceHeight = 2.599f;

    private const float HeightTolerance = 0.001f;

    private const string MountName = "Mount";

    private const string MountBodyPath = "Mount/Body";

    private const double BodySecondsLimit = 60;

    private static readonly TimeSpan HitWaitLimit = TimeSpan.FromSeconds(1.5);

    private Node3D _characterRoot = null!;

    [BeforeTest]
    public void AddCharacterRoot()
    {
        _characterRoot = AutoFree(new Node3D())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_characterRoot);
    }

    [TestCase]
    public async Task Equipped_mount_carries_the_rider_in_its_seat_pose_off_the_ground()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(Wear());
        var character = await AddShown(registry, state);
        var groundHeight = character.GlobalPosition.Y;
        var fired = RecordBegunActions(character);

        character.ChangeLook(Wear(mountId: CuddlyLambMount));

        var mount = await WaitForMountBody(character);

        AssertThat(mount.Visible).IsTrue();
        AssertThat(fired).Contains(LanceRiderAction);
        AssertThat(character.RideHeight).IsNotEqual(0f);
        AssertThat(character.GlobalPosition.Y).IsEqualApprox(groundHeight + character.RideHeight, HeightTolerance);
        AssertThat(mount.GlobalPosition.Y).IsEqualApprox(groundHeight, HeightTolerance);
    }

    [TestCase]
    public async Task Removed_mount_item_removes_the_mount_and_puts_the_rider_on_the_ground_in_the_waiting_pose()
    {
        var registry = await CreateRegistry();
        var character = await AddShown(registry, CreatePlayerState(Wear(mountId: CuddlyLambMount)));

        await WaitForMountBody(character);

        var fired = RecordBegunActions(character);

        character.ChangeLook(Wear());
        await WaitForFrames(2);

        AssertThat(character.GetNodeOrNull(MountName)).IsNull();
        AssertThat(character.RideHeight).IsEqual(0f);
        AssertThat(fired).ContainsExactly(FightWaitingAction);
    }

    [TestCase]
    public async Task Attack_hides_the_mount_and_puts_the_rider_on_the_ground_until_the_rider_waits_again()
    {
        var registry = await CreateRegistry();
        var character = await AddShown(registry, CreatePlayerState(Wear(mountId: CuddlyLambMount)));
        var mount = await WaitForMountBody(character);
        var groundHeight = mount.GlobalPosition.Y;

        character.Swing(AttackAction, PlayMode.Once, TimeSpan.FromSeconds(1), 0f);

        AssertThat(mount.Visible).IsFalse();
        AssertThat(character.RideHeight).IsEqual(0f);
        AssertThat(character.GlobalPosition.Y).IsEqualApprox(groundHeight, HeightTolerance);
        AssertThat(character.HeadMark.GlobalPosition.Y)
            .IsEqualApprox(groundHeight + LanceHeight + 0.6f, HeightTolerance);

        character.EndSwing();
        await WaitForFrames(1);

        AssertThat(mount.Visible).IsTrue();
        AssertThat(character.RideHeight).IsNotEqual(0f);
    }

    [TestCase]
    public async Task Npc_with_a_mount_item_has_no_mount()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(Wear(mountId: CuddlyLambMount)) with
        {
            ControlType = CharacterControlType.Npc,
        };
        var character = await AddShown(registry, state);

        AssertThat(character.GetNodeOrNull(MountName)).IsNull();
    }

    [TestCase]
    public async Task Player_killing_state_removes_the_mount_until_it_ends()
    {
        var registry = await CreateRegistry();
        var character = await AddShown(registry, CreatePlayerState(Wear(mountId: CuddlyLambMount)));

        await WaitForMountBody(character);

        character.ChangePlayerKilling(PlayerKillingFlags.Own);
        await WaitForFrames(1);

        AssertThat(character.GetNodeOrNull(MountName)).IsNull();
        AssertThat(character.RideHeight).IsEqual(0f);

        character.ChangePlayerKilling(PlayerKillingFlags.None);

        AssertThat(character.GetNodeOrNull(MountName)).IsNotNull();
    }

    [TestCase]
    public async Task Hidden_mounts_setting_removes_the_mounts_of_all_players_and_adds_them_again_when_shown()
    {
        var registry = await CreateRegistry();
        var player = await AddShown(registry, CreatePlayerState(Wear(mountId: CuddlyLambMount)));
        var stranger = await AddShown(registry,
            CreatePlayerState(Wear(mountId: CuddlyLambMount), StrangerWorldId));
        var fired = RecordBegunActions(player);

        registry.ChangeMountsShown(false);
        await WaitForFrames(1);

        AssertThat(player.GetNodeOrNull(MountName)).IsNull();
        AssertThat(stranger.GetNodeOrNull(MountName)).IsNull();
        AssertThat(fired).ContainsExactly(FightWaitingAction);

        registry.ChangeMountsShown(true);

        AssertThat(player.GetNodeOrNull(MountName)).IsNotNull();
        AssertThat(stranger.GetNodeOrNull(MountName)).IsNotNull();

        var added = await AddShown(registry,
            CreatePlayerState(Wear(mountId: CuddlyLambMount), StrangerWorldId + 1));

        AssertThat(added.GetNodeOrNull(MountName)).IsNotNull();
    }

    [TestCase]
    public async Task Character_with_flying_wings_flies_in_the_fly_pose_with_a_higher_head_mark()
    {
        var registry = await CreateRegistry();
        var character = await AddShown(registry, CreatePlayerState(Wear()));
        var fired = RecordBegunActions(character);

        character.ChangeLook(Wear(wingEnergy: FlyingWingEnergy));
        await WaitForBegin(fired, FlyWaitingAction);

        AssertThat(character.IsFlying).IsTrue();
        AssertThat(fired).ContainsExactly(FlyWaitingAction);
        AssertThat(character.Nameplate.IsFlying).IsTrue();
        AssertThat(character.HeadMark.Position.Y).IsEqualApprox((LanceHeight * 1.3f) + 0.6f, HeightTolerance);

        character.ChangeLook(Wear());

        AssertThat(character.IsFlying).IsFalse();
        AssertThat(character.HeadMark.Position.Y).IsEqualApprox(LanceHeight + 0.6f, HeightTolerance);
    }

    [TestCase]
    public async Task Look_with_no_energy_data_keeps_the_flight_state()
    {
        var registry = await CreateRegistry();
        var character = await AddShown(registry, CreatePlayerState(Wear(wingEnergy: FlyingWingEnergy)));
        var look = character.State.Look!;

        character.ChangeLook(new CharacterLook(look.HairId, look.EquipmentIds, durabilities: look.Durabilities));

        AssertThat(character.IsFlying).IsTrue();
    }

    [TestCase]
    public async Task Mount_keeps_a_rider_with_flying_wings_on_the_mount_and_hidden_mounts_let_the_rider_fly()
    {
        var registry = await CreateRegistry();
        var character = await AddShown(registry,
            CreatePlayerState(Wear(mountId: CuddlyLambMount, wingEnergy: FlyingWingEnergy)));

        AssertThat(character.IsFlying).IsFalse();
        AssertThat(character.GetNodeOrNull(MountName)).IsNotNull();

        var fired = RecordBegunActions(character);

        registry.ChangeMountsShown(false);

        AssertThat(character.IsFlying).IsTrue();
        AssertThat(fired).ContainsExactly(FlyWaitingAction);
        AssertThat(character.HeadMark.Position.Y).IsEqualApprox((LanceHeight * 1.3f) + 0.6f, HeightTolerance);
    }

    private static CharacterLook Wear(int mountId = 0, int wingEnergy = 0)
    {
        var equipment = new int[SlotCount];
        var durabilities = new int[SlotCount];
        var energies = new int[SlotCount];

        equipment[(int)EquipmentSlot.Mount] = mountId;

        if (wingEnergy != 0)
        {
            equipment[(int)EquipmentSlot.Wings] = RebirthWings;
            durabilities[(int)EquipmentSlot.Wings] = WingDurability;
            energies[(int)EquipmentSlot.Wings] = wingEnergy;
        }

        return new CharacterLook(0, equipment, durabilities: durabilities, energies: energies);
    }

    private static CharacterState CreatePlayerState(CharacterLook look, uint worldId = PlayerWorldId)
    {
        return new CharacterState(worldId, CharacterControlType.Player, LanceTypeId, "Tester",
            default, 0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0,
            0, 0, 4.8f, look, null, worldId, "Tester");
    }

    private static List<int> RecordBegunActions(Character character)
    {
        var begun = new List<int>();

        character.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin)
            {
                begun.Add(action);
            }
        };

        return begun;
    }

    private static async Task WaitForBegin(List<int> begun, int action)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (!begun.Contains(action) && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }
    }

    private static async Task<Character> AddShown(CharacterRegistry registry, CharacterState state)
    {
        var character = registry.Add(state, state);
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (!character.IsBodyShown && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }

        AssertThat(character.IsBodyShown).OverrideFailureMessage(
            $"the body of {state.Name} did not show in {BodySecondsLimit} s").IsTrue();

        return character;
    }

    private static async Task<Node3D> WaitForMountBody(Character character)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (character.GetNodeOrNull<Node3D>(MountBodyPath) is not { } body
               || body.FindChildren("*", nameof(MeshInstance3D), owned: false).Count == 0)
        {
            AssertThat(Stopwatch.GetTimestamp() < deadline).OverrideFailureMessage(
                $"the mount of {character.State.Name} did not show in {BodySecondsLimit} s").IsTrue();

            await WaitForFrames(1);
        }

        await WaitForFrames(2);

        return character.GetNode<Node3D>(MountName);
    }

    private static async Task WaitForFrames(int count)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task<CharacterRegistry> CreateRegistry()
    {
        var content = TestContent.ServerContent;
        var tables = content.TableReader;
        var source = content.ContentRoot.Source;
        var mapEntry = new MapLookup(await tables.ReadMaps(), source).FindById(ArgentMapId);
        var nameplates = AutoFree(new NameplateLayer
        {
            NameplateScene = GD.Load<PackedScene>("res://Features/Characters/Nameplate.tscn"),
        })!;
        var camera = AutoFree(new FollowCamera())!;

        _characterRoot.AddChild(camera);
        _characterRoot.AddChild(nameplates);
        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
        nameplates.Setup(camera, new InputGate(), new Localizer("en"));

        var effectRenderer = new EffectRenderer();

        effectRenderer.Setup(content.TextureCache, content.ModelFactory, content.EffectLibrary, tables);
        _characterRoot.AddChild(effectRenderer);

        return new CharacterRegistry(_characterRoot, nameplates, await tables.ReadCharacters(), content.ModelFactory,
            content.TextureCache, await tables.ReadRigs(), await tables.ReadItems(),
            await tables.ReadRefineEffects(), await tables.ReadGems(), await tables.ReadShips(),
            await tables.ReadShipParts(),
            new MapGrid(await new MapReader(source).Open(mapEntry.MapPath), chunkCacheCapacity: 64),
            effectRenderer, new HitQueue(TimeProvider.System, HitWaitLimit), await tables.ReadSkillStates(),
            new PositionalSound(TestAudioSystem.Shared, camera, _characterRoot));
    }

}
