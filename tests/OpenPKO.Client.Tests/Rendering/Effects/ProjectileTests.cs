using System.Collections.Generic;
using System.Linq;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Contracts.Tables.Effects;
using static OpenPKO.Client.Tests.Rendering.Effects.BatchInstances;

namespace OpenPKO.Client.Tests.Rendering.Effects;

public class ProjectileTests
{
    private const float Tolerance = 1e-4f;

    private const float Step = 0.1f;

    private const float Speed = 10;

    private static readonly DrawKey Arrow = new DrawKey(BuiltInMesh.Rect, "textures/effect/arrow.png",
        BlendClass.Normal, Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);

    private static readonly DrawKey Splash = new DrawKey(BuiltInMesh.Rect, "textures/effect/splash.png",
        BlendClass.Additive, Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);

    private EffectManager _manager;

    [SetUp]
    public void CreateManager()
    {
        _manager = new EffectManager { Terrain = new FlatGround(0) };
    }

    [TearDown]
    public void DisposeManager()
    {
        _manager.Dispose();
    }

    private class FlatGround(float height) : ITerrain
    {
        public float GroundHeightAt(float x, float z)
        {
            return height;
        }
    }

    private class FakeTarget : IFollowedObject
    {
        public Vector3 Position;

        public Transform3D GetBodyTransform()
        {
            return new Transform3D(Basis.Identity, Position);
        }

        public Transform3D? GetDummyTransform(uint dummyId)
        {
            return null;
        }
    }

    private record DrawnInstance(Vector3 Position, float Alpha, float Scale);

    private static ModelEffectDefinition ModelEffect(DrawKey drawKey, float length = 100)
    {
        return new ModelEffectDefinition([
            new SubEffectDefinition([drawKey], [new SubEffectKey(length, Vector3.One, Vector3.Zero, Vector3.Zero,
                Colors.White)])
        ]);
    }

    private static ParticleEffectDefinition Result(float length = 0.5f, bool hasModelDirection = false)
    {
        return new ParticleEffectDefinition([
            new ParticleSystemDefinition(ModelEffect(Splash, length), billboard: false,
                [new ParticleKey(1, Colors.White, Vector3.Zero)])
            {
                SpawnKind = SpawnKind.Single,
                OriginKind = OriginKind.BoxCenter,
                MotionKind = MotionKind.None,
                EndsWithModelEffect = true,
                HasModelDirection = hasModelDirection,
            }
        ]);
    }

    private static ProjectileDefinition Projectile(ProjectileMotion motion, float speed = Speed,
        ParticleEffectDefinition result = null, float length = 100)
    {
        return new ProjectileDefinition(motion, speed, [ModelEffect(Arrow, length)], result: result);
    }

    private List<DrawnInstance> Drawn(DrawKey drawKey)
    {
        var batch = _manager.Batches.SingleOrDefault(batch => batch.Key == drawKey);

        return batch == null
            ? []
            : Enumerable.Range(0, batch.Count)
                .Select(index => new DrawnInstance(TransformAt(batch, index).Origin, ColorAt(batch, index).A,
                    TransformAt(batch, index).Basis.Z.Length()))
                .ToList();
    }

    private List<Vector3> DrawnPositions(DrawKey drawKey)
    {
        return Drawn(drawKey).Select(instance => instance.Position).ToList();
    }

    private List<Vector3> StepAndDraw(int steps, float delta = Step)
    {
        var positions = new List<Vector3>();

        for (var i = 0; i < steps; i++)
        {
            _manager.Step(delta);
            positions.Add(DrawnPositions(Arrow).SingleOrDefault(new Vector3(float.NaN, float.NaN, float.NaN)));
        }

        return positions;
    }

    private static void AssertNear(Vector3 actual, Vector3 expected)
    {
        Assert.That(actual.DistanceTo(expected), Is.LessThan(Tolerance), $"{actual} is not {expected}");
    }

    private static void AssertNear(IReadOnlyList<Vector3> actual, params Vector3[] expected)
    {
        Assert.That(actual, Has.Count.EqualTo(expected.Length));

        for (var i = 0; i < expected.Length; i++)
        {
            AssertNear(actual[i], expected[i]);
        }
    }

