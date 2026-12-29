using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.SkillStates;

[TestSuite]
[RequireGodotRuntime]
public class SkillStateLookTests
{
    private const string MapName = "garner";

    private const uint PlayerId = 1;

    private const uint ShipId = 2;

    private const uint StrangerId = 21;

    private const uint BanditId = 31;

    private const int LanceTypeId = 1;

    private const int Ship01TypeId = 301;

    private const int BanditTypeId = 93;

    private const int BareHandSkillId = 25;

    private const int FightId = 1;

    private const int StealthStateId = 43;

    private const int ShadowSlashStateId = 45;

    private const int EnergyShieldStateId = 83;

    private const int TornadoStateId = 86;

    private const string EnergyShieldEffect = "barrierh";

    private const double LoadSecondsLimit = 120;

    private const int SceneChangeFrames = 2;

    private const float HiddenTransparency = 0.5f;

    private const float Tolerance = 0.01f;

    private const string BodyName = "Body";

    private const float SwayAngle = 0.01f;

    private const float MaximumSwayAngle = 0.11f;

    private static readonly System.Numerics.Vector2 StartPosition = new(2300f, 2900f);

    private static readonly TimeSpan AttackTime = TimeSpan.FromMilliseconds(1000);

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private FakeServerConnection _connection = null!;

    private SceneRouter _router = null!;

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
    public async Task A_state_effect_starts_at_the_hit_of_its_state_keeps_through_a_level_change_and_stops_when_it_goes()
    {
        var world = await EnterWorld();
        var shieldKeys = (await TestContent.ServerContent.EffectLibrary.ReadParticleEffect(EnergyShieldEffect))!
            .Systems.SelectMany(system => system.ModelEffect?.SubEffects.SelectMany(subEffect => subEffect.DrawKeys)
                                          ?? [system.DrawKey!.Value])
            .ToHashSet();

        bool IsShieldDrawn() => world.EffectRenderer.Manager.Batches
            .Any(batch => batch.Count > 0 && shieldKeys.Contains(batch.Key));

        await AddCharacter(world, BanditId, CharacterControlType.Monster, BanditTypeId, "Bandit");

        AssertThat(IsShieldDrawn()).IsFalse();

        _connection.Publish(new CharacterCastEvent(BanditId, FightId, BareHandSkillId, AttackTime, PlayerId,
            StartPosition, FightStates.None, new ChangedAttributes(), []));
        _connection.PublishHitWithStates(PlayerId, BanditId, BareHandSkillId, FightId,
            [new CharacterSkillState(EnergyShieldStateId, 1)]);

        await WaitUntil(IsShieldDrawn);

        AssertThat(world.Player!.SkillStates.Find(EnergyShieldStateId)).IsNotNull();
        AssertThat(IsShieldDrawn()).IsTrue();

        _connection.PublishStateList(PlayerId,
            new CharacterSkillState(EnergyShieldStateId, 2, TimeSpan.FromSeconds(30)));

        await WaitForFrames(SceneChangeFrames);

        AssertThat(world.Player.SkillStates.Find(EnergyShieldStateId)!.Level).IsEqual(2);
        AssertThat(IsShieldDrawn()).IsTrue();

        _connection.PublishStateList(PlayerId);

        await WaitUntil(() => !IsShieldDrawn());

        AssertThat(IsShieldDrawn()).IsFalse();
    }

    [TestCase]
    public async Task A_hidden_state_makes_the_main_character_half_transparent_until_it_goes()
    {
        var world = await EnterWorld();
        var player = world.Player!;

        _connection.PublishStateList(PlayerId, new CharacterSkillState(StealthStateId, 1, TimeSpan.FromSeconds(30)));

        await WaitForFrames(SceneChangeFrames);

        AssertTransparency(player, HiddenTransparency);

        _connection.PublishStateList(PlayerId);

        await WaitForFrames(SceneChangeFrames);

        AssertTransparency(player, 0f);
    }

