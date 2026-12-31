using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models.Animations;
using OpenPKO.Client.Rendering.Models.Gltf;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class CharacterRegistryTests
{
    private const int LanceTypeId = 1;

    private const int WeirdMonsterTypeId = 6;

    private const int SkeletalWarriorTypeId = 268;

    private const int SharpBeakTypeId = 32;

    private const int Ship01TypeId = 301;

    private const int ShipId = 11;

    private const int OldBowPartId = 115;

    private const int NewBowPartId = 118;

    private const int ArgentMapId = 1;

    private const string BodyName = "Body";

    private const string ReferenceClip = "clip";

    private const string DummyPattern = "dummy_*";

    private const int RunAction = 5;

    private const int Run2Action = 6;

    private const int AttackAction = 7;

    private const int Waiting2Action = 4;

    private const int DieAction = 17;

    private const int SeatAction = 16;

    private const float RestAngle = 90f;

    private const double SeatHoldSeconds = 0.3;

    private const int SitAction = 30;

    private const int LeanAction = 31;

    private const int PostureAngle = 135;

    private const float PoseHeight = 87.5f;

    private const float PositionTolerance = 0.001f;

    private const float SecondRestAngle = 180f;

    private const int WaitingAction = 1;

    private const float MinimumFadeDistance = 0.01f;

    private static readonly TimeSpan HitWaitLimit = TimeSpan.FromSeconds(1.5);

    private static readonly System.Numerics.Vector2 AnchorPoint = new(3f, 4f);

    private static readonly System.Numerics.Vector2 StandOffPoint = new(3.5f, 4.5f);

    private const int FallDownAction = 39;

    private const int FiregunItemId = 37;

    private const string ClipFolder = "animations";

    private static readonly string[] HeldItemTextures = ["textures/item/01040001.png", "textures/item/1.png"];

    private const int RightHandSlot = 9;

    private const int ShortSwordItemId = 1;

    private const int PoseFrames = 5;

    private const double PoseSeconds = 0.15;

    private const double StanceSettleSeconds = 0.45;

    private const int ReferencePoseFrames = 2;

    private const int ClipFrameLimit = 600;

    private const int HoldFrames = 10;

    private const float BakeTolerance = 0.002f;

    private const float BlendTolerance = 0.06f;

    private const float HeldItemTolerance = 0.01f;

    private const double EventTimeTolerance = 1e-4;

    private const double ClipTimeTolerance = 0.001;

    // Quaternion.AngleTo gives up to about 0.0014 rad for equal poses, because of float rounding near zero.
    private const float PartPoseTolerance = 0.003f;

    private const double HullRockSeconds = 0.8;

    private const float Crossfade = 0.15f;

    private const float MinimumFadeAngle = 0.01f;

    private const string OpacityParameter = "opacity";

    private const string AmbientTintParameter = "instance_shader_parameters/ambient_tint";

    private const int StandingCrowdSize = 100;

    private const int WarmUpFrames = 30;

    private const int MeasuredFrames = 60;

    private const int SettleFrameLimit = 600;

    private const long StandingCrowdAllocationLimit = 200_000;

    private const uint PlayerWorldId = 1;

    private const uint StrangerWorldId = 2;

    private const uint TeamLeaderId = PlayerWorldId;

    private const string CapsuleName = "Capsule";

    private const int MissingModelTypeId = 999999;

    private const string MissingModel = "models/character/missing.glb";

    private const int FramesAfterRemoval = 10;

    private const double BodySecondsLimit = 60;

    private static readonly Vector3 CameraOffset = new Vector3(0f, 2f, 10f);

    private Node3D _characterRoot = null!;

    private FollowCamera _camera = null!;

    private EffectRenderer _effectRenderer = null!;

    [BeforeTest]
    public void AddCharacterRoot()
    {
        _characterRoot = AutoFree(new Node3D())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_characterRoot);
    }

    [AfterTest]
    public void ReleaseShowAllNames()
    {
        Input.ActionRelease(InputActionName.ShowAllNames);
    }

    [TestCase]
    public async Task Character_exists_at_once_and_its_body_and_nameplate_show_in_the_same_frame()
    {
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports());
        var state = CreatePlayerState(LanceTypeId, look: HoldShortSword());
        var character = registry.Add(state, state);
        var body = character.GetNode<Node3D>(BodyName);
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        AssertThat(character.IsBodyShown).IsFalse();
        AssertThat(registry.Find(state.WorldId)).IsSame(character);
        AssertThat(character.State).IsSame(state);
        AssertThat(character.Motion).IsNotNull();
        AssertThat(character.Nameplate).IsNotNull();

        _camera.GlobalPosition = character.GlobalPosition + CameraOffset;
        _camera.GlobalRotation = Vector3.Zero;

        while (!character.IsBodyShown && Stopwatch.GetTimestamp() < deadline)
        {
            AssertThat(character.Nameplate.IsVisibleInTree()).OverrideFailureMessage(
                $"the nameplate is visible: {character.Nameplate.IsVisibleInTree()}, the body: {body.IsVisibleInTree()}")
                .IsEqual(body.IsVisibleInTree());

            await WaitForFrames(1);
        }

        AssertThat(body.IsVisibleInTree()).IsTrue();
        AssertThat(character.Nameplate.IsVisibleInTree()).IsTrue();
    }

    [TestCase]
    public async Task Look_set_before_ready_gives_the_same_meshes_as_a_new_body_with_that_look()
    {
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports());
        var player = CreatePlayerState(LanceTypeId, PlayerWorldId);
        var look = await CreateWornAndHeldLook();
        var changed = registry.Add(player, player);

        await WaitForFrames(1);

        AssertThat(changed.IsBodyShown).IsFalse();

        changed.ChangeLook(look);

        await WaitForBody(changed);

        var fresh = await AddShown(registry, CreatePlayerState(LanceTypeId, StrangerWorldId, look: look), player);

        AssertThat(ReadMeshes(changed)).IsNotEmpty();
        AssertThat(ReadMeshes(changed)).IsEqual(ReadMeshes(fresh));
    }

    [TestCase]
    public async Task Second_of_two_quick_look_changes_is_the_only_one_that_shows()
    {
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports());
        var player = CreatePlayerState(LanceTypeId, PlayerWorldId);
        var first = await CreateWornAndHeldLook();
        var second = await CreateWornAndHeldLook(1);
        var character = await AddShown(registry, player, player);
        var before = ReadMeshes(character);

        character.ChangeLook(first);

        AssertThat(ReadMeshes(character)).IsEqual(before);

        await WaitForFrames(1);

        AssertThat(ReadMeshes(character)).IsEqual(before);

        character.ChangeLook(second);

        var changed = await WaitForMeshChange(character, before);

        await WaitForFrames(HoldFrames);

        var held = ReadMeshes(character);
        var fresh = await AddShown(registry, CreatePlayerState(LanceTypeId, StrangerWorldId, look: second), player);

        AssertThat(changed).IsEqual(ReadMeshes(fresh));
        AssertThat(held).IsEqual(changed);
    }

    [TestCase]
    public async Task Ship_keeps_its_old_part_until_the_new_part_is_ready()
    {
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports());
        var player = CreatePlayerState(Ship01TypeId, PlayerWorldId, shipLook: new ShipLook(ShipId, OldBowPartId, 0));
        var character = await AddShown(registry, player, player);
        var before = ReadMeshes(character);

        character.ChangeShipLook(new ShipLook(ShipId, NewBowPartId, 0));

        AssertThat(ReadMeshes(character)).IsEqual(before);

        var changed = await WaitForMeshChange(character, before);
        var fresh = await AddShown(registry, CreatePlayerState(Ship01TypeId, StrangerWorldId,
            shipLook: new ShipLook(ShipId, NewBowPartId, 0)), player);

        AssertThat(changed).IsEqual(ReadMeshes(fresh));
    }

    [TestCase]
    public async Task Second_of_two_actions_set_before_ready_plays()
    {
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports());
        var state = CreatePlayerState(LanceTypeId);
        var character = registry.Add(state, state);
        var begun = new List<int>();

        character.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin)
            {
                begun.Add(action);
            }
        };

        AssertThat(character.IsBodyShown).IsFalse();

        character.PlayAction(AttackAction, PlayMode.Once);
        character.PlayAction(Run2Action, PlayMode.Loop);

        await WaitForBody(character);

        AssertThat(begun).ContainsExactly(Run2Action);
    }

    [TestCase]
    public async Task Dying_character_plays_the_die_pose_then_falls_down_and_plays_no_later_action_or_fall_again()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId);
        var character = await AddShown(registry, player, player);
        var fired = RecordEvents(character);

        character.Die();
        await WaitForEnds(fired, FallDownAction, 1);
        character.PlayAction(RunAction, PlayMode.Loop);
        await WaitForFrames(HoldFrames);

        AssertThat(character.IsDead).IsTrue();
        AssertThat(ReadBegunActions(fired)).ContainsExactly(DieAction, FallDownAction);

        fired.Clear();
        character.ChangeLook(HoldShortSword());
        await WaitForMeshChange(character, ReadMeshes(character));
        await WaitForFrames(HoldFrames);

        AssertThat(ReadBegunActions(fired)).IsEmpty();
    }

    [TestCase]
    public async Task Character_that_is_dying_when_seen_shows_the_fall_down_pose()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId, PlayerWorldId);
        var state = CreatePlayerState(LanceTypeId, StrangerWorldId) with { LifeState = CharacterLifeState.Dying };
        var character = registry.Add(state, player);
        var fired = RecordEvents(character);

        await WaitForBody(character);
        await WaitForFrames(HoldFrames);

        AssertThat(character.IsDead).IsTrue();
        AssertThat(ReadBegunActions(fired)).ContainsExactly(FallDownAction);
    }

    [TestCase]
    public async Task Character_removed_before_ready_does_not_import_its_files_and_logs_nothing()
    {
        using var log = new CaptureLog();
        var entry = await CreateMissingModelEntry();
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports(), characterTable: new CharacterTable([entry]));
        var state = CreatePlayerState(entry.Id);

        registry.Add(state, state);
        registry.Remove(state.WorldId);

        await WaitForFrames(FramesAfterRemoval);

        AssertThat(log.Messages.Concat(log.Warnings).Concat(log.Errors).ToList()).IsEmpty();
    }

    [TestCase]
    public async Task Character_removed_while_its_files_load_logs_nothing()
    {
        using var log = new CaptureLog();
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports());
        var state = CreatePlayerState(LanceTypeId, look: HoldShortSword());

        registry.Add(state, state);

        await WaitForFrames(1);

        registry.Remove(state.WorldId);

        await AddShown(registry, CreatePlayerState(LanceTypeId, StrangerWorldId, look: HoldShortSword()), state);
        await WaitForFrames(HoldFrames);

        AssertThat(log.Warnings.Concat(log.Errors).ToList()).IsEmpty();
    }

    [TestCase]
    public async Task Detached_character_and_its_nameplate_leave_the_tree_and_return_at_the_new_position_on_reattach()
    {
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports());
        var state = CreatePlayerState(LanceTypeId);
        var character = registry.Add(state, state);

        registry.Detach(state.WorldId);

        AssertThat(character.IsInsideTree()).IsFalse();
        AssertThat(character.Nameplate.IsInsideTree()).IsFalse();
        AssertThat(registry.Find(state.WorldId)).IsSame(character);

        var reattached = registry.Reattach(state with { Position = new System.Numerics.Vector2(12f, 7f) });

        AssertThat(reattached).IsSame(character);
        AssertThat(character.IsInsideTree()).IsTrue();
        AssertThat(character.Nameplate.IsInsideTree()).IsTrue();
        AssertThat(character.Motion.MapPosition).IsEqual(new Vector2(12f, 7f));
    }

    [TestCase]
    public async Task Reattached_character_starts_its_attached_effect_again_and_a_detached_one_shows_none()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(SharpBeakTypeId) with
        {
            ControlType = CharacterControlType.Monster, LifeState = CharacterLifeState.Idle
        };
        var character = await AddShown(registry, state, CreatePlayerState(LanceTypeId, StrangerWorldId));

        await WaitForEffectCount(count => count > 0);

        var running = _effectRenderer.Manager.EffectCount;

        registry.Detach(state.WorldId);

        AssertThat(_effectRenderer.Manager.EffectCount).IsEqual(0);

        registry.Reattach(state);

        await WaitForEffectCount(count => count >= running);
        await WaitForFrames(HoldFrames);

        AssertThat(_effectRenderer.Manager.EffectCount).IsEqual(running);
        AssertThat(character.IsInsideTree()).IsTrue();
    }

    [TestCase]
    public async Task Reattach_of_a_character_the_registry_does_not_keep_returns_null()
    {
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports());

        AssertThat(registry.Reattach(CreatePlayerState(LanceTypeId, StrangerWorldId))).IsNull();
    }

    [TestCase]
    public async Task Removed_detached_character_is_freed_with_its_nameplate()
    {
        var registry = await CreateRegistry(CreateModelFactoryWithNoImports());
        var state = CreatePlayerState(LanceTypeId);
        var character = registry.Add(state, state);
        var nameplate = character.Nameplate;

        registry.Detach(state.WorldId);
        registry.RemoveAll();

        await WaitForFrames(2);

        AssertThat(GodotObject.IsInstanceValid(character)).IsFalse();
        AssertThat(GodotObject.IsInstanceValid(nameplate)).IsFalse();
        AssertThat(registry.Find(state.WorldId)).IsNull();
    }

    [TestCase]
    public async Task Character_with_a_missing_model_shows_the_capsule()
    {
        var entry = await CreateMissingModelEntry();
        var registry = await CreateRegistry(characterTable: new CharacterTable([entry]));
        var state = CreatePlayerState(entry.Id);

        var character = await AddShown(registry, state, state);

        AssertThat(character.GetNode(BodyName).GetNodeOrNull(CapsuleName)).IsNotNull();
    }

    [TestCase(LanceTypeId)]
    [TestCase(WeirdMonsterTypeId)]
    public async Task Baked_character_has_no_skeleton_animation_player_dummy_nodes_or_ambient_tint_parameter(int typeId)
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(typeId, look: HoldShortSword());

        var character = await AddShown(registry, state, state);
        var body = character.GetNode(BodyName);

        AssertThat(body.FindChildren("*", nameof(Skeleton3D), owned: false)).IsEmpty();
        AssertThat(body.FindChildren(TopAnimationExtension.AnimationPlayerName, owned: false)).IsEmpty();
        AssertThat(body.FindChildren(DummyPattern, owned: false)).IsEmpty();
        AssertThat(body.FindChildren("*", nameof(MeshInstance3D), owned: false)).IsNotEmpty();

        foreach (var mesh in character.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>())
        {
            var instanceParameters = mesh.GetPropertyList()
                .Select(property => property["name"].AsString())
                .ToList();

            AssertThat(instanceParameters).NotContains(AmbientTintParameter);
        }
    }

    [TestCase(LanceTypeId, Run2Action)]
    [TestCase(WeirdMonsterTypeId, RunAction)]
    public async Task Dummy_of_a_baked_character_matches_the_dummy_of_its_rig_in_an_animation_player(int typeId,
        int action)
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(typeId);
        var character = await AddShown(registry, state, state);

        await WaitForFrames(1);

        var start = AnimationClock.Now;

        character.PlayAction(action, PlayMode.Loop);

        await WaitForClock(start + PoseSeconds);

        await AssertDummiesMatchClip(character, Stance.Fists, action, start);
    }

    [TestCase]
    public async Task Stance_change_shows_the_new_look_in_the_clip_of_the_new_stance_with_no_load_or_warning()
    {
        var items = await TestContent.ServerContent.TableReader.ReadItems();

        items.TryGetById(FiregunItemId, out var firegun);

        var folder = await CopyContent(firegun!);

        try
        {
            var registry = await CreateRegistry(new ModelFactory(folder), new ItemTable([firegun!]));
            var state = CreatePlayerState(LanceTypeId);
            var character = registry.Add(state, state);
            var begun = new List<double>();

            character.AnimationEvent += (_, name) =>
            {
                if (name == AnimationEvent.Begin)
                {
                    begun.Add(AnimationClock.Now);
                }
            };

            await WaitForBody(character);

            // The character stands in a fight zone, so it starts the fight idle when its body shows.
            var start = begun.Last();
            var fistsLength = (await LoadClip(character, Stance.Fists, Waiting2Action)).Length;

            Directory.Delete(Path.Combine(folder, ClipFolder), recursive: true);

            await WaitForClock(start + fistsLength + StanceSettleSeconds);

            using var log = new CaptureLog();
            var before = ReadMeshes(character);
            var shownAt = -1.0;

            character.LookShown += () => shownAt = AnimationClock.Now;
            character.ChangeLook(HoldItem(FiregunItemId));

            await WaitForMeshChange(character, before);
            await AssertDummiesMatchClip(character, Stance.Firegun, Waiting2Action,
                shownAt - (shownAt - start) % fistsLength);

            AssertThat(log.Warnings.Concat(log.Errors).ToList()).IsEmpty();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestCase(LanceTypeId, Run2Action)]
    [TestCase(WeirdMonsterTypeId, AttackAction)]
    [TestCase(Ship01TypeId, AttackAction)]
    public async Task Animation_events_fire_at_their_times_on_and_off_the_screen(int typeId, int action)
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(typeId, PlayerWorldId);
        var onScreen = await AddShown(registry, player, player);
        var offScreen = await AddShown(registry, CreatePlayerState(typeId, StrangerWorldId,
            new System.Numerics.Vector2(0f, 30f)), player);
        var fired = new List<FiredEvent>();

        await LookAt(onScreen);

        AssertThat(_camera.IsPositionInFrustum(offScreen.GlobalPosition)).IsFalse();

        foreach (var character in new[] { onScreen, offScreen })
        {
            character.AnimationEvent += (action, name) =>
                fired.Add(new FiredEvent(character, action, name, AnimationClock.Now));
        }

        var start = AnimationClock.Now;

        onScreen.PlayAction(action, PlayMode.Once);
        offScreen.PlayAction(action, PlayMode.Once);

        var longestStep = await WaitForEnds(fired, action, 2);
        var endTime = AnimationClock.Now;
        var held = onScreen.GetDummyTransform(RightHandSlot);

        await WaitForFrames(HoldFrames);

        AssertThat(onScreen.GetDummyTransform(RightHandSlot)?.IsEqualApprox(held!.Value) ?? held == null)
            .OverrideFailureMessage("an action that plays one time holds its last frame").IsTrue();

        var row = (await FindRig(onScreen)).FindAction(action, Stance.Fists);
        var length = (await LoadClip(onScreen, Stance.Fists, action)).Length;
        var expected = new[] { AnimationEvent.Begin }
            .Concat(row.Events.Select(animationEvent => animationEvent.Name))
            .Append(AnimationEvent.End)
            .ToArray();
        var expectedTimes = new[] { 0.0 }
            .Concat(row.Events.Select(animationEvent => (double)animationEvent.Time))
            .Append(length)
            .ToArray();

        foreach (var character in new[] { onScreen, offScreen })
        {
            var events = fired.Where(candidate => candidate.Character == character && candidate.Action == action)
                .ToList();

            AssertThat(events.Select(candidate => candidate.Name).ToArray()).IsEqual(expected);

            for (var index = 0; index < events.Count; index++)
            {
                var clipTime = events[index].Time - start;

                AssertThat(clipTime).OverrideFailureMessage(
                        $"{events[index].Name} fired at {clipTime} s, its time is {expectedTimes[index]} s, " +
                        $"the longest frame step is {longestStep} s")
                    .IsBetween(expectedTimes[index] - EventTimeTolerance, expectedTimes[index] + longestStep);
            }
        }

        AssertThat(fired.Count(candidate => candidate.Action == action && candidate.Name == AnimationEvent.End
                                            && candidate.Time > endTime))
            .OverrideFailureMessage("an action that plays one time fires end one time").IsEqual(0);
    }

    [TestCase]
    public async Task Loop_action_fires_end_and_begin_at_the_end_of_each_cycle()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId);
        var character = await AddShown(registry, state, state);
        var fired = new List<FiredEvent>();

        character.AnimationEvent += (action, name) =>
            fired.Add(new FiredEvent(character, action, name, AnimationClock.Now));

        await WaitForFrames(1);

        character.PlayAction(Run2Action, PlayMode.Loop);

        await WaitForEnds(fired, Run2Action, 1);
        await WaitForFrames(1);

        var names = fired.Where(candidate => candidate.Action == Run2Action).Select(candidate => candidate.Name)
            .ToList();

        AssertThat(names.First()).IsEqual(AnimationEvent.Begin);
        AssertThat(names.IndexOf(AnimationEvent.Begin, 1)).IsEqual(names.IndexOf(AnimationEvent.End) + 1);
    }

    [TestCase]
    public async Task Held_item_follows_its_hand_dummy_and_a_speed_change_continues_the_clip_from_its_current_point()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId, look: HoldShortSword());
        var character = await AddShown(registry, state, state);

        await WaitForFrames(1);

        var start = AnimationClock.Now;

        character.PlayAction(Run2Action, PlayMode.Loop);

        await WaitForClock(start + PoseSeconds);

        var time = AnimationClock.Now;
        var hand = character.GetDummyTransform(RightHandSlot)!.Value;
        var body = character.GetNode<Node3D>(BodyName);
        var held = body.GetChildren().OfType<Node3D>().Single(child => child is not MeshInstance3D);
        var meshes = held.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>().ToList();
        var swordPath = await FindShortSwordPath(character);

        await TestContent.ServerContent.ModelFactory.Import(swordPath, ImportLevel.Needed, default);

        var reference = AutoFree(TestContent.ServerContent.ModelFactory.Instantiate(swordPath)!)!;
        var grip = reference.GetNodeOrNull<Node3D>(Naming.Dummy(0))?.Transform ?? Transform3D.Identity;

        AssertThat(meshes).IsNotEmpty();

        foreach (var mesh in meshes)
        {
            var posed = mesh.GlobalTransform * SkinningShader.PoseRigid(mesh, time);
            var expected = hand * grip.Inverse() * MeasureRelative(reference.GetNode<Node3D>(held.GetPathTo(mesh)),
                reference);

            AssertThat(IsClose(posed, expected, HeldItemTolerance)).OverrideFailureMessage(
                $"{mesh.Name} is posed at {posed}, the hand dummy holds it at {expected}").IsTrue();
        }

        var before = character.GetDummyTransform(RightHandSlot)!.Value;

        character.PlayAction(Run2Action, PlayMode.Loop, speed: 2f);

        AssertThat(IsClose(character.GetDummyTransform(RightHandSlot)!.Value, before, BakeTolerance)).IsTrue();
    }

    [TestCase]
    public async Task Creature_model_with_material_animation_animates_its_material()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(SkeletalWarriorTypeId);
        var character = await AddShown(registry, state, state);

        await WaitForFrames(1);

        var before = ReadOpacities(character);

        for (var frame = 0; frame < ClipFrameLimit && ReadOpacities(character).SequenceEqual(before); frame++)
        {
            await WaitForFrames(1);
        }

        AssertThat(before).IsNotEmpty();
        AssertThat(ReadOpacities(character).SequenceEqual(before)).OverrideFailureMessage(
            $"the opacity of each material stays at {string.Join(", ", before)}").IsFalse();
    }

    [TestCase]
    public async Task Ship_part_follows_the_clip_time_of_its_action()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(Ship01TypeId);
        var character = await AddShown(registry, state, state);
        var animation = await LoadClip(character, Stance.Fists, AttackAction);
        var clip = (await FindRig(character)).FindClip(AttackAction, Stance.Fists);
        var animationName = clip.Animation ?? clip.Name;

        await WaitForFrames(1);

        var start = AnimationClock.Now;

        character.PlayAction(AttackAction, PlayMode.Loop);

        await WaitForClock(start + PoseSeconds);

        var time = (AnimationClock.Now - start) % animation.Length;
        var player = FindDrivingPlayer(character);
        var root = player.GetNode(player.RootNode);
        var tracks = Enumerable.Range(0, animation.GetTrackCount())
            .Where(track => animation.TrackGetType(track) is Animation.TrackType.Position3D
                or Animation.TrackType.Rotation3D)
            .ToList();

        AssertThat(player.AssignedAnimation.ToString()).IsEqual(animationName);
        AssertThat(player.CurrentAnimationPosition).IsBetween(time - ClipTimeTolerance, time + ClipTimeTolerance);
        AssertThat(tracks).IsNotEmpty();

        foreach (var track in tracks)
        {
            var node = root.GetNode<Node3D>(animation.TrackGetPath(track));
            var error = animation.TrackGetType(track) == Animation.TrackType.Position3D
                ? node.Position.DistanceTo(animation.PositionTrackInterpolate(track, time))
                : node.Quaternion.AngleTo(animation.RotationTrackInterpolate(track, time));

            AssertThat(error).OverrideFailureMessage(
                    $"{node.Name} is {error} from its pose at {time} s of {animationName}")
                .IsLessEqual(PartPoseTolerance);
        }
    }

    [TestCase]
    public async Task Ship_part_that_plays_from_the_last_frame_holds_the_end_of_its_clip()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(Ship01TypeId);
        var character = await AddShown(registry, state, state);
        var animation = await LoadClip(character, Stance.Fists, AttackAction);

        await WaitForFrames(1);

        character.PlayAction(AttackAction, PlayMode.LastFrame);

        await WaitForFrames(1);

        AssertThat(FindDrivingPlayer(character).CurrentAnimationPosition)
            .IsBetween(animation.Length - ClipTimeTolerance, animation.Length + ClipTimeTolerance);
    }

    [TestCase]
    public async Task Ship_part_fades_to_the_clip_of_a_new_action()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(Ship01TypeId);
        var character = await AddShown(registry, state, state);
        var animation = await LoadClip(character, Stance.Fists, RunAction);
        var track = Enumerable.Range(0, animation.GetTrackCount())
            .First(index => animation.TrackGetType(index) == Animation.TrackType.Rotation3D);

        await WaitForFrames(1);

        var player = FindDrivingPlayer(character);
        var hull = player.GetNode(player.RootNode).GetNode<Node3D>(animation.TrackGetPath(track));
        var start = AnimationClock.Now;

        // The body already plays the fight idle, so another action first makes the idle start again at start.
        character.PlayAction(RunAction, PlayMode.Loop);
        character.PlayAction(Waiting2Action, PlayMode.Loop);

        await WaitForClock(start + HullRockSeconds);

        var changed = AnimationClock.Now;

        character.PlayAction(RunAction, PlayMode.Loop, Crossfade);

        await WaitForFrames(1);

        var fading = hull.Quaternion.AngleTo(animation.RotationTrackInterpolate(track, AnimationClock.Now - changed));

        await WaitForClock(changed + Crossfade + PoseSeconds);

        var faded = hull.Quaternion.AngleTo(animation.RotationTrackInterpolate(track, AnimationClock.Now - changed));

        AssertThat(fading).OverrideFailureMessage(
            $"one frame after the change the hull is {fading} rad from the new clip, so it did not fade")
            .IsGreater(MinimumFadeAngle);
        AssertThat(faded).OverrideFailureMessage(
            $"after the fade the hull is {faded} rad from the new clip").IsLessEqual(PartPoseTolerance);
    }

    [TestCase]
    public async Task Remove_all_takes_every_character_out_of_the_registry_and_the_scene_and_every_nameplate_off_its_layer()
    {
        using var log = new CaptureLog();
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId);
        var monster = CreatePlayerState(WeirdMonsterTypeId) with
        {
            WorldId = 2, ControlType = CharacterControlType.Monster
        };

        registry.Add(player, player);
        registry.Add(monster, player);

        registry.RemoveAll();

        AssertThat(registry.Characters.Any()).IsFalse();
        AssertThat(registry.Find(monster.WorldId)).IsNull();
        AssertThat(_characterRoot.GetChildren().OfType<Character>().Any()).IsFalse();

        await WaitForFrames(FramesAfterRemoval);

        AssertThat(_characterRoot.GetChildren().OfType<NameplateLayer>().Single().GetChildren().OfType<Nameplate>()
            .Any()).IsFalse();
        AssertThat(log.Errors.ToList()).IsEmpty();
    }

    [TestCase]
    public async Task Standing_crowd_allocates_little_managed_memory()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId);

        var crowd = Enumerable.Range(1, StandingCrowdSize)
            .Select(worldId => registry.Add(
                CreatePlayerState(LanceTypeId, (uint)worldId) with { LifeState = CharacterLifeState.Idle }, player))
            .ToList();

        foreach (var character in crowd)
        {
            await WaitForBody(character);
        }

        await WaitForFrames(WarmUpFrames);

        var before = GC.GetAllocatedBytesForCurrentThread();

        await WaitForFrames(MeasuredFrames);

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        AssertThat(allocated).OverrideFailureMessage($"bytes allocated over {MeasuredFrames} frames: {allocated}")
            .IsLess(StandingCrowdAllocationLimit);
    }

    [TestCase]
    public async Task Show_all_names_held_shows_the_name_and_hp_bar_of_a_stranger_until_release()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId, PlayerWorldId);
        var stranger = (await AddShown(registry, CreatePlayerState(LanceTypeId, StrangerWorldId), player)).Nameplate;

        await LookAt(registry.Find(StrangerWorldId)!);

        AssertThat(stranger.IsVisibleInTree()).IsFalse();

        Input.ActionPress(InputActionName.ShowAllNames);
        await WaitForFrames(2);

        AssertThat(stranger.IsVisibleInTree()).IsTrue();
        AssertThat(stranger.NameLabel.IsVisibleInTree()).IsTrue();
        AssertThat(stranger.BarGroup.IsVisibleInTree()).IsTrue();

        Input.ActionRelease(InputActionName.ShowAllNames);
        await WaitForFrames(2);

        AssertThat(stranger.IsVisibleInTree()).IsFalse();
    }

    [TestCase]
    public async Task Nearer_of_two_overlapping_nameplates_shows_on_top()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId, PlayerWorldId, teamLeaderId: TeamLeaderId);
        var near = await AddShown(registry, player, player);
        var far = await AddShown(registry, CreatePlayerState(LanceTypeId, StrangerWorldId, new System.Numerics.Vector2(0f, 5f),
            TeamLeaderId), player);

        await LookAlong(near.Nameplate, far.Nameplate);

        AssertThat(near.Nameplate.IsVisibleInTree()).IsTrue();
        AssertThat(far.Nameplate.IsVisibleInTree()).IsTrue();
        var nearRect = near.Nameplate.NameLabel.GetGlobalRect();
        var farRect = far.Nameplate.NameLabel.GetGlobalRect();

        AssertThat(nearRect.Intersects(farRect)).OverrideFailureMessage($"{nearRect} and {farRect} do not overlap")
            .IsTrue();
        AssertThat(near.Nameplate.ZIndex).IsGreater(far.Nameplate.ZIndex);
    }

    [TestCase]
    public async Task Nameplate_behind_the_camera_hides()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId, PlayerWorldId);
        var character = await AddShown(registry, player, player);

        await LookAt(character);

        AssertThat(character.Nameplate.IsVisibleInTree()).IsTrue();

        _camera.RotateY(Mathf.Pi);
        await WaitForFrames(1);

        AssertThat(character.Nameplate.IsVisibleInTree()).IsFalse();
    }

    [TestCase]
    public async Task Standing_character_that_faces_its_target_does_not_process_its_motion()
    {
        var motion = await AddStandingMotion();

        AssertThat(motion.IsProcessing()).IsFalse();
    }

    [TestCase]
    public async Task Death_stops_the_walk_and_a_dead_character_takes_no_new_path()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId);
        var character = registry.Add(state, state);

        await WaitForFrames(2);

        character.Motion.Walk([new Vector2(20f, 0f)]);

        await WaitForFrames(2);

        character.Die();
        var diedAt = character.Motion.MapPosition;
        character.Motion.Walk([new Vector2(0f, 20f)]);

        await WaitForFrames(HoldFrames);

        AssertThat(character.Motion.IsMoving).IsFalse();
        AssertThat(character.Motion.MapPosition).IsEqual(diedAt);
    }

    [TestCase]
    public async Task A_dead_monster_with_a_fade_out_shows_its_body_until_the_fade_ends()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId);
        var monster = await AddShown(registry, CreatePlayerState(WeirdMonsterTypeId, StrangerWorldId), player);
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        monster.Die();
        await WaitForFrames(HoldFrames);

        AssertThat(monster.IsBodyShown).IsTrue();

        while (monster.IsBodyShown && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }

        AssertThat(monster.IsBodyShown).IsFalse();
        AssertThat(monster.IsInsideTree()).IsTrue();
    }

    [TestCase]
    public async Task An_arc_carries_the_dead_character_to_its_end()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(WeirdMonsterTypeId);
        var character = registry.Add(state, state);

        await WaitForFrames(2);

        var end = character.Motion.MapPosition + new Vector2(0f, 1.5f);

        character.Die();
        character.Motion.ArcTo(end);
        await WaitForSettle(character.Motion);

        AssertThat(character.Motion.IsProcessing()).IsFalse();
        AssertThat(character.Motion.MapPosition).IsEqual(end);
    }

    [TestCase]
    public async Task An_arc_under_1_meter_is_lower_than_a_longer_arc()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(WeirdMonsterTypeId);
        var character = registry.Add(state, state);

        await WaitForFrames(2);

        var shortRise = await MeasureArcRise(character, new Vector2(0f, 0.6f));
        var longRise = await MeasureArcRise(character, new Vector2(0f, 1.5f));

        AssertThat(shortRise).IsBetween(0.2f, 0.3f);
        AssertThat(longRise).IsBetween(0.4f, 0.5f);
    }

    [TestCase]
    public async Task A_push_back_slides_the_character_to_the_point_with_no_run_pose()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId);
        var character = await AddShown(registry, player, player);
        var fired = RecordEvents(character);
        var point = character.Motion.MapPosition + new Vector2(1f, 0f);

        character.Motion.PushTo(point);
        await WaitForSettle(character.Motion);

        AssertThat(character.Motion.MapPosition).IsEqual(point);
        AssertThat(ReadBegunActions(fired)).NotContains(RunAction, Run2Action);
    }

    [TestCase]
    public async Task Walk_starts_the_motion_and_arrival_stops_it()
    {
        var motion = await AddStandingMotion();

        motion.Walk([new Vector2(0.5f, 0f)]);

        AssertThat(motion.IsProcessing()).IsTrue();

        await WaitForSettle(motion);

        AssertThat(motion.IsProcessing()).IsFalse();
        AssertThat(motion.MapPosition.IsEqualApprox(new Vector2(0.5f, 0f))).IsTrue();
    }

    [TestCase]
    public async Task Appended_path_starts_the_motion()
    {
        var motion = await AddStandingMotion();

        motion.Append([new Vector2(0.5f, 0f)]);

        AssertThat(motion.IsProcessing()).IsTrue();
    }

    [TestCase]
    public async Task Rest_turns_to_its_angle_plays_the_seat_action_one_time_and_holds_its_last_frame()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId);
        var character = await AddShown(registry, state, state);
        var fired = RecordEvents(character);

        character.Rest(RestAngle);
        await WaitForEnds(fired, SeatAction, 1);

        await AssertHoldsLastFrame(character);
        AssertThat(ReadBegunActions(fired)).ContainsExactly(SeatAction);
        AssertThat(character.State.IsResting).IsTrue();
        AssertThat(character.Motion.Yaw).IsEqual(RestAngle);
    }

    [TestCase]
    public async Task Stand_up_after_rest_in_a_fight_zone_plays_the_fight_waiting_action()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId);
        var character = await AddShown(registry, state, state);
        var fired = RecordEvents(character);

        character.Rest(RestAngle);
        character.StandUp();

        AssertThat(ReadBegunActions(fired)).ContainsExactly(SeatAction, Waiting2Action);
        AssertThat(character.State.IsResting).IsFalse();
    }

    [TestCase]
    public async Task Character_that_is_in_rest_when_seen_shows_the_last_frame_of_the_seat_action_at_once()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId, PlayerWorldId);
        var state = CreatePlayerState(LanceTypeId, StrangerWorldId) with { IsResting = true };
        var character = registry.Add(state, player);
        var fired = RecordEvents(character);

        await WaitForBody(character);

        await AssertHoldsFrameFor(character, SeatHoldSeconds);
        AssertThat(ReadBegunActions(fired)).ContainsExactly(SeatAction);
    }

    [TestCase(SitAction)]
    [TestCase(LeanAction)]
    public async Task Take_posture_runs_onto_the_anchor_turns_to_its_angle_and_then_loops_its_action_at_the_pose_height(
        int action)
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId, position: StandOffPoint);
        var character = await AddShown(registry, state, state);
        var fired = RecordEvents(character);
        var posed = new List<PlacedPose>();

        character.AnimationEvent += (begun, name) =>
        {
            if (begun == action && name == AnimationEvent.Begin)
            {
                posed.Add(new PlacedPose(character.Motion.MapPosition, character.Motion.Yaw, character.Position.Y));
            }
        };

        character.TakePosture(new CharacterPosture(action, PostureAngle, AnchorPoint, PoseHeight));

        AssertThat(character.State.Posture).IsNull();

        await WaitForEnds(fired, action, 2);

        AssertThat(ReadBegunActions(fired).Distinct()).ContainsExactly(Run2Action, action);
        AssertThat(posed[0].Position).IsEqual(new Vector2(AnchorPoint.X, AnchorPoint.Y));
        AssertThat(posed[0].Yaw).IsEqual(PostureAngle);
        AssertThat(posed[0].Height).IsEqualApprox(PoseHeight, PositionTolerance);
        AssertThat(character.State.Posture).IsNotNull();
    }

    [TestCase]
    public async Task Stand_up_during_the_run_onto_the_anchor_stops_the_run_and_plays_no_pose()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId, position: StandOffPoint);
        var character = await AddShown(registry, state, state);
        var fired = RecordEvents(character);

        character.TakePosture(new CharacterPosture(SitAction, PostureAngle, AnchorPoint, PoseHeight));

        await WaitForFrames(1);

        character.StandUp();

        await WaitForFrames(HoldFrames);

        AssertThat(ReadBegunActions(fired)).Contains(Run2Action).NotContains(SitAction);
        AssertThat(character.State.Posture).IsNull();
        AssertThat(character.Motion.IsMoving).IsFalse();
        AssertThat(character.Motion.MapPosition).IsNotEqual(new Vector2(AnchorPoint.X, AnchorPoint.Y));
    }

    [TestCase]
    public async Task Rest_during_rest_turns_to_the_new_angle_and_does_not_play_the_seat_action_again()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId);
        var character = await AddShown(registry, state, state);
        var fired = RecordEvents(character);

        character.Rest(RestAngle);
        await WaitForEnds(fired, SeatAction, 1);

        character.Rest(SecondRestAngle);
        await WaitForSettle(character.Motion);

        AssertThat(ReadBegunActions(fired)).ContainsExactly(SeatAction);
        AssertThat(character.Motion.Yaw).IsEqual(SecondRestAngle);
        AssertThat(character.State.IsResting).IsTrue();
    }

    [TestCase]
    public async Task Rest_posture_and_stand_up_fade_from_the_last_action()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId, PlayerWorldId, AnchorPoint);
        var fading = await AddShown(registry, player, player);
        var reference = await AddShown(registry, CreatePlayerState(LanceTypeId, StrangerWorldId, AnchorPoint),
            player);

        await WaitForFrames(1);

        fading.Rest(RestAngle);
        reference.PlayAction(SeatAction, PlayMode.Once);
        await AssertFadesToReference(fading, reference);

        fading.TakePosture(new CharacterPosture(SitAction, PostureAngle, AnchorPoint, PoseHeight));
        reference.PlayAction(SitAction, PlayMode.Loop);
        await AssertFadesToReference(fading, reference);

        fading.StandUp();
        reference.PlayAction(WaitingAction, PlayMode.Loop);
        await AssertFadesToReference(fading, reference);
    }

    [TestCase]
    public async Task Stand_up_after_a_posture_puts_the_character_back_on_the_ground_and_plays_waiting()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId, position: AnchorPoint);
        var character = await AddShown(registry, state, state);
        var groundHeight = character.Position.Y;
        var fired = RecordEvents(character);

        character.TakePosture(new CharacterPosture(SitAction, PostureAngle, AnchorPoint, PoseHeight));
        character.StandUp();

        AssertThat(character.Position.Y).IsEqualApprox(groundHeight, PositionTolerance);
        AssertThat(character.State.Posture).IsNull();
        AssertThat(ReadBegunActions(fired)).ContainsExactly(SitAction, Waiting2Action);
    }

    [TestCase]
    public async Task Character_that_is_in_a_posture_when_seen_shows_in_it_at_once()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId, PlayerWorldId);
        var state = CreatePlayerState(LanceTypeId, StrangerWorldId, StandOffPoint) with
        {
            Posture = new CharacterPosture(LeanAction, PostureAngle, AnchorPoint, PoseHeight)
        };
        var character = registry.Add(state, player);
        var fired = RecordEvents(character);

        AssertThat(character.Motion.MapPosition).IsEqual(new Vector2(AnchorPoint.X, AnchorPoint.Y));
        AssertThat(character.Position.Y).IsEqualApprox(PoseHeight, PositionTolerance);
        AssertThat(character.Motion.Yaw).IsEqual(PostureAngle);

        await WaitForBody(character);

        AssertThat(ReadBegunActions(fired)).ContainsExactly(LeanAction);
    }

    [TestCase]
    public async Task Speed_change_starts_the_motion()
    {
        var motion = await AddStandingMotion();

        motion.ChangeSpeed(2f);

        AssertThat(motion.IsProcessing()).IsTrue();
    }

    private static CharacterState CreatePlayerState(int typeId, uint worldId = 1,
        System.Numerics.Vector2 position = default, uint teamLeaderId = 0, CharacterLook? look = null,
        ShipLook? shipLook = null)
    {
        return new CharacterState(worldId, CharacterControlType.Player, typeId, "Tester",
            position, 0, 0, teamLeaderId, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0,
            0, 0, 4.8f, look, shipLook, worldId, "Tester");
    }

    private static CharacterLook HoldShortSword()
    {
        return HoldItem(ShortSwordItemId);
    }

    private static async Task<CharacterLook> CreateWornAndHeldLook(int bodyModelIndex = 0)
    {
        var content = TestContent.ServerContent;
        var items = await content.TableReader.ReadItems();

        (await content.TableReader.ReadCharacters()).TryGetById(LanceTypeId, out var lance);

        var defaultBody = ((PlayerBody)lance!.Body).DefaultItemIds.GetValueOrDefault(EquipmentSlot.Body);
        var worn = items.Where(item => item.Id != defaultBody && item.CanEquipAt((int)EquipmentSlot.Body)
                                       && item.ModelPathFor(lance.Body.RigId) is { } path
                                       && File.Exists(Path.Combine(content.ContentRoot.Folder, path)))
            .DistinctBy(item => item.ModelPathFor(lance.Body.RigId))
            .ElementAt(bodyModelIndex);
        var equipment = HoldShortSword().EquipmentIds.ToArray();

        equipment[(int)EquipmentSlot.Body] = worn.Id;

        return new CharacterLook(0, equipment);
    }

    private static async Task<CharacterEntry> CreateMissingModelEntry()
    {
        (await TestContent.ServerContent.TableReader.ReadCharacters()).TryGetById(WeirdMonsterTypeId, out var monster);

        return new CharacterEntry
        {
            Id = MissingModelTypeId, Name = "Missing Model", Size = monster!.Size,
            Body = new CreatureBody { Kind = CharacterKind.Creature, RigId = monster.Body.RigId, ModelPath = MissingModel },
        };
    }

    private static ModelFactory CreateModelFactoryWithNoImports()
    {
        return new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);
    }

    private static ulong[] ReadMeshes(Character character)
    {
        return character.GetNode(BodyName).FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .Select(mesh => mesh.Mesh.GetInstanceId())
            .Order()
            .ToArray();
    }

    private static async Task<Character> AddShown(CharacterRegistry registry, CharacterState state,
        CharacterState player)
    {
        var character = registry.Add(state, player);

        await WaitForBody(character);

        return character;
    }

    private async Task WaitForEffectCount(Func<int, bool> isDone)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (!isDone(_effectRenderer.Manager.EffectCount) && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }
    }

    private static async Task<ulong[]> WaitForMeshChange(Character character, ulong[] before)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);
        var meshes = before;

        while (meshes.SequenceEqual(before) && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);

            meshes = ReadMeshes(character);

            AssertThat(character.GetNode<Node3D>(BodyName).IsVisibleInTree()).IsTrue();
        }

        AssertThat(meshes.SequenceEqual(before)).OverrideFailureMessage(
            $"the look of {character.State.Name} did not change in {BodySecondsLimit} s").IsFalse();

        return meshes;
    }

    private static async Task WaitForBody(Character character)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (!character.IsBodyShown && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }

        AssertThat(character.IsBodyShown).OverrideFailureMessage(
            $"the body of {character.State.Name} did not show in {BodySecondsLimit} s").IsTrue();
    }

    private static CharacterLook HoldItem(int itemId)
    {
        var equipment = new int[RightHandSlot + 1];

        equipment[RightHandSlot] = itemId;

        return new CharacterLook(0, equipment);
    }

    private static async Task<string> FindShortSwordPath(Character character)
    {
        (await TestContent.ServerContent.TableReader.ReadItems()).TryGetById(ShortSwordItemId, out var item);

        return item!.ModelPathFor(character.Entry.Body.RigId)!;
    }

    private static async Task<string> CopyContent(ItemEntry heldItem)
    {
        var source = TestContent.ServerContent.ContentRoot.Folder;
        var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var characters = await TestContent.ServerContent.TableReader.ReadCharacters();

        characters.TryGetById(LanceTypeId, out var lance);
        (await TestContent.ServerContent.TableReader.ReadRigs()).TryGetById(lance!.Body.RigId, out var rig);

        var files = rig!.Clips.Select(clip => clip.FilePath)
            .Append(rig.SkeletonPath)
            .Append(heldItem.ModelPathFor(lance.Body.RigId))
            .Concat(HeldItemTextures)
            .Distinct();

        foreach (var file in files)
        {
            var target = Path.Combine(folder, file);

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(source, file), target);
        }

        return folder;
    }

    private static async Task<RigEntry> FindRig(Character character)
    {
        (await TestContent.ServerContent.TableReader.ReadRigs()).TryGetById(character.Entry.Body.RigId, out var rig);

        return rig!;
    }

    private static async Task<Animation> LoadClip(Character character, Stance stance, int action)
    {
        var clip = (await FindRig(character)).FindClip(action, stance);
        var animationName = clip.Animation ?? clip.Name;
        var path = clip.FilePath ?? await FindRigPath(character);

        await TestContent.ServerContent.ModelFactory.ImportCharacter(path, ImportLevel.Needed, default);

        var model = AutoFree(TestContent.ServerContent.ModelFactory.InstantiateCharacter(path)!)!;

        return model.FindChildren("*", nameof(AnimationPlayer), owned: false)
            .Cast<AnimationPlayer>()
            .First(player => player.HasAnimation(animationName))
            .GetAnimation(animationName);
    }

    private static async Task<string> FindRigPath(Character character)
    {
        return character.Entry.Body switch
        {
            CreatureBody creature => creature.ModelPath,
            ShipBody ship => ship.PartPaths[(ShipSlot)ShipSlots.Driving],
            _ => (await FindRig(character)).SkeletonPath,
        };
    }

    private static AnimationPlayer FindDrivingPlayer(Character character)
    {
        return character.GetNode(BodyName).FindChildren("*", nameof(AnimationPlayer), owned: false)
            .Cast<AnimationPlayer>()
            .Single(player => player.CallbackModeProcess == AnimationMixer.AnimationCallbackModeProcess.Manual);
    }

    private static float[] ReadOpacities(Character character)
    {
        return character.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .SelectMany(mesh => Enumerable.Range(0, mesh.Mesh.GetSurfaceCount()).Select(mesh.Mesh.SurfaceGetMaterial))
            .OfType<ShaderMaterial>()
            .Select(material => material.GetShaderParameter(OpacityParameter).AsSingle())
            .ToArray();
    }

    private static Transform3D MeasureRelative(Node3D node, Node ancestor)
    {
        var relative = Transform3D.Identity;

        for (var current = node; current != null && current != ancestor; current = current.GetParentOrNull<Node3D>())
        {
            relative = current.Transform * relative;
        }

        return relative;
    }

    private static bool IsClose(Transform3D actual, Transform3D expected, float tolerance)
    {
        return actual.Origin.DistanceTo(expected.Origin) <= tolerance
               && actual.Basis.Column0.DistanceTo(expected.Basis.Column0) <= tolerance
               && actual.Basis.Column1.DistanceTo(expected.Basis.Column1) <= tolerance
               && actual.Basis.Column2.DistanceTo(expected.Basis.Column2) <= tolerance;
    }

    private static async Task WaitForClock(double time)
    {
        for (var frame = 0; frame < ClipFrameLimit && AnimationClock.Now < time; frame++)
        {
            await WaitForFrames(1);
        }
    }

    private static List<FiredEvent> RecordEvents(Character character)
    {
        var fired = new List<FiredEvent>();

        character.AnimationEvent += (action, name) =>
            fired.Add(new FiredEvent(character, action, name, AnimationClock.Now));

        return fired;
    }

    private static async Task AssertFadesToReference(Character fading, Character reference)
    {
        var changed = AnimationClock.Now;

        await WaitForClock(changed + (Crossfade / 2f));

        var during = MeasureHandOffset(fading, reference);

        await WaitForClock(changed + Crossfade + PoseSeconds);

        var after = MeasureHandOffset(fading, reference);

        AssertThat(during).OverrideFailureMessage(
            $"in the fade the hand is {during} m from the hand of the new action, so it did not fade")
            .IsGreater(MinimumFadeDistance);
        AssertThat(after).OverrideFailureMessage($"after the fade the hand is {after} m from the new action")
            .IsLessEqual(BakeTolerance);
    }

    private static float MeasureHandOffset(Character fading, Character reference)
    {
        return MeasureHand(fading).DistanceTo(MeasureHand(reference));
    }

    private static Vector3 MeasureHand(Character character)
    {
        return (character.GetNode<Node3D>(BodyName).GlobalTransform.AffineInverse()
                * character.GetDummyTransform(RightHandSlot)!.Value).Origin;
    }

    private static async Task AssertHoldsLastFrame(Character character)
    {
        var ended = character.GetDummyTransform(RightHandSlot)!.Value;

        await WaitForFrames(HoldFrames);

        AssertThat(IsClose(character.GetDummyTransform(RightHandSlot)!.Value, ended, BakeTolerance)).IsTrue();
    }

    private static async Task AssertHoldsFrameFor(Character character, double seconds)
    {
        var shown = character.GetDummyTransform(RightHandSlot)!.Value;

        await WaitForClock(AnimationClock.Now + seconds);

        AssertThat(IsClose(character.GetDummyTransform(RightHandSlot)!.Value, shown, BakeTolerance)).IsTrue();
    }

    private static int[] ReadBegunActions(List<FiredEvent> fired)
    {
        return fired.Where(candidate => candidate.Name == AnimationEvent.Begin)
            .Select(candidate => candidate.Action)
            .ToArray();
    }

    private static async Task<double> WaitForEnds(List<FiredEvent> fired, int action, int count)
    {
        var longestStep = 0.0;

        for (var frame = 0;
             frame < ClipFrameLimit
             && fired.Count(candidate => candidate.Action == action && candidate.Name == AnimationEvent.End) < count;
             frame++)
        {
            var before = AnimationClock.Now;

            await WaitForFrames(1);

            longestStep = Math.Max(longestStep, AnimationClock.Now - before);
        }

        return longestStep;
    }

    private static async Task<Node3D> InstantiateRig(Character character)
    {
        var rigPath = await FindRigPath(character);

        await TestContent.ServerContent.ModelFactory.ImportBaked(rigPath, rigPath, ImportLevel.Needed, default);

        return TestContent.ServerContent.ModelFactory.InstantiateRig(rigPath)!.Root;
    }

    private async Task AssertDummiesMatchClip(Character character, Stance stance, int action, double clipStart)
    {
        var animation = await LoadClip(character, stance, action);
        var reference = await InstantiateRig(character);
        var time = AnimationClock.Now - clipStart;
        var dummies = reference.FindChildren(DummyPattern, owned: false).Cast<Node3D>().ToList();
        var toBody = character.GetNode<Node3D>(BodyName).GlobalTransform.AffineInverse();
        var actual = dummies.Select(dummy => character.GetDummyTransform(ReadDummyId(dummy)))
            .Select(transform => toBody * transform!.Value)
            .ToList();
        var player = new AnimationPlayer
        {
            CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual,
        };
        var library = new AnimationLibrary();

        library.AddAnimation(ReferenceClip, animation);
        reference.AddChild(player);
        player.AddAnimationLibrary("", library);
        _characterRoot.AddChild(reference);
        AutoFree(reference);

        var clipTime = time % animation.Length;
        var frameRate = Mathf.CeilToInt((float)animation.Length * AnimationRate.FramesPerSecond - 0.001f) / animation.Length;
        var frame = Math.Floor(clipTime * frameRate);

        player.Play(ReferenceClip);

        var before = await PoseDummies(player, reference, dummies, frame / frameRate);
        var after = await PoseDummies(player, reference, dummies, (frame + 1) / frameRate);
        var atTime = await PoseDummies(player, reference, dummies, clipTime);

        AssertThat(dummies).IsNotEmpty();

        for (var index = 0; index < dummies.Count; index++)
        {
            var blend = Blend(before[index], after[index], (float)(clipTime * frameRate - frame));

            AssertThat(IsClose(actual[index], blend, BakeTolerance)).OverrideFailureMessage(
                    $"{dummies[index].Name} at {time} s of {action} in {stance}: {actual[index]}, " +
                    $"the animation player gives {blend} between its frames")
                .IsTrue();
            AssertThat(IsClose(actual[index], atTime[index], BlendTolerance)).OverrideFailureMessage(
                    $"{dummies[index].Name} at {time} s of {action} in {stance}: {actual[index]}, " +
                    $"the animation player gives {atTime[index]}")
                .IsTrue();
        }
    }

    private static async Task<List<Transform3D>> PoseDummies(AnimationPlayer player, Node3D reference,
        List<Node3D> dummies, double time)
    {
        player.Seek(time, update: true);

        await WaitForFrames(ReferencePoseFrames);

        return dummies.Select(dummy => MeasureRelative(dummy, reference)).ToList();
    }

    private static Transform3D Blend(Transform3D from, Transform3D to, float weight)
    {
        return new Transform3D(
            from.Basis.Column0.Lerp(to.Basis.Column0, weight),
            from.Basis.Column1.Lerp(to.Basis.Column1, weight),
            from.Basis.Column2.Lerp(to.Basis.Column2, weight),
            from.Origin.Lerp(to.Origin, weight));
    }

    private static uint ReadDummyId(Node dummy)
    {
        Naming.TryParseDummy(dummy.Name, out var dummyId);

        return dummyId;
    }

    private static void StartNavy()
    {
        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
    }

    private static async Task WaitForFrames(int count)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task<float> MeasureArcRise(Character character, Vector2 offset)
    {
        var groundY = character.GlobalPosition.Y;
        var rise = 0f;

        character.Motion.ArcTo(character.Motion.MapPosition + offset);

        for (var frame = 0; frame < SettleFrameLimit && character.Motion.IsProcessing(); frame++)
        {
            await WaitForFrames(1);
            rise = Mathf.Max(rise, character.GlobalPosition.Y - groundY);
        }

        return rise;
    }

    private static async Task WaitForSettle(CharacterMotion motion)
    {
        for (var frame = 0; frame < SettleFrameLimit && motion.IsProcessing(); frame++)
        {
            await WaitForFrames(1);
        }
    }

    private async Task LookAt(Character character)
    {
        await WaitForFrames(1);

        _camera.GlobalPosition = character.GlobalPosition + CameraOffset;
        _camera.GlobalRotation = Vector3.Zero;

        await WaitForFrames(2);
    }

    private async Task LookAlong(Nameplate near, Nameplate far)
    {
        await WaitForFrames(1);

        var nearHead = near.HeadPosition;
        var farHead = far.HeadPosition;

        _camera.LookAtFromPosition(nearHead + (nearHead - farHead).Normalized() * CameraOffset.Length(), farHead);

        await WaitForFrames(2);
    }

    private async Task<CharacterMotion> AddStandingMotion()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId);
        var motion = registry.Add(state, state).Motion;

        await WaitForFrames(2);

        return motion;
    }

    private async Task<CharacterRegistry> CreateRegistry(ModelFactory? modelFactory = null,
        ItemTable? itemTable = null, CharacterTable? characterTable = null)
    {
        var content = TestContent.ServerContent;
        var tables = content.TableReader;
        var source = content.ContentRoot.Source;
        var mapEntry = new MapLookup(await tables.ReadMaps(), source).FindById(ArgentMapId);
        var nameplates = AutoFree(new NameplateLayer
        {
            NameplateScene = GD.Load<PackedScene>("res://Features/Characters/Nameplate.tscn")
        })!;

        _camera = AutoFree(new FollowCamera())!;

        _characterRoot.AddChild(_camera);
        _characterRoot.AddChild(nameplates);

        StartNavy();
        nameplates.Setup(_camera, new InputGate(), new Localizer("en"));

        var effectRenderer = new EffectRenderer();

        effectRenderer.Setup(content.TextureCache, content.ModelFactory, content.EffectLibrary, tables);
        _characterRoot.AddChild(effectRenderer);
        _effectRenderer = effectRenderer;

        return new CharacterRegistry(_characterRoot, nameplates, characterTable ?? await tables.ReadCharacters(),
            modelFactory ?? content.ModelFactory, content.TextureCache, await tables.ReadRigs(), itemTable ?? await tables.ReadItems(),
            await tables.ReadRefineEffects(), await tables.ReadGems(), await tables.ReadShips(),
            await tables.ReadShipParts(),
            new MapGrid(await new MapReader(source).Open(mapEntry.MapPath), chunkCacheCapacity: 64),
            effectRenderer, new HitQueue(TimeProvider.System, HitWaitLimit), await tables.ReadSkillStates(),
            new PositionalSound(TestAudioSystem.Shared, _camera, _characterRoot));
    }

    private record PlacedPose(Vector2 Position, float Yaw, float Height);

    private record FiredEvent(Character Character, int Action, string Name, double Time);
}