    private static void AssertDrawn(IReadOnlyList<DrawnInstance> actual, params DrawnInstance[] expected)
    {
        AssertNear(actual.Select(instance => instance.Position).ToList(),
            expected.Select(instance => instance.Position).ToArray());
        Assert.That(actual.Select(instance => instance.Alpha),
            Is.EqualTo(expected.Select(instance => instance.Alpha)).Within(Tolerance));
        Assert.That(actual.Select(instance => instance.Scale),
            Is.EqualTo(expected.Select(instance => instance.Scale)).Within(Tolerance));
    }

    [Test]
    public void A_drop_draws_where_it_is_then_moves_and_ends_at_the_target_when_it_passes_the_target_distance()
    {
        _manager.Start(Projectile(ProjectileMotion.Drop, result: Result()), new Vector3(0, 1, 0),
            new Vector3(3.5f, 1, 0));

        AssertNear(StepAndDraw(4), new Vector3(0, 1, 0), new Vector3(1, 1, 0), new Vector3(2, 1, 0),
            new Vector3(3, 1, 0));

        _manager.Step(Step);

        AssertNear(DrawnPositions(Splash), new Vector3(3.5f, 1, 0));
        Assert.That(DrawnPositions(Arrow), Is.Empty);
        Assert.That(_manager.Ended, Is.Empty);
    }

    [Test]
    public void A_drop_stops_where_it_goes_under_the_ground_and_a_fly_does_not()
    {
        _manager.Start(Projectile(ProjectileMotion.Drop, result: Result()), new Vector3(0, 1.5f, 0),
            new Vector3(0, -10, 0));
        _manager.Start(Projectile(ProjectileMotion.Fly), new Vector3(5, 1.5f, 0), new Vector3(5, -10, 0));

        _manager.Step(Step);
        _manager.Step(Step);
        _manager.Step(Step);

        AssertNear(DrawnPositions(Splash), new Vector3(0, -0.5f, 0));
        AssertNear(DrawnPositions(Arrow), new Vector3(5, -0.5f, 0));
        Assert.That(_manager.Ended, Is.Empty);
    }

    [Test]
    public void A_projectile_with_a_result_ends_when_the_result_ends()
    {
        var id = _manager.Start(Projectile(ProjectileMotion.Fly, result: Result(length: 0.25f)),
            new Vector3(0, 1, 0), new Vector3(1.5f, 1, 0));

        StepAndDraw(2);

        _manager.Step(Step);
        _manager.Step(Step);

        Assert.That(_manager.Ended, Is.Empty);

        _manager.Step(Step);

        Assert.That(_manager.Ended, Is.EqualTo(new[] { id }));
    }

    [Test]
    public void The_result_turns_its_model_direction_toward_the_flight_direction()
    {
        _manager.Start(Projectile(ProjectileMotion.Fly, result: Result(hasModelDirection: true)),
            new Vector3(0, 1, 0), new Vector3(0, 1, -1.5f));

        _manager.Step(Step);
        _manager.Step(Step);
        _manager.Step(Step);

        AssertNear(TransformAt(_manager.Batches.Single(batch => batch.Key == Splash), 0).Basis.Z,
            new Vector3(0, 0, -1));
    }

    [Test]
    public void A_projectile_reports_its_impact_once_in_the_step_that_stops_it_before_its_result_ends()
    {
        var id = _manager.Start(Projectile(ProjectileMotion.Fly, result: Result(length: 0.25f)),
            new Vector3(0, 1, 0), new Vector3(1.5f, 1, 0));

        _manager.Step(Step);

        Assert.That(_manager.Impacts, Is.Empty);

        _manager.Step(Step);

        Assert.That(_manager.Impacts, Is.EqualTo(new[] { id }));
        Assert.That(_manager.Ended, Is.Empty);

        _manager.Step(Step);

        Assert.That(_manager.Impacts, Is.Empty);
    }

