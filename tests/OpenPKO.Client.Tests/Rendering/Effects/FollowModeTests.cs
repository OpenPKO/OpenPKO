using System.Collections.Generic;
using System.Linq;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Contracts.Tables.Effects;
using static OpenPKO.Client.Tests.Rendering.Effects.BatchInstances;

namespace OpenPKO.Client.Tests.Rendering.Effects;

public class FollowModeTests
{
    private const float Tolerance = 1e-4f;

    private const float ParticleSize = 2;

    private const uint HandDummy = 9;

    private const uint HeadDummy = 4;

    private static readonly DrawKey Glow = new DrawKey(BuiltInMesh.Rect, "textures/effect/glow.png",
        BlendClass.Normal, Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);

    private static readonly DrawKey Spark = new DrawKey(BuiltInMesh.RectPlane, "textures/effect/spark.png",
        BlendClass.Additive, Billboard: true, BaseMaterial3D.TextureFilterEnum.Linear);

    private static readonly DrawKey Ripple = new DrawKey(BuiltInMesh.RectPlane, "textures/effect/ripple2.png",
        BlendClass.Additive, Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);

    private static readonly Transform3D Tip = new Transform3D(Basis.Identity, new Vector3(1, 3, 3));

    private static readonly Vector3 Offset = new Vector3(0, 0.5f, 0);

