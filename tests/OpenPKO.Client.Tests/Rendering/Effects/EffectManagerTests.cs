using System;
using System.Linq;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Assets.Effects;
using static OpenPKO.Client.Tests.Rendering.Effects.BatchInstances;

namespace OpenPKO.Client.Tests.Rendering.Effects;

public class EffectManagerTests
{
    private const float Tolerance = 1e-4f;

    private static readonly DrawKey Plane = new DrawKey(BuiltInMesh.RectPlane, "textures/effect/glow.png",
        BlendClass.Additive, Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);

    private EffectManager _manager;

    private record BatchCount(string Texture, int Count);

    [SetUp]
    public void CreateManager()
    {
        _manager = new EffectManager();
    }

    private static SubEffectKey Key(float time, Vector3 position = default, Vector3? scale = null,
        Vector3 angleDegrees = default, Color? color = null)
    {
        return new SubEffectKey(time, scale ?? Vector3.One, angleDegrees * (Mathf.Pi / 180f), position,
            color ?? Colors.White);
    }

    private static ModelEffectDefinition Effect(params SubEffectDefinition[] subEffects)
    {
        return new ModelEffectDefinition(subEffects);
    }

    private static SubEffectDefinition Track(params SubEffectKey[] keys)
    {
        return new SubEffectDefinition([Plane], keys);
    }

    private static SubEffectDefinition Track(DrawKey drawKey, params SubEffectKey[] keys)
    {
        return new SubEffectDefinition([drawKey], keys);
    }

    private EffectBatch OnlyBatch()
    {
        return _manager.Batches.Single(batch => batch.Count > 0);
    }

    private Vector3 OnlyPosition()
    {
        return TransformAt(OnlyBatch(), 0).Origin;
    }

    private static void AssertNear(Vector3 actual, Vector3 expected)
    {
        Assert.That(actual.DistanceTo(expected), Is.LessThan(Tolerance), $"{actual} is not {expected}");
    }