    [Test]
    public void A_projectile_with_no_result_ends_in_the_step_that_stops_it()
    {
        var id = _manager.Start(Projectile(ProjectileMotion.Fly), new Vector3(0, 1, 0), new Vector3(1.5f, 1, 0));

        _manager.Step(Step);

        Assert.That(_manager.Ended, Is.Empty);

        _manager.Step(Step);

        Assert.That(_manager.Ended, Is.EqualTo(new[] { id }));
    }

    [Test]
    public void A_projectile_turns_its_model_effect_forward_axis_toward_the_target()
    {
        var direction = new Vector3(3, 4, -12).Normalized();

        _manager.Start(Projectile(ProjectileMotion.Fly), Vector3.Zero, direction * 20);
        _manager.Step(Step);

        var basis = TransformAt(_manager.Batches.Single(batch => batch.Key == Arrow), 0).Basis;

        AssertNear(basis.Z, direction);
        Assert.That(basis.X.Y, Is.EqualTo(0).Within(Tolerance));
    }

    [Test]
    public void A_homing_projectile_moves_with_the_target_in_proportion_to_its_step_and_turns_toward_it()
    {
        var target = new FakeTarget { Position = new Vector3(10, -1, 0) };

        _manager.Start(Projectile(ProjectileMotion.Homing), Vector3.Zero, new Vector3(10, 0, 0), target);
        _manager.Step(Step);
        target.Position = new Vector3(10, -1, 4);
        _manager.Step(Step);
        _manager.Step(Step);

        var drawn = TransformAt(_manager.Batches.Single(batch => batch.Key == Arrow), 0);

        AssertNear(drawn.Origin, new Vector3(2, 0, 0.16f));
        AssertNear(drawn.Basis.Z, new Vector3(8, 0, 4).Normalized());
    }

    [Test]
    public void A_homing_projectile_moves_at_most_one_and_a_half_metres_in_a_step()
    {
        _manager.Start(Projectile(ProjectileMotion.Homing, speed: 30), Vector3.Zero, new Vector3(10, 0, 0));

        AssertNear(StepAndDraw(2), Vector3.Zero, new Vector3(1.5f, 0, 0));
    }

    [Test]
    public void A_homing_projectile_ends_within_one_metre_of_the_target()
    {
        var id = _manager.Start(Projectile(ProjectileMotion.Homing), Vector3.Zero, new Vector3(3.4f, 0.5f, 0));

        StepAndDraw(2);

        Assert.That(_manager.Ended, Is.Empty);

        _manager.Step(Step);

        Assert.That(_manager.Ended, Is.EqualTo(new[] { id }));
    }

    [TestCase(0.5f, true)]
    [TestCase(0.4f, false)]
    public void A_homing_projectile_ends_under_the_terrain_height(float groundHeight, bool ends)
    {
        _manager.Terrain = new FlatGround(groundHeight);

        var id = _manager.Start(Projectile(ProjectileMotion.Homing), new Vector3(0, 1, 0), new Vector3(10, -5, 0));

        _manager.Step(Step);

        Assert.That(_manager.Ended.Contains(id), Is.EqualTo(ends));
    }

    [Test]
    public void Afterimages_trail_the_moved_projectile_fade_toward_the_last_and_grow_by_one_each_interval()
    {
        _manager.Start(Projectile(ProjectileMotion.Afterimage, speed: 4), Vector3.Zero, new Vector3(10, 0, 0));

        _manager.Step(0.25f);

        AssertDrawn(Drawn(Arrow), new DrawnInstance(Vector3.Zero, 1, 1),
            new DrawnInstance(new Vector3(0.5f, 0, 0), 0, 1));

        _manager.Step(0.25f);
        _manager.Step(0.25f);
        _manager.Step(0.25f);

        AssertDrawn(Drawn(Arrow), new DrawnInstance(new Vector3(3, 0, 0), 1, 3),
            new DrawnInstance(new Vector3(3.5f, 0, 0), 0.5f, 3), new DrawnInstance(new Vector3(3, 0, 0), 0, 3));
    }

