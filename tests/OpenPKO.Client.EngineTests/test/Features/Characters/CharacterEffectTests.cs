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
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Contracts.Tables.Skills;
using RigAnimationEvent = OpenPKO.Contracts.Tables.Rigs.AnimationEvent;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class CharacterEffectTests
{
    private const int NaiadTypeId = 51;

    private const int WeirdMonsterTypeId = 6;

    private const int GuardTowerTypeId = 730;

    private const int BanditTypeId = 93;

    private const int LanceTypeId = 1;

    private const int Ship01TypeId = 301;

    private const int SwordfishShipId = 6;

    private const uint ShipDamageDummy = 4;

    private const int SerpentineSwordId = 4;

    private const uint RefineGlowDummy = 2;

    private const string RedLightTexturePath = "textures/item/red.png";

    private const int OneSocketWithFieryGemLevel1Forge = 1_011_000_000;

    private const int NaiadEffectId = 454;

    private const uint NaiadEffectDummy = 1;

    private const int BerserkStateId = 24;

    private const int BerserkEffectId = 118;

    private const int ArgentMapId = 1;

    private const int ArrowProjectileId = 22;

    private const string ArrowModelEffect = "arrow";

    private const int ArrowHitEffectId = 131;

    private const int StoppedSwingAction = 11;

    private const string ArrowHitParticleEffect = "01030006";

    private const uint ArrowHitDummy = 2;

    private const float ArrowSpeed = 10;

    private const int DirkProjectileId = 15;

    private const string DirkModelEffect = "04000005";

    private const float RangedTargetDistance = 5;

    private const double SecondsLimit = 60;

    private const float Tolerance = 0.5f;

    private const int LinkCount = 34;

    private const int RightHandSlot = (int)EquipmentSlot.RightHand;

    private static readonly TimeSpan HitWaitLimit = TimeSpan.FromSeconds(1.5);

    private static readonly Vector2 MovedPosition = new Vector2(20f, 0f);

    private static readonly Vector2 RunTarget = new Vector2(3f, 0f);

    private Node3D _root = null!;

    private EffectRenderer _renderer = null!;

    private MapGrid _mapGrid = null!;

    [BeforeTest]
    public void AddRoot()
    {
        var content = TestContent.ServerContent;

        _root = AutoFree(new Node3D())!;
        _renderer = new EffectRenderer();
        _renderer.Setup(content.TextureCache, content.ModelFactory, content.EffectLibrary, content.TableReader);

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_root);
        _root.AddChild(_renderer);
    }

    [TestCase]
    public async Task A_character_appears_with_its_attached_effect_at_the_dummy_of_the_effect_record()
    {
        var naiad = await AddShown(CharacterLifeState.Idle);

        await WaitFor(() => InstanceCount() > 0);
        await WaitForFrames(2);

        AssertDrawnAt(naiad.GetDummyTransform(NaiadEffectDummy)!.Value.Origin);
    }

    [TestCase(FollowMode.Bind)]
    [TestCase(FollowMode.Follow)]
    [TestCase(FollowMode.FollowDirection)]
    public async Task A_character_effect_plays_at_its_follow_point_and_moves_with_the_character(FollowMode follow)
    {
        var naiad = await AddShown(CharacterLifeState.Idle);
        var entry = await _renderer.FindEntry(NaiadEffectId);

        AssertThat(naiad.GetDummyTransform(NaiadEffectDummy)!.Value.Origin
            .DistanceTo(naiad.GetBodyTransform().Origin)).IsGreater(2 * Tolerance);

        _renderer.Manager.Stop(naiad);
        await _renderer.Start(entry!, naiad, follow, NaiadEffectDummy, loops: true);
        naiad.Motion.SnapTo(MovedPosition);

        await WaitForFrames(3);

        AssertDrawnAt(follow == FollowMode.Bind
            ? naiad.GetDummyTransform(NaiadEffectDummy)!.Value.Origin
            : naiad.GetBodyTransform().Origin);
    }

    [TestCase]
    public async Task A_ship_effect_on_a_dummy_of_its_hull_moves_with_the_ship()
    {
        var ship = await AddShown(CreateState(CharacterLifeState.Idle, Ship01TypeId,
            shipLook: new ShipLook(SwordfishShipId, 0, 0)));
        var entry = await _renderer.FindEntry(NaiadEffectId);

        AssertThat(ship.GetDummyTransform(ShipDamageDummy)).IsNotNull();

        _renderer.Manager.Stop(ship);
        await _renderer.Start(entry!, ship, FollowMode.Bind, ShipDamageDummy, loops: true);
        ship.Motion.SnapTo(MovedPosition);

        await WaitForFrames(3);

        AssertDrawnAt(ship.GetDummyTransform(ShipDamageDummy)!.Value.Origin);
    }

    [TestCase]
    public async Task A_state_that_comes_before_the_body_loads_plays_its_effect_at_the_dummy_of_the_state()
    {
        var registry = await CreateRegistry();

        await _renderer.FindEntry(BerserkEffectId);

        var naiad = registry.Add(CreateState(CharacterLifeState.Idle), CreatePlayerState());

        AssertThat(naiad.IsBodyShown).IsFalse();

        naiad.SkillStates.Change([new CharacterSkillState(BerserkStateId, 1)], SkillStateListType.Full,
            DateTime.UtcNow);

        await WaitFor(() => naiad.IsBodyShown && _renderer.Manager.EffectCount == 2);
        await WaitForFrames(2);

        var dummy = naiad.GetDummyTransform(NaiadEffectDummy)!.Value.Origin;
        var emitters = ListEmitters();

        AssertThat(dummy.DistanceTo(naiad.GetBodyTransform().Origin)).IsGreater(2 * Tolerance);
        AssertThat(emitters.Count).IsEqual(2);
        AssertThat(emitters.All(emitter => emitter.DistanceTo(dummy) < Tolerance))
            .OverrideFailureMessage($"an effect does not play at {dummy}").IsTrue();
    }

    [TestCase]
    public async Task A_character_that_spawns_plays_its_spawn_effect_where_it_appears()
    {
        var registry = await CreateRegistry();
        var monster = registry.Add(CreateState(CharacterLifeState.Spawning, WeirdMonsterTypeId), CreatePlayerState());
        var start = monster.GetBodyTransform().Origin;

        monster.Motion.SnapTo(MovedPosition);

        await WaitFor(() => InstanceCount() > 0);

        AssertThat(_renderer.Manager.Batches.Where(batch => batch.Count > 0)
            .Any(batch => batch.Bounds.Grow(Tolerance).HasPoint(start))).IsTrue();
    }

    [TestCase]
    public async Task A_character_below_a_low_hp_threshold_shows_its_low_hp_effect_until_its_hp_rises_above_it()
    {
        var tower = await AddShown(CharacterLifeState.Idle, GuardTowerTypeId);

        tower.ChangeAttributes(new ChangedAttributes { Hp = 10 });

        await WaitFor(() => InstanceCount() > 0);

        AssertThat(InstanceCount()).IsGreater(0);

        tower.ChangeAttributes(new ChangedAttributes { Hp = 100 });

        await WaitFor(() => InstanceCount() == 0);

        AssertThat(InstanceCount()).IsEqual(0);
    }

    [TestCase]
    public async Task A_character_that_appears_below_a_low_hp_threshold_shows_its_low_hp_effect()
    {
        var registry = await CreateRegistry();

        registry.Add(CreateState(CharacterLifeState.Idle, GuardTowerTypeId, hp: 10), CreatePlayerState());

        await WaitFor(() => InstanceCount() > 0);

        AssertThat(InstanceCount()).IsGreater(0);
    }

    [TestCase]
    public async Task A_running_effect_shows_only_while_the_character_runs()
    {
        var bandit = await AddShown(CharacterLifeState.Idle, BanditTypeId);

        await WaitForFrames(10);

        AssertThat(InstanceCount()).IsEqual(0);

        bandit.Motion.Walk([RunTarget]);

        await WaitFor(() => InstanceCount() > 0);

        AssertThat(bandit.Motion.IsMoving).IsTrue();
        AssertThat(InstanceCount()).IsGreater(0);

        await WaitFor(() => !bandit.Motion.IsMoving && InstanceCount() == 0);

        AssertThat(InstanceCount()).IsEqual(0);
    }

    [TestCase]
    public async Task A_refined_weapon_shows_the_refine_glow_at_the_weapon_dummy_and_its_light_texture_until_a_look_with_no_refine()
    {
        var lance = await AddShown(CreateState(CharacterLifeState.Idle, LanceTypeId,
            look: CreateLook(OneSocketWithFieryGemLevel1Forge)));
        var red = await TestContent.ServerContent.TextureCache.Read(RedLightTexturePath);

        await WaitFor(() => InstanceCount() > 0
                            && lance.GetItemDummyTransform(RightHandSlot, RefineGlowDummy) != null
                            && FindLight(lance)?.GetShaderParameter("base_map").As<Texture2D>() == red);
        await WaitForFrames(2);

        var dummy = lance.GetItemDummyTransform(RightHandSlot, RefineGlowDummy)!.Value.Origin;

        AssertThat(_renderer.Manager.Batches.Where(batch => batch.Count > 0)
                .Any(batch => batch.Bounds.Grow(Tolerance).HasPoint(dummy)))
            .OverrideFailureMessage($"no effect draws at {dummy}").IsTrue();
        AssertThat(FindLight(lance)?.GetShaderParameter("base_map").As<Texture2D>()).IsEqual(red);

        lance.ChangeLook(CreateLook(0));

        await WaitFor(() => InstanceCount() == 0);

        AssertThat(InstanceCount()).IsEqual(0);
    }

    [TestCase]
    public async Task Removing_a_character_stops_its_effects()
    {
        var registry = await CreateRegistry();
        var naiad = registry.Add(CreateState(CharacterLifeState.Idle), CreatePlayerState());

        await WaitFor(() => InstanceCount() > 0);

        registry.Remove(naiad.State.WorldId);

        await WaitFor(() => InstanceCount() == 0);

        AssertThat(InstanceCount()).IsEqual(0);
    }

    [TestCase]
    public async Task Removing_a_character_leaves_its_bound_skill_effect_at_the_last_dummy_until_the_effect_ends()
    {
        var library = TestContent.ServerContent.EffectLibrary;
        var hitKeys = (await library.ReadParticleEffect(ArrowHitParticleEffect))!.Systems
            .SelectMany(system => system.ModelEffect?.SubEffects.SelectMany(subEffect => subEffect.DrawKeys)
                                  ?? [system.DrawKey!.Value])
            .ToHashSet();
        var registry = await CreateRegistry();
        var naiad = registry.Add(CreateState(CharacterLifeState.Idle), CreatePlayerState());

        await WaitFor(() => naiad.IsBodyShown && InstanceCount() > 0);
        await naiad.PlayEffect(ArrowHitEffectId, (int)NaiadEffectDummy, loops: false);

        var dummy = naiad.GetDummyTransform(NaiadEffectDummy)!.Value.Origin;

        registry.Remove(naiad.State.WorldId);
        await WaitForFrames(2);

        AssertThat(_renderer.Manager.Batches.Where(batch => batch.Count > 0).All(batch => hitKeys.Contains(batch.Key)))
            .OverrideFailureMessage("the attached effect on the owner list does not stop").IsTrue();
        AssertDrawnAt(dummy);

        await WaitFor(() => InstanceCount() == 0);

        AssertThat(InstanceCount()).IsEqual(0);
    }

    [TestCase]
    public async Task A_skill_flies_its_projectile_to_the_target_and_then_plays_the_hit_effect_at_the_target()
    {
        var library = TestContent.ServerContent.EffectLibrary;
        var arrowKeys = (await library.ReadModelEffect(ArrowModelEffect))!.SubEffects
            .SelectMany(subEffect => subEffect.DrawKeys).ToHashSet();
        var hitKeys = (await library.ReadParticleEffect(ArrowHitParticleEffect))!.Systems
            .SelectMany(system => system.ModelEffect?.SubEffects.SelectMany(subEffect => subEffect.DrawKeys)
                                  ?? [system.DrawKey!.Value])
            .ToHashSet();
        var registry = await CreateRegistry();
        var caster = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 3), CreatePlayerState());
        var target = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 4), CreatePlayerState());

        await WaitFor(() => caster.IsBodyShown && target.IsBodyShown);

        target.Motion.SnapTo(MovedPosition);
        _renderer.Manager.Stop(caster);
        _renderer.Manager.Stop(target);
        PlayUntilImpact(caster, ProjectileSkill(ArrowProjectileId, ArrowSpeed), target);

        var arrowFrames = 0;
        var framesWithBoth = 0;

        await WaitFor(() =>
        {
            var isArrowDrawn = IsDrawn(arrowKeys);
            var isHitDrawn = IsDrawn(hitKeys);

            arrowFrames += isArrowDrawn ? 1 : 0;
            framesWithBoth += isArrowDrawn && isHitDrawn ? 1 : 0;

            return isHitDrawn;
        });

        AssertThat(arrowFrames).IsGreater(0);
        AssertThat(framesWithBoth).IsEqual(0);
        AssertDrawnAt(target.GetDummyTransform(ArrowHitDummy)?.Origin ?? target.GetBodyTransform().Origin);
    }

    [TestCase]
    public async Task A_projectile_to_a_target_that_goes_away_while_the_projectile_loads_does_not_fly()
    {
        var library = TestContent.ServerContent.EffectLibrary;
        var arrowKeys = (await library.ReadModelEffect(ArrowModelEffect))!.SubEffects
            .SelectMany(subEffect => subEffect.DrawKeys).ToHashSet();
        var registry = await CreateRegistry();
        var caster = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 3), CreatePlayerState());
        var target = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 4), CreatePlayerState());

        await WaitFor(() => caster.IsBodyShown && target.IsBodyShown);

        target.Motion.SnapTo(MovedPosition);
        _renderer.Manager.Stop(caster);
        PlayUntilImpact(caster, ProjectileSkill(ArrowProjectileId, ArrowSpeed), target);
        registry.Remove(target.State.WorldId);

        var arrowFrames = 0;

        for (var frame = 0; frame < 30; frame++)
        {
            await WaitForFrames(1);
            arrowFrames += IsDrawn(arrowKeys) ? 1 : 0;
        }

        AssertThat(arrowFrames).IsEqual(0);
    }

    [TestCase]
    public async Task A_skill_with_a_stick_range_flies_its_projectile_to_five_metres_toward_the_target()
    {
        var dirkKeys = (await TestContent.ServerContent.EffectLibrary.ReadModelEffect(DirkModelEffect))!.SubEffects
            .SelectMany(subEffect => subEffect.DrawKeys).ToHashSet();
        var registry = await CreateRegistry();
        var caster = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 3), CreatePlayerState());
        var target = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 4), CreatePlayerState());

        await WaitFor(() => caster.IsBodyShown && target.IsBodyShown);

        target.Motion.SnapTo(MovedPosition);
        _renderer.Manager.Stop(caster);
        _renderer.Manager.Stop(target);
        PlayUntilImpact(caster, ProjectileSkill(DirkProjectileId, speed: 0, SkillAreaShape.Stick), target);

        var start = caster.GetBodyTransform().Origin;
        var farthest = 0f;
        var wasDrawn = false;

        await WaitFor(() =>
        {
            var drawn = _renderer.Manager.Batches.Where(batch => batch.Count > 0 && dirkKeys.Contains(batch.Key))
                .ToArray();

            foreach (var batch in drawn)
            {
                var centre = _renderer.ToGlobal(batch.Bounds.GetCenter());

                farthest = Mathf.Max(farthest, new Vector2(centre.X - start.X, centre.Z - start.Z).Length());
            }

            wasDrawn |= drawn.Length > 0;

            return wasDrawn && drawn.Length == 0;
        });

        AssertThat(wasDrawn).IsTrue();
        AssertThat(farthest).IsLess(RangedTargetDistance + Tolerance);
        AssertThat(target.GetBodyTransform().Origin.DistanceTo(start)).IsGreater(2 * RangedTargetDistance);
    }

    [TestCase]
    public async Task A_skill_plays_a_cast_effect_only_at_the_cast_event_of_the_effect()
    {
        var registry = await CreateRegistry();
        var caster = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 3), CreatePlayerState());
        var target = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 4), CreatePlayerState());
        var skill = new SkillEntry
        {
            Cast = new SkillCast { Effects = [new CastEffect { At = CastEvent.Begin, EffectId = ArrowHitEffectId }] },
        };

        await WaitFor(() => caster.IsBodyShown && target.IsBodyShown);

        _renderer.Manager.Stop(caster);
        _renderer.Manager.Stop(target);
        await caster.PlayCastEffects(skill, CastEvent.Begin, target);
        await WaitFor(() => InstanceCount() > 0);

        AssertThat(InstanceCount()).IsGreater(0);

        _renderer.Manager.Stop(caster);
        await WaitFor(() => InstanceCount() == 0);
        await caster.PlayCastEffects(skill, CastEvent.Hit, target);
        await caster.PlayCastEffects(skill, CastEvent.End, target);
        await WaitForFrames(30);

        AssertThat(InstanceCount()).IsEqual(0);
    }

    [TestCase]
    public async Task A_stopped_swing_of_a_server_fight_plays_its_hit_effect_and_a_swing_with_no_fight_does_not()
    {
        var registry = await CreateRegistry();
        var caster = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 3), CreatePlayerState());
        var target = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 4), CreatePlayerState());
        var skill = new SkillEntry
        {
            Id = 1, Cast = new SkillCast { ActionIds = [StoppedSwingAction] },
            Impact = new SkillImpact { Trigger = HitTrigger.Hit, EffectId = ArrowHitEffectId },
        };

        await WaitFor(() => caster.IsBodyShown && target.IsBodyShown);

        _renderer.Manager.Stop(caster);
        _renderer.Manager.Stop(target);
        caster.Attack.Start(skill, target);
        await WaitForFrames(2);
        caster.EmitSignal(Character.SignalName.AnimationEvent, StoppedSwingAction, RigAnimationEvent.Begin);
        caster.Attack.End();
        await WaitForFrames(30);

        AssertThat(InstanceCount()).OverrideFailureMessage("a swing with no server fight plays its hit").IsEqual(0);

        caster.Attack.Start(skill, target);
        caster.Attack.ChangeFight(1, null);
        await WaitForFrames(2);
        caster.EmitSignal(Character.SignalName.AnimationEvent, StoppedSwingAction, RigAnimationEvent.Begin);

        AssertThat(InstanceCount()).IsEqual(0);

        caster.Attack.End();
        await WaitFor(() => InstanceCount() > 0);

        AssertThat(InstanceCount()).IsGreater(0);
    }

    [TestCase]
    public async Task A_ground_cast_with_no_target_plays_its_cast_effect_and_its_ground_effect_at_the_ground_point()
    {
        var registry = await CreateRegistry();
        var caster = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 3), CreatePlayerState());
        var skill = new SkillEntry
        {
            Id = 1,
            Cast = new SkillCast
            {
                ActionIds = [StoppedSwingAction],
                Effects = [new CastEffect { At = CastEvent.Hit, EffectId = ArrowHitEffectId }],
            },
            Impact = new SkillImpact { Trigger = HitTrigger.Hit, GroundEffectId = ArrowHitEffectId },
        };

        await WaitFor(() => caster.IsBodyShown);

        var groundPoint = _mapGrid.GroundPointAt(MovedPosition);
        var casterPoint = _mapGrid.GroundPointAt(caster.Motion.MapPosition);

        _renderer.Manager.Stop(caster);
        caster.Attack.Start(skill, target: null, attackPoint: MovedPosition);
        caster.Attack.ChangeFight(1, null);
        await WaitForFrames(2);
        caster.EmitSignal(Character.SignalName.AnimationEvent, StoppedSwingAction, RigAnimationEvent.Begin);
        caster.Attack.End();

        await WaitFor(() => IsDrawnAt(groundPoint) && IsDrawnAt(casterPoint));

        AssertThat(IsDrawnAt(groundPoint)).OverrideFailureMessage($"no ground effect draws at {groundPoint}").IsTrue();
        AssertThat(IsDrawnAt(casterPoint)).OverrideFailureMessage($"no cast effect draws at {casterPoint}").IsTrue();
    }

    [TestCase]
    public async Task A_hit_plays_its_ground_effect_at_the_attack_point_and_not_at_the_target()
    {
        var registry = await CreateRegistry();
        var caster = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 3), CreatePlayerState());
        var target = registry.Add(CreateState(CharacterLifeState.Idle, WeirdMonsterTypeId, worldId: 4), CreatePlayerState());

        await WaitFor(() => caster.IsBodyShown && target.IsBodyShown);

        _renderer.Manager.Stop(caster);
        _renderer.Manager.Stop(target);
        caster.PlayImpact(new SkillImpact { GroundEffectId = ArrowHitEffectId }, target, MovedPosition);
        await WaitFor(() => InstanceCount() > 0);

        AssertDrawnAt(_mapGrid.GroundPointAt(MovedPosition));
        AssertThat(target.Motion.MapPosition.DistanceTo(MovedPosition)).IsGreater(RangedTargetDistance);
    }

    private static SkillEntry ProjectileSkill(int projectileId, float speed, SkillAreaShape? shape = null)
    {
        return new SkillEntry
        {
            Target = new SkillTarget { Area = shape is { } areaShape ? new SkillArea { Shape = areaShape } : null },
            Cast = new SkillCast
            {
                Projectile = new CastProjectile { At = CastEvent.Hit, ProjectileId = projectileId, Speed = speed },
            },
            Impact = new SkillImpact
            {
                Trigger = HitTrigger.Projectile, EffectId = ArrowHitEffectId, TargetDummy = (int)ArrowHitDummy,
            },
        };
    }

    private static async void PlayUntilImpact(Character caster, SkillEntry skill, Character target)
    {
        await caster.PlayCastEffects(skill, CastEvent.Hit, target);

        caster.PlayImpact(skill.Impact, target, target.Motion.MapPosition);
    }

    private static ShaderMaterial? FindLight(Character character)
    {
        return character.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>()
            .Where(mesh => mesh.Visible && mesh.Mesh?.GetSurfaceCount() > 0)
            .Select(mesh => mesh.GetSurfaceOverrideMaterial(0) as ShaderMaterial)
            .FirstOrDefault(material => material != null);
    }

    private bool IsDrawnAt(Vector3 position)
    {
        return _renderer.Manager.Batches.Any(batch => batch.Count > 0 && batch.Bounds.Grow(Tolerance).HasPoint(position));
    }

    private bool IsDrawn(IReadOnlySet<DrawKey> keys)
    {
        return _renderer.Manager.Batches.Any(batch => batch.Count > 0 && keys.Contains(batch.Key));
    }

    private List<Vector3> ListEmitters()
    {
        var emitters = new List<Vector3>();

        for (var id = 1; emitters.Count < _renderer.Manager.EffectCount; id++)
        {
            if (_renderer.Manager.TryGetEmitter(id, out var emitter))
            {
                emitters.Add(emitter.Origin);
            }
        }

        return emitters;
    }

    private int InstanceCount()
    {
        return _renderer.Manager.Batches.Sum(batch => batch.Count);
    }

    private void AssertDrawnAt(Vector3 position)
    {
        var drawn = _renderer.Manager.Batches.Where(batch => batch.Count > 0).ToArray();

        AssertThat(drawn.Length).IsGreater(0);
        AssertThat(drawn.All(batch => batch.Bounds.Grow(Tolerance).HasPoint(position)))
            .OverrideFailureMessage($"the effect does not draw at {position}").IsTrue();
    }

    private Task<Character> AddShown(CharacterLifeState lifeState, int typeId = NaiadTypeId)
    {
        return AddShown(CreateState(lifeState, typeId));
    }

    private async Task<Character> AddShown(CharacterState state)
    {
        var registry = await CreateRegistry();
        var character = registry.Add(state, CreatePlayerState());
        var deadline = Stopwatch.GetTimestamp() + (long)(SecondsLimit * Stopwatch.Frequency);

        while (!character.IsBodyShown && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }

        AssertThat(character.IsBodyShown).IsTrue();

        return character;
    }

    private static CharacterState CreateState(CharacterLifeState lifeState, int typeId = NaiadTypeId, uint worldId = 1,
        int hp = 100, CharacterLook? look = null, ShipLook? shipLook = null)
    {
        return new CharacterState(worldId, CharacterControlType.Monster, typeId, "Monster", default, 0, lifeState, 0,
            0, string.Empty, string.Empty, 0, 1, hp, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, look, shipLook, worldId,
            "Monster");
    }

    private static CharacterLook CreateLook(int rightHandForge)
    {
        var equipmentIds = new int[LinkCount];
        var forgeParameters = new int[LinkCount];

        equipmentIds[RightHandSlot] = SerpentineSwordId;
        forgeParameters[RightHandSlot] = rightHandForge;

        return new CharacterLook(0, equipmentIds, durabilities: Enumerable.Repeat(1, LinkCount).ToArray(),
            forgeParameters: forgeParameters);
    }

    private static CharacterState CreatePlayerState()
    {
        return CreateState(CharacterLifeState.Idle, worldId: 2);
    }

    private async Task<CharacterRegistry> CreateRegistry()
    {
        var content = TestContent.ServerContent;
        var tables = content.TableReader;
        var source = content.ContentRoot.Source;
        var mapEntry = new MapLookup(await tables.ReadMaps(), source).FindById(ArgentMapId);
        var nameplates = new NameplateLayer
        {
            NameplateScene = GD.Load<PackedScene>("res://Features/Characters/Nameplate.tscn")
        };
        var camera = new FollowCamera();

        _root.AddChild(camera);
        _root.AddChild(nameplates);

        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
        nameplates.Setup(camera, new InputGate(), new Localizer("en"));
        _mapGrid = new MapGrid(await new MapReader(source).Open(mapEntry.MapPath), chunkCacheCapacity: 64);

        return new CharacterRegistry(_root, nameplates, await tables.ReadCharacters(), content.ModelFactory,
            content.TextureCache, await tables.ReadRigs(), await tables.ReadItems(), await tables.ReadRefineEffects(),
            await tables.ReadGems(), await tables.ReadShips(), await tables.ReadShipParts(), _mapGrid, _renderer,
            new HitQueue(TimeProvider.System, HitWaitLimit), await tables.ReadSkillStates(),
            new PositionalSound(TestAudioSystem.Shared, camera, _root));
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(SecondsLimit * Stopwatch.Frequency);

        while (!condition() && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }
    }

    private static async Task WaitForFrames(int count)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