    [TestCase]
    public async Task A_hidden_state_makes_another_player_half_transparent()
    {
        var world = await EnterWorld();
        var stranger = await AddCharacter(world, StrangerId, CharacterControlType.Player, LanceTypeId, "Drifter");

        _connection.PublishStateList(StrangerId, new CharacterSkillState(StealthStateId, 1));

        await WaitForFrames(SceneChangeFrames);

        AssertTransparency(stranger, HiddenTransparency);
    }

    [TestCase]
    public async Task Energy_shield_shows_the_sp_bar_on_the_plate_of_another_player_until_it_goes()
    {
        var world = await EnterWorld();
        var stranger = await AddCharacter(world, StrangerId, CharacterControlType.Player, LanceTypeId, "Drifter");

        AssertThat(stranger.Nameplate.IsSpBarShown).IsFalse();

        _connection.PublishStateList(StrangerId, new CharacterSkillState(EnergyShieldStateId, 1));

        await WaitForFrames(SceneChangeFrames);

        AssertThat(stranger.Nameplate.IsSpBarShown).IsTrue();

        _connection.PublishStateList(StrangerId);

        await WaitForFrames(SceneChangeFrames);

        AssertThat(stranger.Nameplate.IsSpBarShown).IsFalse();
    }

    [TestCase]
    public async Task Energy_shield_shows_no_sp_bar_on_the_plate_of_a_monster()
    {
        var world = await EnterWorld();
        var bandit = await AddCharacter(world, BanditId, CharacterControlType.Monster, BanditTypeId, "Bandit");

        _connection.PublishStateList(BanditId, new CharacterSkillState(EnergyShieldStateId, 1));

        await WaitForFrames(SceneChangeFrames);

        AssertThat(bandit.SkillStates.Find(EnergyShieldStateId)).IsNotNull();
        AssertThat(bandit.Nameplate.IsSpBarShown).IsFalse();
    }

    [TestCase]
    public async Task A_dizzy_state_stops_the_walk_and_the_attack_of_a_player()
    {
        var world = await EnterWorld();
        var stranger = await AddCharacter(world, StrangerId, CharacterControlType.Player, LanceTypeId, "Drifter");

        stranger.Motion.Walk([stranger.Motion.MapPosition + new Vector2(10f, 0f)]);

        _connection.PublishStateList(StrangerId, new CharacterSkillState(ShadowSlashStateId, 1));

        await WaitForFrames(SceneChangeFrames);

        AssertThat(stranger.Motion.IsMoving).IsFalse();
    }

    [TestCase]
    public async Task A_dizzy_state_sways_the_body_and_not_the_character_until_it_goes()
    {
        var world = await EnterWorld();
        var stranger = await AddCharacter(world, StrangerId, CharacterControlType.Player, LanceTypeId, "Drifter");
        var body = stranger.GetNode<Node3D>(BodyName);
        var characterBasis = stranger.Basis;

        _connection.PublishStateList(StrangerId, new CharacterSkillState(ShadowSlashStateId, 1));

        await WaitUntil(() => body.Quaternion.AngleTo(Quaternion.Identity) > SwayAngle);

        AssertThat(body.Quaternion.AngleTo(Quaternion.Identity)).IsGreater(SwayAngle);
        AssertThat(body.Quaternion.AngleTo(Quaternion.Identity)).IsLess(MaximumSwayAngle);
        AssertThat(stranger.Basis.IsEqualApprox(characterBasis)).IsTrue();

        _connection.PublishStateList(StrangerId);

        await WaitForFrames(SceneChangeFrames);

        AssertThat(body.Quaternion.IsEqualApprox(Quaternion.Identity)).IsTrue();
    }