    [Test]
    public void A_sub_effect_stands_at_its_key_position_from_the_emitter_with_its_scale_and_color()
    {
        var emitter = new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), new Vector3(10, 0, 0));

        _manager.Start(Effect(Track(Key(1, new Vector3(1, 2, 3), new Vector3(2, 2, 2),
            color: new Color(1, 0.5f, 0, 0.25f)))), emitter, loops: true);
        _manager.Step(0.1f);

        var instance = TransformAt(OnlyBatch(), 0);

        AssertNear(instance.Origin, new Vector3(13, 2, -1));
        Assert.That(instance.Basis.X.Length(), Is.EqualTo(2).Within(Tolerance));
        Assert.That(ColorAt(OnlyBatch(), 0), Is.EqualTo(new Color(1, 0.5f, 0, 0.25f)));
    }

    [Test]
    public void Values_between_two_keys_blend_by_the_time_spent_in_the_first_key()
    {
        _manager.Start(Effect(Track(
            Key(1, Vector3.Zero, color: new Color(1, 1, 1, 0)),
            Key(1, new Vector3(2, 0, 0), color: new Color(1, 1, 1, 1)))), Transform3D.Identity, loops: true);
        _manager.Step(0.25f);

        AssertNear(OnlyPosition(), new Vector3(0.5f, 0, 0));
        Assert.That(ColorAt(OnlyBatch(), 0).A, Is.EqualTo(0.25f).Within(Tolerance));
    }

    [Test]
    public void The_last_key_blends_back_to_the_first_key()
    {
        _manager.Start(Effect(Track(Key(1, Vector3.Zero), Key(1, new Vector3(2, 0, 0)))), Transform3D.Identity,
            loops: true);
        _manager.Step(1.5f);

        AssertNear(OnlyPosition(), new Vector3(1, 0, 0));
    }

    [Test]
    public void The_angle_turns_about_Y_then_X_then_Z()
    {
        // The original yaw and pitch of 90 degrees each, in the client axes.
        _manager.Start(Effect(Track(Key(1, angleDegrees: new Vector3(-90, 0, -90)))), Transform3D.Identity,
            loops: true);
        _manager.Step(0.1f);

        var basis = TransformAt(OnlyBatch(), 0).Basis;

        AssertNear(basis.X, new Vector3(0, -1, 0));
        AssertNear(basis.Y, new Vector3(0, 0, -1));
        AssertNear(basis.Z, new Vector3(1, 0, 0));
    }

    [Test]
    public void A_billboard_keeps_its_scale_and_has_no_angle()
    {
        var billboard = Plane with { Billboard = true };

        _manager.Start(Effect(Track(billboard,
            Key(1, scale: new Vector3(2, 3, 4), angleDegrees: new Vector3(0, 90, 0)))), Transform3D.Identity, loops: true);
        _manager.Step(0.1f);

        var basis = TransformAt(OnlyBatch(), 0).Basis;

        AssertNear(basis.X, new Vector3(2, 0, 0));
        AssertNear(basis.Y, new Vector3(0, 3, 0));
        AssertNear(basis.Z, new Vector3(0, 0, 4));
    }

    [Test]
    public void A_sub_effect_that_ends_first_waits_until_the_longest_one_ends()
    {
        _manager.Start(Effect(Track(Key(1)), Track(Key(1), Key(1))), Transform3D.Identity, loops: true);

        _manager.Step(1.5f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(1));
    }

    [Test]
    public void A_looping_effect_starts_again_after_its_longest_sub_effect()
    {
        _manager.Start(Effect(Track(Key(1, Vector3.Zero), Key(1, new Vector3(2, 0, 0))), Track(Key(1))),
            Transform3D.Identity, loops: true);

        _manager.Step(1.5f);
        _manager.Step(0.75f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(2));
        AssertNear(TransformAt(OnlyBatch(), 0).Origin, new Vector3(0.5f, 0, 0));
    }

    [Test]
    public void An_effect_that_does_not_loop_ends_after_its_longest_sub_effect()
    {
        _manager.Start(Effect(Track(Key(1)), Track(Key(1), Key(1))), Transform3D.Identity, loops: false);

        _manager.Step(1.5f);
        _manager.Step(0.75f);

        Assert.That(_manager.InstanceCount, Is.Zero);
    }

    [Test]
    public void Many_short_steps_come_to_the_same_values_as_one_long_step()
    {
        var effect = Effect(Track(Key(0.3f, Vector3.Zero), Key(0.5f, new Vector3(3, 0, 0)),
            Key(0.2f, new Vector3(0, 1, 0))));
        var other = new EffectManager();

        _manager.Start(effect, Transform3D.Identity, loops: true);
        other.Start(effect, Transform3D.Identity, loops: true);

        for (var i = 0; i < 10; i++)
        {
            _manager.Step(0.137f);
        }

        other.Step(1.37f);

        AssertNear(OnlyPosition(), TransformAt(other.Batches.Single(), 0).Origin);
    }

    [Test]
    public void A_key_with_no_time_is_passed_over()
    {
        _manager.Start(Effect(Track(Key(0, new Vector3(9, 9, 9)), Key(1, new Vector3(2, 0, 0)), Key(1))),
            Transform3D.Identity, loops: true);
        _manager.Step(0.5f);

        AssertNear(OnlyPosition(), new Vector3(1, 0, 0));
    }

    [Test]
    public void Sub_effects_with_one_draw_key_share_one_batch()
    {
        var other = Plane with { Texture = "textures/effect/smoke.png" };
        var effect = Effect(Track(Key(1)), Track(other, Key(1)));

        _manager.Start(effect, Transform3D.Identity, loops: true);
        _manager.Start(effect, Transform3D.Identity, loops: true);
        _manager.Step(0.1f);

        Assert.That(_manager.Batches.Select(batch => new BatchCount(batch.Key.Texture, batch.Count)),
            Is.EquivalentTo(new[] { new BatchCount(Plane.Texture, 2), new BatchCount(other.Texture, 2) }));
    }

    [Test]
    public void The_bounds_of_a_batch_hold_each_instance()
    {
        var effect = Effect(Track(Key(1)));

        _manager.Start(effect, Transform3D.Identity, loops: true);
        _manager.Start(effect, new Transform3D(Basis.Identity, new Vector3(10, 0, 0)), loops: true);
        _manager.Step(0.1f);

        var bounds = OnlyBatch().Bounds;

        AssertNear(bounds.Position, new Vector3(-0.5f, 0, -0.5f));
        AssertNear(bounds.End, new Vector3(10.5f, 0, 0.5f));
    }

    [Test]
    public void The_bounds_of_an_effect_mesh_batch_hold_the_mesh_bounds_it_is_given()
    {
        _manager.Start(Effect(Track(Plane with { Mesh = "models/effect/dirk.glb" }, Key(1))),
            new Transform3D(Basis.Identity, new Vector3(10, 0, 0)), loops: true);
        _manager.Batches.Single().MeshBounds = new Aabb(new Vector3(-1, 0, -2), new Vector3(2, 3, 4));
        _manager.Step(0.1f);

        var bounds = OnlyBatch().Bounds;

        AssertNear(bounds.Position, new Vector3(9, 0, -2));
        AssertNear(bounds.End, new Vector3(11, 3, 2));
    }

    [Test]
    public void The_bounds_of_a_billboard_hold_it_at_each_camera_angle()
    {
        _manager.Start(Effect(Track(Plane with { Billboard = true }, Key(1))), Transform3D.Identity, loops: true);
        _manager.Step(0.1f);

        var corner = new Vector3(0.5f, 0, 0.5f).Length();

        Assert.That(OnlyBatch().Bounds.Encloses(new Aabb(-Vector3.One * corner, Vector3.One * corner * 2)), Is.True);
    }

    private static readonly Rect2[] ThreeFrames =
        [new Rect2(0, 0, 0.25f, 0.5f), new Rect2(0.25f, 0, 0.25f, 0.5f), new Rect2(0.5f, 0, 0.25f, 0.5f)];

    private static readonly DrawKey Cylinder = new DrawKey(BuiltInMesh.Cylinder, "textures/effect/glow.png",
        BlendClass.Additive, Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear, Segments: 8);

    private static Vector4 RectOf(Rect2 rect)
    {
        return new Vector4(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y);
    }

    private static void AssertNear(Vector4 actual, Vector4 expected)
    {
        Assert.That(actual.DistanceTo(expected), Is.LessThan(Tolerance), $"{actual} is not {expected}");
    }

    private static void AssertNear(Basis actual, Basis expected)
    {
        AssertNear(actual.X, expected.X);
        AssertNear(actual.Y, expected.Y);
        AssertNear(actual.Z, expected.Z);
    }

    private Vector4 CustomAfter(SubEffectDefinition subEffect, float time)
    {
        _manager.Start(Effect(subEffect), Transform3D.Identity, loops: true);
        _manager.Step(time);

        return CustomAt(OnlyBatch(), 0);
    }

    private static Basis TurnAboutY(float degrees)
    {
        return new Basis(Vector3.Up, Mathf.DegToRad(degrees));
    }

    [Test]
    public void A_flat_mesh_with_the_mesh_uv_shows_the_whole_texture()
    {
        AssertNear(CustomAfter(Track(Key(1)), 0.1f), new Vector4(0, 0, 1, 1));
    }

    [TestCase(0.05f, 0)]
    [TestCase(0.15f, 1)]
    [TestCase(0.29f, 2)]
    [TestCase(0.35f, 0)]
    public void Atlas_frames_step_to_the_next_rect_each_frame_time_with_no_blend_and_loop(float time, int frame)
    {
        var subEffect = new SubEffectDefinition([Plane], [Key(1)])
        {
            UvSource = UvSource.AtlasFrames,
            UvRects = ThreeFrames,
            UvFrameTime = 0.1f,
        };

        AssertNear(CustomAfter(subEffect, time), RectOf(ThreeFrames[frame]));
    }

    [Test]
    public void Atlas_frames_start_again_with_the_keyframe_track()
    {
        var subEffect = new SubEffectDefinition([Plane], [Key(0.25f)])
        {
            UvSource = UvSource.AtlasFrames,
            UvRects = ThreeFrames,
            UvFrameTime = 0.1f,
        };

        AssertNear(CustomAfter(subEffect, 0.3f), RectOf(ThreeFrames[0]));
    }

    [TestCase(0.25f, 0, 1, 0.25f)]
    [TestCase(1.5f, 1, 1, 0f)]
    [TestCase(2.75f, 0, 1, 0.75f)]
    public void Uv_scroll_blends_each_rect_into_the_next_holds_the_last_and_loops(float time, int from, int to,
        float weight)
    {
        Rect2[] rects = [new Rect2(0, 0, 1, 0.1f), new Rect2(0, 0.5f, 1, 1.2f)];
        var subEffect = new SubEffectDefinition([Plane], [Key(10)])
        {
            UvSource = UvSource.UvScroll,
            UvRects = rects,
            UvFrameTime = 1,
        };

        AssertNear(CustomAfter(subEffect, time), RectOf(rects[from]).Lerp(RectOf(rects[to]), weight));
    }

    [TestCase(0.05f, "textures/effect/fire1.png")]
    [TestCase(0.15f, "textures/effect/fire2.png")]
    [TestCase(0.25f, "textures/effect/fire1.png")]
    public void Texture_frames_draw_with_the_next_texture_each_frame_time_and_loop(float time, string texture)
    {
        var subEffect = new SubEffectDefinition(
            [Plane with { Texture = "textures/effect/fire1.png" }, Plane with { Texture = "textures/effect/fire2.png" }],
            [Key(1)])
        {
            TextureFrameTime = 0.1f,
        };

        _manager.Start(Effect(subEffect), Transform3D.Identity, loops: true);
        _manager.Step(time);

        Assert.That(OnlyBatch().Key.Texture, Is.EqualTo(texture));
        Assert.That(_manager.InstanceCount, Is.EqualTo(1));
    }

    [Test]
    public void A_rotation_loop_turns_the_sub_effect_about_its_own_position_after_the_key_angle()
    {
        var subEffect = new SubEffectDefinition([Plane],
            [Key(10, new Vector3(1, 0, 0), angleDegrees: new Vector3(90, 0, 0))])
        {
            RotationLoop = new AxisRotation(Vector3.Up, Mathf.DegToRad(90)),
        };

        _manager.Start(Effect(subEffect), Transform3D.Identity, loops: true);
        _manager.Step(1);

        var instance = TransformAt(OnlyBatch(), 0);

        AssertNear(instance.Origin, new Vector3(1, 0, 0));
        AssertNear(instance.Basis, TurnAboutY(90) * new Basis(Vector3.Right, Mathf.DegToRad(90)));
    }

    [Test]
    public void A_rotation_loop_goes_on_turning_when_the_effect_loops()
    {
        var subEffect = new SubEffectDefinition([Plane], [Key(1)])
        {
            RotationLoop = new AxisRotation(Vector3.Up, Mathf.DegToRad(90)),
        };

        _manager.Start(Effect(subEffect), Transform3D.Identity, loops: true);
        _manager.Step(1.5f);

        AssertNear(TransformAt(OnlyBatch(), 0).Basis, TurnAboutY(135));
    }

    [Test]
    public void The_whole_effect_rotation_turns_each_sub_effect_about_the_effect_origin()
    {
        var effect = new ModelEffectDefinition([Track(Key(10, new Vector3(1, 0, 0)))],
            new AxisRotation(Vector3.Up, Mathf.DegToRad(90)));
        var emitter = new Transform3D(Basis.Identity, new Vector3(10, 0, 0));

        _manager.Start(effect, emitter, loops: true);
        _manager.Step(1);

        var instance = TransformAt(OnlyBatch(), 0);

        AssertNear(instance.Origin, new Vector3(10, 0, -1));
        AssertNear(instance.Basis, TurnAboutY(90));
    }

    [Test]
    public void A_billboard_with_a_rotation_loop_turns_in_the_board()
    {
        var subEffect = new SubEffectDefinition([Plane with { Billboard = true }],
            [Key(10, scale: new Vector3(2, 2, 2))])
        {
            RotationLoop = new AxisRotation(Vector3.Up, Mathf.DegToRad(90)),
        };

        _manager.Start(Effect(subEffect), Transform3D.Identity, loops: true);
        _manager.Step(1);

        AssertNear(TransformAt(OnlyBatch(), 0).Basis, TurnAboutY(90).Scaled(new Vector3(2, 2, 2)));
    }

    [Test]
    public void A_billboard_with_rotate_to_board_off_drops_its_scale_and_rotations_but_keeps_its_place()
    {
        var subEffect = new SubEffectDefinition([Plane with { Billboard = true }],
            [Key(10, new Vector3(1, 0, 0), scale: new Vector3(2, 3, 4))])
        {
            RotationLoop = new AxisRotation(Vector3.Up, Mathf.DegToRad(90)),
            RotatesToBoard = false,
        };
        var effect = new ModelEffectDefinition([subEffect], new AxisRotation(Vector3.Up, Mathf.DegToRad(90)));
        var emitter = new Transform3D(TurnAboutY(90).Scaled(new Vector3(2, 2, 2)), new Vector3(10, 0, 0));

        _manager.Start(effect, emitter, loops: true);
        _manager.Step(1);

        var instance = TransformAt(OnlyBatch(), 0);

        AssertNear(instance.Origin, new Vector3(8, 0, 0));
        AssertNear(instance.Basis, Basis.Identity);
    }

    [Test]
    public void A_shape_blends_its_radii_and_height_between_keys()
    {
        var subEffect = new SubEffectDefinition([Cylinder], [
            Key(1) with { Shape = new Vector3(1, 2, 3) },
            Key(1) with { Shape = new Vector3(3, 0, 1) },
        ]);

        AssertNear(CustomAfter(subEffect, 0.25f), new Vector4(1.5f, 1.5f, 2.5f, 0));
    }

    [Test]
    public void The_bounds_of_a_shape_hold_its_widest_ring_and_its_height()
    {
        var subEffect = new SubEffectDefinition([Cylinder], [Key(1, new Vector3(10, 0, 0)) with
        {
            Shape = new Vector3(1, 2, 3)
        }]);

        _manager.Start(Effect(subEffect), Transform3D.Identity, loops: true);
        _manager.Step(0.1f);

        var bounds = OnlyBatch().Bounds;

        AssertNear(bounds.Position, new Vector3(8, 0, -2));
        AssertNear(bounds.End, new Vector3(12, 3, 2));
    }

    [Test]
    public void A_yaw_replaces_the_turn_about_y_of_each_key_of_a_model_particle()
    {
        var particles = new ParticleEffectDefinition([
            new ParticleSystemDefinition(Effect(Track(Key(10))), billboard: false,
                [new ParticleKey(1, Colors.White, new Vector3(0.5f, 1.2f, 0))])
            {
                SpawnKind = SpawnKind.Single,
                OriginKind = OriginKind.BoxCenter,
                MotionKind = MotionKind.None,
                Life = 10,
            }
        ]);

        _manager.Start(particles, Transform3D.Identity, loops: true, yaw: -2);
        _manager.Step(0.1f);

        AssertNear(TransformAt(OnlyBatch(), 0).Basis, Basis.FromEuler(new Vector3(0.5f, -2, 0), EulerOrder.Zxy));
    }

    [Test]
    public void A_yaw_leaves_the_keys_of_a_mesh_particle()
    {
        var particles = new ParticleEffectDefinition([
            new ParticleSystemDefinition(Plane, [new ParticleKey(1, Colors.White, new Vector3(0.5f, 1.2f, 0))])
            {
                SpawnKind = SpawnKind.Single,
                OriginKind = OriginKind.BoxCenter,
                MotionKind = MotionKind.None,
                Life = 10,
            }
        ]);

        _manager.Start(particles, Transform3D.Identity, loops: true, yaw: -2);
        _manager.Step(0.1f);

        AssertNear(TransformAt(OnlyBatch(), 0).Basis, Basis.FromEuler(new Vector3(0.5f, 1.2f, 0), EulerOrder.Zxy));
    }

    [Test]
    public void A_stopped_effect_draws_no_more()
    {
        var id = _manager.Start(Effect(Track(Key(1))), Transform3D.Identity, loops: true);

        _manager.Stop(id);
        _manager.Step(0.1f);

        Assert.That(_manager.InstanceCount, Is.Zero);
    }

    [Test]
    public void A_step_makes_no_managed_allocation()
    {
        var effect = new ModelEffectDefinition([
            Track(Key(0.3f), Key(0.4f, new Vector3(1, 0, 0))),
            Track(Plane with { Billboard = true }, Key(0.5f)),
            new SubEffectDefinition([Plane, Plane with { Texture = "textures/effect/smoke.png" }], [Key(0.6f)])
            {
                TextureFrameTime = 0.1f,
                UvSource = UvSource.UvScroll,
                UvRects = ThreeFrames,
                UvFrameTime = 0.1f,
                RotationLoop = new AxisRotation(Vector3.Up, 1),
            },
            new SubEffectDefinition([Cylinder], [Key(0.5f) with { Shape = Vector3.One }]),
        ], new AxisRotation(Vector3.Up, 1));

        for (var i = 0; i < 20; i++)
        {
            _manager.Start(effect, Transform3D.Identity, loops: true);
        }

        _manager.Step(0.1f);

        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 100; i++)
        {
            _manager.Step(0.016f);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
    }
}