    [Test]
    public void Afterimages_have_no_limit()
    {
        _manager.Start(Projectile(ProjectileMotion.Afterimage, speed: 0.1f), Vector3.Zero, new Vector3(100, 0, 0));

        for (var i = 0; i < 20; i++)
        {
            _manager.Step(0.7f);
        }

        var drawn = Drawn(Arrow);

        Assert.That(drawn, Has.Count.EqualTo(21));
        Assert.That(drawn[^1].Position.X, Is.EqualTo(drawn[1].Position.X - 9.5f).Within(Tolerance));
    }

    [Test]
    public void An_arc_follows_the_circle_through_the_start_and_the_target_with_its_centre_below_the_middle()
    {
        var id = _manager.Start(Projectile(ProjectileMotion.Arc), Vector3.Zero, new Vector3(4, 0, 0));
        var centre = new Vector3(2, -2, 0);
        var radius = Mathf.Sqrt(8);

        var positions = StepAndDraw(3);

        AssertNear(positions[1], centre + ((new Vector3(1, 0, 0) - centre).Normalized() * radius));
        AssertNear(positions[2], centre + ((new Vector3(2, 0, 0) - centre).Normalized() * radius));
        Assert.That(_manager.Ended, Is.Empty);

        _manager.Step(Step);

        Assert.That(_manager.Ended, Is.EqualTo(new[] { id }));
    }

    [Test]
    public void A_single_arc_ends_after_ten_seconds_and_an_arc_in_a_group_does_not()
    {
        var single = _manager.Start(Projectile(ProjectileMotion.Arc, speed: 0), Vector3.Zero, new Vector3(4, 0, 0));
        var group = _manager.Start([Projectile(ProjectileMotion.Arc, speed: 0)], ProjectileEmission.Sequence,
            Vector3.Zero, new Vector3(4, 0, 0));

        for (var i = 0; i < 10; i++)
        {
            _manager.Step(1);
        }

        Assert.That(_manager.Ended, Is.Empty);

        _manager.Step(1);

        Assert.That(_manager.Ended, Is.EqualTo(new[] { single }));
        Assert.That(_manager.Ended, Does.Not.Contain(group));
    }

    [Test]
    public void A_projectile_ends_when_no_playing_member_is_inside_the_show_area()
    {
        _manager.ShowCentre = Vector3.Zero;
        _manager.ShowSize = 11;

        var members = Enumerable.Range(0, 2).Select(_ => Projectile(ProjectileMotion.Fly)).ToArray();
        var id = _manager.Start(members, ProjectileEmission.Sequence, Vector3.Zero, new Vector3(100, 0, 0));

        for (var i = 0; i < 6; i++)
        {
            _manager.Step(Step);
        }

        Assert.That(_manager.Ended, Is.Empty);

        _manager.Step(Step);

        Assert.That(_manager.Ended, Is.EqualTo(new[] { id }));
    }

    [Test]
    public void A_projectile_has_no_show_area_when_the_show_centre_is_not_set()
    {
        _manager.ShowSize = 11;
        _manager.Start(Projectile(ProjectileMotion.Fly), Vector3.Zero, new Vector3(100, 0, 0));

        for (var i = 0; i < 20; i++)
        {
            _manager.Step(Step);
        }

        Assert.That(_manager.Ended, Is.Empty);
    }

    [Test]
    public void A_direction_light_stays_at_the_start_turned_level_toward_the_target_and_ends_with_its_model_effects()
    {
        var id = _manager.Start(Projectile(ProjectileMotion.DirectionLight, length: 0.25f), new Vector3(0, 1, 0),
            new Vector3(5, 3, 0));

        var positions = StepAndDraw(2);

        AssertNear(positions, new Vector3(0, 1, 0), new Vector3(0, 1, 0));
        AssertNear(TransformAt(_manager.Batches.Single(batch => batch.Key == Arrow), 0).Basis.Z, new Vector3(1, 0, 0));
        Assert.That(_manager.Ended, Is.Empty);

        _manager.Step(Step);

        Assert.That(_manager.Ended, Is.EqualTo(new[] { id }));
    }