    private static readonly Transform3D Hand = new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2),
        new Vector3(1, 2, 3));

    private EffectManager _manager;

    private FakeCharacter _character;

    [SetUp]
    public void CreateManager()
    {
        _manager = new EffectManager();
        _character = new FakeCharacter
        {
            Body = new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), new Vector3(10, 0, 0)),
        };
        _character.Dummies[HandDummy] = Hand;
    }

    [TearDown]
    public void DisposeManager()
    {
        _manager.Dispose();
    }

    private class FakeCharacter : IFollowedObject
    {
        public readonly Dictionary<uint, Transform3D> Dummies = [];

        public Transform3D Body;

        public int DummyReadCount;

        public bool BindsFollowingEffects { get; init; }

        public Transform3D GetBodyTransform()
        {
            return Body;
        }

        public Transform3D? GetDummyTransform(uint dummyId)
        {
            DummyReadCount++;

            return Dummies.TryGetValue(dummyId, out var dummy) ? dummy : null;
        }
    }

    private class FakeItem : FakeCharacter, IFollowedItem
    {
    }

    private static ParticleEffectDefinition Sparking()
    {
        return new ParticleEffectDefinition([
            new ParticleSystemDefinition(Spark, [new ParticleKey(1, Colors.White, Vector3.Zero)])
            {
                ParticleCount = 1,
                SpawnKind = SpawnKind.Continuous,
                OriginKind = OriginKind.Segment,
                MotionKind = MotionKind.None,
                Life = 10,
            }
        ]);
    }

    private static ParticleEffectDefinition Rippling()
    {
        return new ParticleEffectDefinition([
            new ParticleSystemDefinition(Ripple, [new ParticleKey(ParticleSize, Colors.White, Vector3.Zero)])
            {
                ParticleCount = 2,
                SpawnKind = SpawnKind.Continuous,
                SpawnInterval = 0.25f,
                SpawnAtStart = true,
                OriginKind = OriginKind.BoxCenter,
                MotionKind = MotionKind.Linear,
                Life = 10,
                BindsAtSpawn = true,
            }
        ]);
    }

    private static ParticleEffectDefinition Turning()
    {
        var modelEffect = new ModelEffectDefinition([
            new SubEffectDefinition([Glow], [new SubEffectKey(1, Vector3.One, Vector3.Zero, Vector3.Zero, Colors.White)])
        ]);

        return new ParticleEffectDefinition([
            new ParticleSystemDefinition(modelEffect, billboard: false,
                [new ParticleKey(ParticleSize, Colors.White, new Vector3(Mathf.Pi / 2, 0, 0))])
            {
                SpawnKind = SpawnKind.Single,
                OriginKind = OriginKind.BoxCenter,
                MotionKind = MotionKind.None,
                EndsWithModelEffect = true,
                HasModelDirection = true,
            }
        ]);
    }

    private static ParticleEffectDefinition Glowing(bool bindsToDummy = true)
    {
        var modelEffect = new ModelEffectDefinition([
            new SubEffectDefinition([Glow], [new SubEffectKey(1, Vector3.One, Vector3.Zero, Vector3.Zero, Colors.White)])
        ]);

        return new ParticleEffectDefinition([
            new ParticleSystemDefinition(modelEffect, billboard: false,
                [new ParticleKey(ParticleSize, Colors.White, Vector3.Zero)])
            {
                SpawnKind = SpawnKind.Single,
                OriginKind = OriginKind.BoxCenter,
                MotionKind = MotionKind.None,
                EndsWithModelEffect = true,
                BindsToDummy = bindsToDummy,
                Offset = Offset,
            }
        ]);
    }

    private int Start(FollowMode follow, uint dummyId = HandDummy, bool bindsToDummy = true, bool loops = true)
    {
        return _manager.Start(Glowing(bindsToDummy), _character, follow, dummyId, loops);
    }

    private List<Transform3D> Instances()
    {
        return _manager.Batches.SelectMany(batch => Enumerable.Range(0, batch.Count)
            .Select(index => TransformAt(batch, index))).ToList();
    }

    private static void AssertNear(Vector3 actual, Vector3 expected)
    {
        Assert.That(actual.DistanceTo(expected), Is.LessThan(Tolerance), $"{actual} is not {expected}");
    }

    private static void AssertBasis(Transform3D actual, Basis expected)
    {
        AssertNear(actual.Basis.X, expected.X);
        AssertNear(actual.Basis.Y, expected.Y);
        AssertNear(actual.Basis.Z, expected.Z);
    }

    [Test]
    public void A_bound_effect_takes_the_full_dummy_transform_each_frame()
    {
        Start(FollowMode.Bind);
        _manager.Step(0.1f);

        var instance = Instances().Single();

        AssertNear(instance.Origin, Hand.Origin + Offset);
        AssertBasis(instance, Hand.Basis.Scaled(Vector3.One * ParticleSize));

        _character.Dummies[HandDummy] = Hand.Translated(new Vector3(0, 1, 0));
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, Hand.Origin + new Vector3(0, 1, 0) + Offset);
    }

    [Test]
    public void A_bound_system_that_does_not_bind_to_the_dummy_takes_only_the_dummy_position()
    {
        Start(FollowMode.Bind, bindsToDummy: false);
        _manager.Step(0.1f);

        var instance = Instances().Single();

        AssertNear(instance.Origin, Hand.Origin + Offset);
        AssertBasis(instance, Basis.Identity.Scaled(Vector3.One * ParticleSize));
    }

    [TestCase(FollowMode.Follow)]
    [TestCase(FollowMode.FollowDirection)]
    public void A_following_effect_moves_with_the_body_position_and_does_not_turn_to_a_dummy(FollowMode follow)
    {
        Start(follow);
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, _character.Body.Origin + Offset);
        AssertBasis(Instances().Single(), Basis.Identity.Scaled(Vector3.One * ParticleSize));

        _character.Body = _character.Body.Translated(new Vector3(0, 0, 5));
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, _character.Body.Origin + Offset);
    }

    [Test]
    public void An_effect_with_no_follow_mode_stays_where_the_body_was_at_the_start()
    {
        var start = _character.Body.Origin;

        Start(FollowMode.None);
        _character.Body = _character.Body.Translated(new Vector3(0, 0, 5));
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, start + Offset);
    }

    [Test]
    public void An_effect_on_a_dummy_that_the_body_does_not_show_yet_plays_at_the_body_until_the_dummy_shows()
    {
        _character.Dummies.Clear();

        Start(FollowMode.Bind);
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, _character.Body.Origin + Offset);

        _character.Dummies[HandDummy] = Hand;
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, Hand.Origin + Offset);
    }

    [Test]
    public void An_effect_on_a_dummy_that_the_body_does_not_have_moves_with_the_body_position()
    {
        _character.Dummies.Clear();

        Start(FollowMode.Bind);
        _character.Body = _character.Body.Translated(new Vector3(0, 0, 5));
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, _character.Body.Origin + Offset);
    }

    [Test]
    public void A_ripple_that_binds_at_spawn_keeps_the_rotation_that_its_bound_emitter_had_at_its_spawn()
    {
        var turned = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), Hand.Origin);

        _manager.Start(Rippling(), _character, FollowMode.Bind, HandDummy, loops: true);
        _manager.Step(0.1f);
        _character.Dummies[HandDummy] = turned;
        _manager.Step(0.1f);

        var instances = Instances();

        Assert.That(instances, Has.Count.EqualTo(2));
        AssertBasis(instances[0], Hand.Basis.Scaled(Vector3.One * ParticleSize));
        AssertBasis(instances[1], turned.Basis.Scaled(Vector3.One * ParticleSize));
    }

    [Test]
    public void A_following_effect_on_an_object_that_binds_its_following_effects_turns_with_the_body()
    {
        var ship = new FakeCharacter { Body = _character.Body, BindsFollowingEffects = true };

        _manager.Start(Glowing(), ship, FollowMode.Follow, HandDummy, loops: true);
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, ship.Body.Origin + Offset);
        AssertBasis(Instances().Single(), ship.Body.Basis.Scaled(Vector3.One * ParticleSize));
    }

    [Test]
    public void The_effects_on_one_object_read_each_dummy_one_time_each_frame()
    {
        _character.Dummies[HeadDummy] = Hand;

        Start(FollowMode.Bind);
        Start(FollowMode.Bind);
        Start(FollowMode.Bind);
        Start(FollowMode.Bind, HeadDummy);
        _character.DummyReadCount = 0;

        _manager.Step(0.1f);

        Assert.That(_character.DummyReadCount, Is.EqualTo(2));
    }

    [Test]
    public void Followed_transforms_change_from_global_space_to_the_effect_space()
    {
        _manager.GlobalToLocal = new Transform3D(Basis.Identity, new Vector3(-100, 0, 0));

        Start(FollowMode.Bind);
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, Hand.Origin + new Vector3(-100, 0, 0) + Offset);
    }

    [Test]
    public void A_segment_system_on_a_followed_item_spawns_on_the_segment_from_its_dummy_2_to_its_dummy_1()
    {
        var item = new FakeItem { Body = _character.Body };

        item.Dummies[1] = Tip;
        item.Dummies[2] = Hand;
        _manager.Start(Sparking(), item, FollowMode.Bind, HandDummy, loops: true);

        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, Hand.Origin);
    }

    [Test]
    public void A_segment_system_on_an_object_that_is_not_an_item_draws_nothing()
    {
        _character.Dummies[1] = Tip;
        _character.Dummies[2] = Hand;
        _manager.Start(Sparking(), _character, FollowMode.Bind, HandDummy, loops: true);

        _manager.Step(0.1f);

        Assert.That(Instances(), Is.Empty);
    }

    [Test]
    public void A_scale_multiplies_the_particle_size_and_an_alpha_replaces_the_particle_alpha()
    {
        var scale = new Vector3(1, 0.4f, 1);

        _manager.Start(Glowing(), _character, FollowMode.Bind, HandDummy, loops: true, scale, alpha: 0.5f);
        _manager.Step(0.1f);

        var batch = _manager.Batches.Single(batch => batch.Count > 0);

        AssertBasis(TransformAt(batch, 0), Hand.Basis.Scaled(scale * ParticleSize));
        Assert.That(ColorAt(batch, 0).A, Is.EqualTo(0.5f).Within(Tolerance));
    }

    [TestCase(FollowMode.Bind)]
    [TestCase(FollowMode.Follow)]
    public void A_model_direction_turns_the_model_effect_with_the_body_after_its_angle(FollowMode follow)
    {
        _manager.Start(Turning(), _character, follow, HandDummy, loops: true);
        _manager.Step(0.1f);

        var angle = Basis.FromEuler(new Vector3(Mathf.Pi / 2, 0, 0), EulerOrder.Zxy);

        AssertBasis(Instances().Single(), _character.Body.Basis * angle.Scaled(Vector3.One * ParticleSize));

        _character.Body = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), _character.Body.Origin);
        _manager.Step(0.1f);

        AssertBasis(Instances().Single(), _character.Body.Basis * angle.Scaled(Vector3.One * ParticleSize));
    }

    [Test]
    public void A_model_direction_does_not_turn_an_effect_that_follows_no_object()
    {
        _manager.Start(Turning(), new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), Vector3.Zero), loops: true);
        _manager.Step(0.1f);

        AssertBasis(Instances().Single(),
            Basis.FromEuler(new Vector3(Mathf.Pi / 2, 0, 0), EulerOrder.Zxy).Scaled(Vector3.One * ParticleSize));
    }

    [Test]
    public void A_given_direction_turns_the_model_effect_of_an_effect_that_does_not_follow()
    {
        var direction = new Basis(Vector3.Up, Mathf.Pi / 2);

        _manager.Start(Turning(), _character, FollowMode.None, HandDummy, loops: true, direction: direction);
        _character.Body = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), _character.Body.Origin);
        _manager.Step(0.1f);

        AssertBasis(Instances().Single(), direction
                                         * Basis.FromEuler(new Vector3(Mathf.Pi / 2, 0, 0), EulerOrder.Zxy)
                                             .Scaled(Vector3.One * ParticleSize));
    }

    [Test]
    public void Stopping_an_object_stops_all_the_effects_that_follow_it()
    {
        var other = new FakeCharacter { Body = Transform3D.Identity };

        Start(FollowMode.Bind);
        Start(FollowMode.Follow);
        _manager.Start(Glowing(), other, FollowMode.Follow, 0, loops: true);

        _manager.Stop(_character);
        _manager.Step(0.1f);

        AssertNear(Instances().Single().Origin, Offset);
    }

    [Test]
    public void Unlinking_an_object_leaves_its_bound_effect_at_the_last_dummy_until_the_effect_ends()
    {
        Start(FollowMode.Bind, loops: false);
        Start(FollowMode.Follow, loops: false);
        _manager.Step(0.1f);

        _manager.Unlink(_character);
        _character.Dummies[HandDummy] = Hand.Translated(new Vector3(0, 1, 0));

        var readCount = _character.DummyReadCount;

        _manager.Step(0.1f);

        var instance = Instances().Single();

        AssertNear(instance.Origin, Hand.Origin + Offset);
        AssertBasis(instance, Hand.Basis.Scaled(Vector3.One * ParticleSize));
        Assert.That(_character.DummyReadCount, Is.EqualTo(readCount), "the effect has no link to the object");

        for (var step = 0; step < 10; step++)
        {
            _manager.Step(0.25f);
        }

        Assert.That(_manager.EffectCount, Is.Zero);
    }

    [TestCase(FollowMode.Bind)]
    [TestCase(FollowMode.None)]
    public void Unlinking_an_object_stops_its_effect_that_loops(FollowMode follow)
    {
        Start(follow);

        _manager.Unlink(_character);

        Assert.That(_manager.EffectCount, Is.Zero);
    }
}