    [TestCase]
    public async Task Tornado_spins_and_lifts_the_main_character_holds_the_camera_and_puts_it_back_at_the_centre()
    {
        var world = await EnterWorld();
        var player = world.Player!;
        var centre = player.Motion.MapPosition;
        var ground = player.Position.Y;

        _connection.PublishStateList(PlayerId, new CharacterSkillState(TornadoStateId, 1));

        await WaitUntil(() => player.Position.Y > ground + 1f);

        var cameraPosition = world.Camera.GlobalPosition;

        AssertThat(player.Motion.MapPosition.DistanceTo(centre)).IsEqualApprox(2f, Tolerance);

        await WaitForFrames(SceneChangeFrames);

        AssertThat(player.Motion.MapPosition.DistanceTo(centre)).IsEqualApprox(2f, Tolerance);
        AssertThat(world.Camera.GlobalPosition.DistanceTo(cameraPosition)).IsLess(Tolerance);

        _connection.PublishStateList(PlayerId);

        await WaitForFrames(SceneChangeFrames);

        AssertThat(player.Motion.MapPosition.DistanceTo(centre)).IsLess(Tolerance);
        AssertThat(player.Position.Y).IsEqualApprox(ground, Tolerance);
    }

    private static void AssertTransparency(Character character, float transparency)
    {
        var meshes = character.FindChildren("*", nameof(GeometryInstance3D), owned: false)
            .Cast<GeometryInstance3D>().ToArray();

        AssertThat(meshes.Length).IsGreater(0);
        AssertThat(meshes.All(mesh => Mathf.IsEqualApprox(mesh.Transparency, transparency)))
            .OverrideFailureMessage($"the meshes of {character.State.Name} do not have transparency {transparency}")
            .IsTrue();
    }

    private async Task<Character> AddCharacter(WorldScene world, uint worldId, CharacterControlType controlType,
        int typeId, string name)
    {
        var state = world.Player!.State with
        {
            WorldId = worldId, ControlType = controlType, TypeId = typeId, Name = name,
            Position = StartPosition + new System.Numerics.Vector2(1.5f, 0f), Handle = (int)worldId,
            OwnerId = controlType == CharacterControlType.Player ? worldId : 0,
        };

        _connection.Publish(new CharacterAppearedEvent(state, SeeType.New, null));

        var character = world.CharacterRegistry.Find(worldId)!;

        await WaitUntil(() => character.IsBodyShown && world.Player.IsBodyShown);
        await WaitForFrames(SceneChangeFrames);

        return character;
    }

    private async Task<WorldScene> EnterWorld()
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, LanceTypeId, "Sailor", StartPosition,
            0, CharacterLifeState.Idle, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, 1,
            "Sailor") { AttackTime = AttackTime };
        var ship = new CharacterState(ShipId, CharacterControlType.Player, Ship01TypeId, "Seawind", StartPosition, 0,
            0, 0, 0, string.Empty, string.Empty, 0, 1, 2400, 2400, 900, 900, 0, 0, 0, 0, 0, 4.8f, null,
            new ShipLook(11, 115, 0), PlayerId, "Sailor");
        var entered = new MapEnteredEvent(MapName, EnterType.Edge, player, new BagSync(null, []),
            isBagLocked: false, [], [ship], PlayerId)
        {
            SkillBag = new SkillBagChangedEvent(PlayerId, SkillBagSyncType.Initial, BareHandSkillId, []),
        };
        var session = new Session
        {
            CurrentServer = new ServerEntry { Name = "Test", Host = "127.0.0.1", Port = ServerEntry.DefaultPort },
        };

        var settings = new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        var mainWindow = AutoFree(new MainWindow())!;
        mainWindow.Setup(settings, _tree.Root, isVsyncDisabledForRun: false, areFpsLimitsIgnored: false);
        _router = new SceneRouter(_tree,
            new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
            Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())), session, _connection,
            TestContent.ServerContent, new WorldCursorService(new CursorSkin()), new Localizer("en"),
            settings, mainWindow,
            new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders), TestAudioSystem.Shared, []);

        _router.GoToWorld(new WorldPayload(entered));

        await WaitForFrames(SceneChangeFrames);

        var world = (WorldScene)_tree.CurrentScene;

        await WaitUntil(() => world.Player != null && world.Hud.Visible && world.Player.IsBodyShown);

        AssertThat(world.Player != null && world.Hud.Visible).OverrideFailureMessage(
            $"the world did not place the player on {MapName} in {LoadSecondsLimit} s").IsTrue();

        await WaitForFrames(SceneChangeFrames);

        return world;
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