    [Test]
    public void A_distance_projectile_ends_where_it_passes_the_given_distance()
    {
        var id = _manager.Start(Projectile(ProjectileMotion.Distance), Vector3.Zero, new Vector3(10, 0, 0),
            distance: 2.5f);

        AssertNear(StepAndDraw(3), Vector3.Zero, new Vector3(1, 0, 0), new Vector3(2, 0, 0));
        Assert.That(_manager.Ended, Is.EqualTo(new[] { id }));
    }

    [Test]
    public void A_given_speed_replaces_the_speed_of_the_projectile()
    {
        _manager.Start(Projectile(ProjectileMotion.Fly), Vector3.Zero, new Vector3(10, 0, 0), speed: 20);

        AssertNear(StepAndDraw(2), Vector3.Zero, new Vector3(2, 0, 0));
    }

    [Test]
    public void A_fan_turns_its_members_evenly_across_the_fan_angle_about_the_level_line_to_the_target()
    {
        var members = Enumerable.Range(0, 3).Select(_ => Projectile(ProjectileMotion.Fly)).ToArray();
        var half = ProjectilePlayback.DefaultFanAngle / 2;

        _manager.Start(members, ProjectileEmission.Fan, Vector3.Zero, new Vector3(10, 5, 0));
        _manager.Step(Step);
        _manager.Step(Step);

        AssertNear(DrawnPositions(Arrow), new Vector3(Mathf.Cos(half), 0, -Mathf.Sin(half)), new Vector3(1, 0, 0),
            new Vector3(Mathf.Cos(half), 0, Mathf.Sin(half)));
    }

    [Test]
    public void A_fan_takes_its_angle_as_a_value()
    {
        var members = Enumerable.Range(0, 2).Select(_ => Projectile(ProjectileMotion.Fly)).ToArray();

        _manager.Start(members, ProjectileEmission.Fan, Vector3.Zero, new Vector3(10, 0, 0), fanAngle: Mathf.Pi);
        _manager.Step(Step);
        _manager.Step(Step);

        AssertNear(DrawnPositions(Arrow), new Vector3(0, 0, -1), new Vector3(0, 0, 1));
    }

    [Test]
    public void A_sequence_starts_each_member_two_tenths_of_a_second_after_the_one_before_it()
    {
        var members = Enumerable.Range(0, 3).Select(_ => Projectile(ProjectileMotion.Fly)).ToArray();

        _manager.Start(members, ProjectileEmission.Sequence, Vector3.Zero, new Vector3(10, 0, 0));
        _manager.Step(0.2f);

        AssertNear(DrawnPositions(Arrow), Vector3.Zero, Vector3.Zero);

        _manager.Step(0.2f);

        AssertNear(DrawnPositions(Arrow), new Vector3(2, 0, 0), new Vector3(2, 0, 0), Vector3.Zero);
    }

    [Test]
    public void A_group_ends_when_its_last_member_ends()
    {
        var members = Enumerable.Range(0, 2).Select(_ => Projectile(ProjectileMotion.Fly)).ToArray();
        var id = _manager.Start(members, ProjectileEmission.Sequence, Vector3.Zero, new Vector3(1.5f, 0, 0));

        _manager.Step(0.1f);
        _manager.Step(0.1f);

        Assert.That(_manager.Ended, Is.Empty);

        _manager.Step(0.1f);

        Assert.That(_manager.Ended, Is.EqualTo(new[] { id }));
    }

    [Test]
    public void A_group_reports_its_impact_when_its_last_member_stops()
    {
        var members = Enumerable.Range(0, 2).Select(_ => Projectile(ProjectileMotion.Fly, result: Result())).ToArray();
        var id = _manager.Start(members, ProjectileEmission.Sequence, Vector3.Zero, new Vector3(1.5f, 0, 0));

        _manager.Step(0.1f);
        _manager.Step(0.1f);

        Assert.That(_manager.Impacts, Is.Empty);

        _manager.Step(0.1f);

        Assert.That(_manager.Impacts, Is.EqualTo(new[] { id }));
    }
}
