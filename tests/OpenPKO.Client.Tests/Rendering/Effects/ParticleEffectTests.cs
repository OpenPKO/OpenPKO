using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Assets.Effects;
using static OpenPKO.Client.Tests.Rendering.Effects.BatchInstances;

namespace OpenPKO.Client.Tests.Rendering.Effects;

public class ParticleEffectTests
{
    private const float Tolerance = 1e-4f;

    private const int AllocationRunLimit = 40;

    // With this number, NextFloat gives 0.5 for a range of 1, and NextSign gives the negative sign.
    private const int HalfNumber = 500;

    private static readonly DrawKey Plane = new DrawKey(BuiltInMesh.RectPlane, "textures/effect/smoke.png",
        BlendClass.Additive, Billboard: true, BaseMaterial3D.TextureFilterEnum.Nearest);

    private static readonly DrawKey Glow = new DrawKey(BuiltInMesh.Rect, "textures/effect/glow.png",
        BlendClass.Normal, Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);

    private EffectManager _manager;

    [SetUp]
    public void CreateManager()
    {
        _manager = new EffectManager(new ConstantRandom(HalfNumber));
    }

    [TearDown]
    public void DisposeManager()
    {
        _manager.Dispose();
    }

    private class ConstantRandom(int number) : IRandomSource
    {
        public int Next()
        {
            return number;
        }
    }

    private static ParticleKey[] Keys(params float[] sizes)
    {
        return sizes.Select(size => new ParticleKey(size, Colors.White, Vector3.Zero)).ToArray();
    }

    private static ParticleSystemDefinition Burst(int count = 3, float life = 1)
    {
        return new ParticleSystemDefinition(Plane, Keys(1))
        {
            ParticleCount = count,
            SpawnKind = SpawnKind.Burst,
            OriginKind = OriginKind.BoxCenter,
            MotionKind = MotionKind.Ballistic,
            Life = life,
        };
    }

    private static ParticleSystemDefinition Continuous(int count = 3, float life = 1, float interval = 0)
    {
        return new ParticleSystemDefinition(Plane, Keys(1))
        {
            ParticleCount = count,
            SpawnKind = SpawnKind.Continuous,
            SpawnInterval = interval,
            OriginKind = OriginKind.BoxCenter,
            MotionKind = MotionKind.Linear,
            Life = life,
        };
    }

    private static ParticleSystemDefinition Single(ModelEffectDefinition modelEffect, bool billboard = false)
    {
        return new ParticleSystemDefinition(modelEffect, billboard, Keys(1))
        {
            SpawnKind = SpawnKind.Single,
            OriginKind = OriginKind.BoxCenter,
            MotionKind = MotionKind.None,
            EndsWithModelEffect = true,
        };
    }

    private static ModelEffectDefinition ModelEffect(Vector3 position, float time = 1, Color? color = null)
    {
        return new ModelEffectDefinition([
            new SubEffectDefinition([Glow],
                [new SubEffectKey(time, Vector3.One, Vector3.Zero, position, color ?? Colors.White)])
        ]);
    }

    private int Start(ParticleSystemDefinition system, Vector3 emitter = default, bool loops = false)
    {
        return _manager.Start(new ParticleEffectDefinition([system]), new Transform3D(Basis.Identity, emitter),
            loops);
    }

    private EffectBatch BatchOf(DrawKey key)
    {
        return _manager.Batches.Single(batch => batch.Key == key);
    }

    private List<Vector3> Positions(DrawKey key)
    {
        var batch = BatchOf(key);

        return Enumerable.Range(0, batch.Count).Select(index => TransformAt(batch, index).Origin).ToList();
    }

    private static void AssertNear(Vector3 actual, Vector3 expected)
    {
        Assert.That(actual.DistanceTo(expected), Is.LessThan(Tolerance), $"{actual} is not {expected}");
    }

    [Test]
    public void A_burst_spawns_every_particle_in_its_box_around_the_offset_from_the_emitter()
    {
        Start(Burst() with
        {
            OriginKind = OriginKind.Box,
            BoxSize = new Vector3(1, 3, 1),
            Offset = new Vector3(0, 2, 0),
        }, new Vector3(10, 0, 0));
        _manager.Step(0.01f);

        // For a range of 1, X and Z are 0.5. For a range of 3, Y is 500 mod 3, plus 0.5.
        Assert.That(Positions(Plane), Has.Count.EqualTo(3).And.All.EqualTo(new Vector3(10, 3, 0)));
    }

    [Test]
    public void A_ballistic_particle_moves_by_its_velocity_and_the_acceleration_changes_the_velocity()
    {
        Start(Burst(count: 1) with
        {
            VelocityKind = VelocityKind.RandomBox,
            Speed = 1,
            Direction = new Vector3(0, 4, 0),
            Acceleration = new Vector3(0, 0, -10),
        });

        _manager.Step(0.1f);
        AssertNear(Positions(Plane).Single(), new Vector3(0, 0.2f, 0));

        _manager.Step(0.1f);
        AssertNear(Positions(Plane).Single(), new Vector3(0, 0.4f, -0.1f));
    }

    [Test]
    public void Random_signs_turn_the_x_and_z_speeds()
    {
        // An odd number gives the positive sign, and 0.001 for a range of 1.
        using var manager = new EffectManager(new ConstantRandom(1));

        manager.Start(new ParticleEffectDefinition([
            Burst(count: 1, life: 10) with
            {
                VelocityKind = VelocityKind.RandomBox,
                Speed = 1,
                Direction = new Vector3(1000, 1000, -1000),
                RandomSigns = true,
            }
        ]), Transform3D.Identity, loops: false);
        manager.Step(1);

        AssertNear(TransformAt(manager.Batches.Single(), 0).Origin, new Vector3(1, 1, -1));
    }

    [Test]
    public void Spawned_particles_stay_in_the_world_when_the_emitter_moves_and_a_new_burst_starts_at_the_emitter()
    {
        var id = Start(Burst(count: 1, life: 0.5f), loops: true);

        _manager.Step(0.25f);
        _manager.SetEmitter(id, new Transform3D(Basis.Identity, new Vector3(5, 0, 0)));
        _manager.Step(0.125f);

        AssertNear(Positions(Plane).Single(), Vector3.Zero);

        _manager.Step(0.25f);
        _manager.Step(0.125f);

        AssertNear(Positions(Plane).Single(), new Vector3(5, 0, 0));
    }

    [Test]
    public void A_particle_with_no_motion_stays_at_its_origin_and_moves_with_the_emitter()
    {
        var system = new ParticleSystemDefinition(Plane, Keys(1))
        {
            SpawnKind = SpawnKind.Single,
            OriginKind = OriginKind.BoxCenter,
            MotionKind = MotionKind.None,
            Offset = new Vector3(0, 1, 0),
        };
        var id = Start(system);

        _manager.SetEmitter(id, new Transform3D(Basis.Identity, new Vector3(3, 0, 0)));
        _manager.Step(0.1f);

        AssertNear(Positions(Plane).Single(), new Vector3(3, 1, 0));
    }

    [Test]
    public void The_over_life_keys_are_evenly_spaced_over_the_life_and_the_last_key_holds_until_the_particle_ends()
    {
        Start(Burst(count: 1, life: 0.75f) with { OverLife = Keys(1, 2, 4) });

        Assert.That(SizesOverSteps(6, 0.125f), Is.EqualTo(new[] { 1.5f, 2, 3, 4, 4, 0 }).Within(Tolerance));
    }

    [Test]
    public void A_key_change_keeps_the_time_past_the_key_and_one_step_can_pass_more_than_one_key()
    {
        Start(Burst(count: 1) with { OverLife = Keys(1, 2, 4, 8) });

        Assert.That(SizesOverSteps(3, 0.375f), Is.EqualTo(new[] { 3f, 8, 0 }).Within(Tolerance));
    }

    private List<float> SizesOverSteps(int count, float delta)
    {
        var sizes = new List<float>();

        for (var step = 0; step < count; step++)
        {
            _manager.Step(delta);

            var batch = BatchOf(Plane);

            sizes.Add(batch.Count == 0 ? 0 : TransformAt(batch, 0).Basis.X.Length());
        }

        return sizes;
    }

    [Test]
    public void A_billboard_particle_has_its_size_and_no_angle_and_another_particle_turns_by_its_angle()
    {
        var turned = Burst(count: 1) with
        {
            OverLife = [new ParticleKey(2, Colors.White, new Vector3(0, Mathf.Pi / 2, 0))],
        };

        Start(turned);
        Start(new ParticleSystemDefinition(Glow, turned.OverLife) with
        {
            SpawnKind = SpawnKind.Burst,
            OriginKind = OriginKind.BoxCenter,
            MotionKind = MotionKind.Ballistic,
        });
        _manager.Step(0.1f);

        AssertNear(TransformAt(BatchOf(Plane), 0).Basis.X, new Vector3(2, 0, 0));
        AssertNear(TransformAt(BatchOf(Glow), 0).Basis.X, new Vector3(0, 0, -2));
    }

    [Test]
    public void A_burst_that_does_not_loop_ends_with_its_last_particle()
    {
        Start(Burst(life: 0.5f));

        _manager.Step(0.25f);
        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.Zero);

        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.Zero);
    }

    [Test]
    public void A_burst_that_loops_spawns_again_after_its_last_particle_and_has_no_play_time()
    {
        Start(Burst(life: 0.5f) with { PlayTime = 0.1f }, loops: true);

        for (var step = 0; step < 8; step++)
        {
            _manager.Step(0.25f);
        }

        Assert.That(_manager.InstanceCount, Is.EqualTo(3));
    }

    [Test]
    public void A_system_ends_at_its_play_time()
    {
        Start(Burst(life: 10) with { PlayTime = 0.5f });

        _manager.Step(0.25f);
        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(3));

        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.Zero);
    }

    [Test]
    public void A_system_draws_nothing_until_its_delay_has_passed()
    {
        Start(Burst(life: 10) with { Delay = 0.5f });

        _manager.Step(0.25f);
        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.Zero);

        // If the system has no play time, only Play in the original spawns a delayed burst. Because Play occurs before
        // the end of the delay, the burst does not spawn.
        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.Zero);
    }

    [Test]
    public void A_delayed_burst_with_a_play_time_spawns_after_the_delay_at_the_size_of_its_first_key()
    {
        Start(Burst(life: 10) with { Delay = 0.5f, PlayTime = 2, OverLife = Keys(3) });

        _manager.Step(0.25f);
        _manager.Step(0.25f);
        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(3));
        Assert.That(TransformAt(BatchOf(Plane), 0).Basis.X.Length(), Is.EqualTo(3).Within(Tolerance));
    }

    [Test]
    public void A_continuous_particle_draws_at_the_size_and_color_of_its_first_key_in_the_step_it_spawns()
    {
        var color = new Color(1, 0.5f, 0.25f, 0.75f);

        Start(Continuous(count: 1, life: 1) with
        {
            OverLife = [new ParticleKey(0.1f, color, Vector3.Zero), new ParticleKey(0.2f, Colors.White, Vector3.Zero)],
        });
        _manager.Step(0.01f);

        var batch = BatchOf(Plane);

        Assert.That(TransformAt(batch, 0).Basis.X.Length(), Is.EqualTo(0.1f).Within(Tolerance));
        Assert.That(ColorAt(batch, 0), Is.EqualTo(color));
    }

    [Test]
    public void Each_particle_shows_the_model_effect_placed_and_scaled_by_the_particle()
    {
        Start(Single(ModelEffect(new Vector3(1, 0, 0))) with
        {
            Offset = new Vector3(0, 1, 0),
            OverLife = Keys(2),
        }, new Vector3(5, 0, 0));
        _manager.Step(0.1f);

        var instance = TransformAt(BatchOf(Glow), 0);

        AssertNear(instance.Origin, new Vector3(7, 1, 0));
        Assert.That(instance.Basis.X.Length(), Is.EqualTo(2).Within(Tolerance));
    }

    [Test]
    public void A_single_particle_holds_its_model_effect_in_the_step_it_spawns_again()
    {
        var moving = new ModelEffectDefinition([
            new SubEffectDefinition([Glow], [
                new SubEffectKey(1, Vector3.One, Vector3.Zero, Vector3.Zero, Colors.White),
                new SubEffectKey(1, Vector3.One, Vector3.Zero, new Vector3(1, 0, 0), Colors.White)
            ])
        ]);

        Start(Single(moving) with { Life = 0.5f });

        for (var step = 0; step < 4; step++)
        {
            _manager.Step(0.25f);
        }

        // Because the particle spawns again in steps 2 and 4, the model effect played for only 0.5 s of its 1 s.
        AssertNear(Positions(Glow).Single(), new Vector3(0.5f, 0, 0));
    }

    [Test]
    public void The_particles_of_a_burst_share_one_play_of_the_model_effect()
    {
        Start(new ParticleSystemDefinition(ModelEffect(Vector3.Zero), false, Keys(1)) with
        {
            ParticleCount = 4,
            SpawnKind = SpawnKind.Burst,
            OriginKind = OriginKind.BoxCenter,
            MotionKind = MotionKind.Ballistic,
            Life = 10,
        });
        _manager.Step(0.1f);

        Assert.That(BatchOf(Glow).Count, Is.EqualTo(4));
    }

    [Test]
    public void A_particle_alpha_below_one_takes_the_place_of_the_model_effect_alpha_and_its_color_does_not()
    {
        Start(Single(ModelEffect(Vector3.Zero, color: new Color(1, 0.5f, 0, 1))) with
        {
            OverLife = [new ParticleKey(1, new Color(0, 0, 1, 0.25f), Vector3.Zero)],
        });
        _manager.Step(0.1f);

        Assert.That(ColorAt(BatchOf(Glow), 0), Is.EqualTo(new Color(1, 0.5f, 0, 0.25f)));
    }

    [Test]
    public void A_billboard_model_effect_turns_as_a_whole_to_the_camera()
    {
        // The camera looks along -X. Its right is -Z, and the board forward is -X.
        _manager.Camera = new Basis(Vector3.Up, Mathf.Pi / 2);

        Start(Single(ModelEffect(new Vector3(1, 0, 0)), billboard: true));
        _manager.Step(0.1f);

        AssertNear(TransformAt(BatchOf(Glow), 0).Origin, new Vector3(0, 0, -1));
    }

    [Test]
    public void A_billboard_model_effect_gives_its_billboard_parts_no_camera_turn_because_the_shader_adds_it()
    {
        _manager.Camera = new Basis(Vector3.Up, Mathf.Pi / 2) * new Basis(Vector3.Right, -Mathf.Pi / 3);

        Start(Single(new ModelEffectDefinition([
            new SubEffectDefinition([Plane],
                [new SubEffectKey(1, new Vector3(2, 1, 1), Vector3.Zero, Vector3.Zero, Colors.White)])
        ]), billboard: true) with { OverLife = Keys(0.5f) });
        _manager.Step(0.1f);

        var basis = TransformAt(BatchOf(Plane), 0).Basis;

        Assert.That(basis.IsEqualApprox(Basis.FromScale(new Vector3(1, 0.5f, 0.5f))), Is.True, $"{basis}");
    }

    [Test]
    public void A_billboard_part_of_a_model_effect_bound_to_a_dummy_stands_at_the_particle_not_at_its_key_position()
    {
        Start(Single(new ModelEffectDefinition([
            new SubEffectDefinition([Plane],
                [new SubEffectKey(1, Vector3.One, Vector3.Zero, new Vector3(0.5f, 1.5f, 0), Colors.White)])
        ])) with { BindsToDummy = true }, new Vector3(10, 0, 0));
        _manager.Step(0.1f);

        AssertNear(Positions(Plane).Single(), new Vector3(10, 0, 0));
    }

    [Test]
    public void A_system_ends_with_its_model_effect_when_the_effect_does_not_loop()
    {
        Start(Single(ModelEffect(Vector3.Zero, time: 0.5f)));

        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(1));

        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.Zero);
    }

    [Test]
    public void The_model_effect_loops_when_the_effect_loops_or_the_system_does_not_end_with_it()
    {
        Start(Single(ModelEffect(Vector3.Zero, time: 0.5f)), loops: true);
        Start(Single(ModelEffect(Vector3.Zero, time: 0.5f)) with { EndsWithModelEffect = false });

        for (var step = 0; step < 4; step++)
        {
            _manager.Step(0.25f);
        }

        Assert.That(_manager.InstanceCount, Is.EqualTo(2));
    }

    [Test]
    public void A_model_effect_that_repeats_until_the_play_time_ends_at_the_play_time()
    {
        var emote = Single(ModelEffect(Vector3.Zero, time: 0.5f)) with { PlayTime = 1.5f };

        _manager.Start(new ParticleEffectDefinition([emote]), Transform3D.Identity, loops: false,
            repeatsUntilPlayTime: true);

        for (var step = 0; step < 6; step++)
        {
            _manager.Step(0.25f);
        }

        Assert.That(_manager.InstanceCount, Is.EqualTo(1));

        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.Zero);
        Assert.That(_manager.EffectCount, Is.Zero);
    }

    [Test]
    public void An_effect_ends_when_each_of_its_systems_has_ended()
    {
        _manager.Start(new ParticleEffectDefinition([Burst(life: 0.25f), Burst(life: 0.75f)]), Transform3D.Identity,
            loops: false);

        _manager.Step(0.5f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(3));

        _manager.Step(0.5f);

        Assert.That(_manager.InstanceCount, Is.Zero);
    }

    [Test]
    public void With_no_spawn_interval_each_slot_with_no_live_particle_spawns_in_the_same_step()
    {
        Start(Continuous(count: 5, life: 0.25f), loops: true);

        var counts = new List<int>();

        for (var step = 0; step < 5; step++)
        {
            _manager.Step(0.1f);
            counts.Add(_manager.InstanceCount);
        }

        // As in the original, a slot whose particle stops in a step spawns again in the next step.
        Assert.That(counts, Is.EqualTo(new[] { 5, 5, 5, 0, 5 }));
    }

    [TestCase(1 / 25f)]
    [TestCase(1 / 60f)]
    [TestCase(1 / 144f)]
    public void A_continuous_spawn_keeps_the_same_rate_at_each_step_time(float delta)
    {
        Assert.That(MeanLiveCount(delta), Is.EqualTo(MeanLiveCount(1 / 240f)).Within(1));
    }

    /// <summary>
    /// The mean number of live particles from second 2 to second 6. All slots spawn and stop many times.
    /// </summary>
    private static float MeanLiveCount(float delta)
    {
        using var manager = new EffectManager(new ConstantRandom(HalfNumber));
        var stepCount = Mathf.RoundToInt(6 / delta);
        var sum = 0f;
        var time = 0f;

        manager.Start(new ParticleEffectDefinition([Continuous(count: 100, life: 1, interval: 0.05f)]),
            Transform3D.Identity, loops: true);

        for (var step = 0; step < stepCount; step++)
        {
            manager.Step(delta);

            if (step * delta >= 2)
            {
                sum += manager.InstanceCount * delta;
                time += delta;
            }
        }

        return sum / time;
    }

    private static ParticleSystemDefinition GlowBurst(float life)
    {
        return new ParticleSystemDefinition(Glow, Keys(1))
        {
            SpawnKind = SpawnKind.Burst,
            OriginKind = OriginKind.BoxCenter,
            MotionKind = MotionKind.Ballistic,
            Life = life,
        };
    }

    [Test]
    public void A_system_that_stops_emitting_spawns_no_more_and_draws_its_live_particles_until_they_end()
    {
        var snow = Continuous(life: 0.6f) with { PlayTime = 0.5f, StopBehavior = StopBehavior.StopEmitting };

        _manager.Start(new ParticleEffectDefinition([snow, GlowBurst(life: 2)]), Transform3D.Identity, loops: false);

        var counts = new List<int>();

        for (var step = 0; step < 5; step++)
        {
            _manager.Step(0.25f);
            counts.Add(BatchOf(Plane).Count);
        }

        Assert.That(counts, Is.EqualTo(new[] { 3, 3, 3, 0, 0 }));
        Assert.That(BatchOf(Glow).Count, Is.EqualTo(1), "the other system keeps the effect playing");
    }

    [Test]
    public void An_effect_does_not_wait_for_a_system_that_stops_emitting()
    {
        var snow = Continuous(life: 10) with { PlayTime = 0.5f, StopBehavior = StopBehavior.StopEmitting };

        _manager.Start(new ParticleEffectDefinition([snow, GlowBurst(life: 1)]), Transform3D.Identity, loops: false);

        for (var step = 0; step < 3; step++)
        {
            _manager.Step(0.25f);
        }

        Assert.That(BatchOf(Plane).Count, Is.EqualTo(3), "the live particles draw after the system stops emitting");

        _manager.Step(0.25f);

        Assert.That(BatchOf(Plane).Count, Is.Zero,
            "as in the original, the step in which the other system stops draws nothing, because no system plays");

        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.Zero);
    }

    private record FireTime(float Delay, float PlayTime);

    private void StepFor(float seconds, float step = 0.25f)
    {
        for (var time = 0f; time < seconds - (step / 2); time += step)
        {
            _manager.Step(step);
        }
    }

    [Test]
    public void A_system_with_no_play_time_stops_after_the_longest_play_time_of_the_effect()
    {
        var timed = Continuous(count: 1, life: 10) with { PlayTime = 1 };

        _manager.Start(new ParticleEffectDefinition([Continuous(life: 10), timed]), Transform3D.Identity,
            loops: false);
        StepFor(1);

        Assert.That(_manager.EffectCount, Is.EqualTo(1));

        StepFor(0.5f);

        Assert.That(_manager.EffectCount, Is.Zero);
    }

    [Test]
    public void A_system_with_no_play_time_stops_after_its_particle_life_when_no_system_has_a_play_time()
    {
        Start(Continuous(life: 2));
        StepFor(2);

        Assert.That(_manager.EffectCount, Is.EqualTo(1));

        StepFor(0.5f);

        Assert.That(_manager.EffectCount, Is.Zero);
    }

    [Test]
    public void A_system_with_no_play_time_in_an_effect_that_loops_plays_without_end()
    {
        Start(Continuous(life: 2), loops: true);
        StepFor(60);

        Assert.That(_manager.EffectCount, Is.EqualTo(1));
    }

    [Test]
    public void A_stopped_system_with_no_play_time_spawns_no_more_and_its_particles_draw_while_the_effect_plays()
    {
        var fire = Continuous(count: 50, life: 3) with
        {
            RangeDivisor = 4,
            StopBehavior = StopBehavior.StopEmitting,
        };
        var strip = Single(ModelEffect(Vector3.Zero, time: 4.5f)) with { Life = 4.5f };

        _manager.Start(new ParticleEffectDefinition([fire, strip]), Transform3D.Identity, loops: false);
        StepFor(3.25f);

        var counts = new List<int>();

        for (var step = 0; step < 4; step++)
        {
            counts.Add(BatchOf(Plane).Count);
            _manager.Step(0.25f);
        }

        Assert.That(counts, Is.EqualTo(new[] { 50, 50, 50, 0 }),
            "the particles of the fire draw to the end of their life after 3 s, and do not spawn again");
        Assert.That(_manager.EffectCount, Is.EqualTo(1), "the strip plays to 4.5 s");

        StepFor(0.5f);

        Assert.That(_manager.EffectCount, Is.Zero);
    }

    [Test]
    public void A_smoke_with_no_play_time_stops_together_with_the_last_fire()
    {
        var blast = Burst(life: 1) with { PlayTime = 0.8f };
        var smoke = Continuous(count: 20, life: 4) with
        {
            Delay = 1.2f,
            StopBehavior = StopBehavior.StopEmitting,
        };
        var fires = new[]
            {
                new FireTime(1, 10), new FireTime(1.2f, 10.5f), new FireTime(1.4f, 10.8f), new FireTime(1.6f, 11),
                new FireTime(1.8f, 11.2f),
            }
            .Select(fire => Continuous(life: 3, interval: 0.1f) with
            {
                Delay = fire.Delay,
                PlayTime = fire.PlayTime,
                StopBehavior = StopBehavior.StopEmitting,
            });

        _manager.Start(new ParticleEffectDefinition([blast, blast, blast, smoke, ..fires]), Transform3D.Identity,
            loops: false);
        StepFor(11);

        Assert.That(_manager.EffectCount, Is.EqualTo(1));

        StepFor(0.75f);

        Assert.That(_manager.EffectCount, Is.Zero);
    }

    [TestCase(1, 0, 0, 0, 0, -1)]
    [TestCase(1, 1, 0, 0, 0, -1)]
    [TestCase(0, 1, 0, 1, 0, 0)]
    public void A_particle_that_aligns_to_its_velocity_turns_its_z_axis_to_the_velocity_and_keeps_x_horizontal(
        float directionX, float directionY, float directionZ, float rightX, float rightY, float rightZ)
    {
        var direction = new Vector3(directionX, directionY, directionZ);

        Start(new ParticleSystemDefinition(Glow, Keys(2))
        {
            SpawnKind = SpawnKind.Continuous,
            OriginKind = OriginKind.BoxCenter,
            VelocityKind = VelocityKind.Direction,
            Speed = 3,
            Direction = direction,
            MotionKind = MotionKind.Linear,
            AlignToVelocity = true,
            Life = 10,
        });
        _manager.Step(0.1f);
        _manager.Step(0.1f);

        var basis = TransformAt(BatchOf(Glow), 0).Basis;

        AssertNear(basis.Z, direction.Normalized() * 2);
        AssertNear(basis.X, new Vector3(rightX, rightY, rightZ) * 2);
        AssertNear(basis.Y, direction.Normalized().Cross(new Vector3(rightX, rightY, rightZ)) * 2);
    }

    private class Plateau(float height) : ITerrain
    {
        public float GroundHeightAt(float x, float z)
        {
            return x < 0 ? -1 : height;
        }
    }

    private static readonly DrawKey Shadow = new DrawKey(DrawKey.DecalMesh, "textures/effect/shadow.png",
        BlendClass.Normal, Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);

    private static ParticleSystemDefinition Decal()
    {
        return new ParticleSystemDefinition(Shadow,
            [new ParticleKey(5, Colors.White, Vector3.Zero), new ParticleKey(5, Colors.Transparent, Vector3.Zero)])
        {
            SpawnKind = SpawnKind.OneShot,
            OriginKind = OriginKind.BoxCenter,
            MotionKind = MotionKind.None,
            Offset = new Vector3(0, 1, 0),
            Life = 2,
        };
    }

    [Test]
    public void A_decal_shows_on_the_ground_below_its_particle_with_the_size_and_color_of_its_keys()
    {
        _manager.Terrain = new Plateau(2);
        Start(Decal(), new Vector3(1, 5, 3));

        _manager.Step(0.5f);

        var decal = _manager.Decals.Single();

        Assert.That(decal.Key, Is.EqualTo(Shadow));
        AssertNear(decal.Position, new Vector3(1, 2, 3));
        Assert.That(decal.Size, Is.EqualTo(5));
        Assert.That(decal.Color.A, Is.EqualTo(0.5f).Within(Tolerance));
        Assert.That(_manager.InstanceCount, Is.Zero, "a decal is not a batch instance");
    }

    [Test]
    public void A_decal_with_no_terrain_shows_at_the_height_of_its_particle()
    {
        Start(Decal(), new Vector3(1, 5, 3));

        _manager.Step(0.5f);

        AssertNear(_manager.Decals.Single().Position, new Vector3(1, 6, 3));
    }

    [Test]
    public void A_decal_ends_with_its_effect_after_its_last_key()
    {
        var id = Start(Decal());

        _manager.Step(1);
        _manager.Step(1.5f);

        Assert.That(_manager.Decals, Is.Empty);
        Assert.That(_manager.TryGetEmitter(id, out _), Is.False);
    }

    [Test]
    public void A_decal_of_an_effect_that_loops_shows_again_after_its_last_key()
    {
        Start(Decal(), loops: true);

        _manager.Step(1);
        _manager.Step(1.5f);

        Assert.That(_manager.Decals, Has.Count.EqualTo(1));
    }

    private static ParticleSystemDefinition Falling(Vector3? direction = null)
    {
        return Continuous(count: 1, life: 0) with
        {
            VelocityKind = VelocityKind.Direction,
            Speed = 10,
            Direction = direction ?? Vector3.Down,
            EndKind = EndKind.GroundContact,
            HitEffect = "splash",
        };
    }

    private static ParticleSystemDefinition OnPath(params Vector3[] points)
    {
        return Continuous(count: 1, life: 0) with
        {
            PathPoints = points,
            PathSpeed = 1,
            StopBehavior = StopBehavior.StopEmitting,
        };
    }

    [Test]
    public void A_particle_ends_below_the_terrain_and_starts_its_hit_effect_on_the_ground_below_it()
    {
        _manager.Terrain = new Plateau(2);
        Start(Falling(), new Vector3(3, 3, 4));

        _manager.Step(0.05f);
        _manager.Step(0.1f);

        Assert.That(_manager.Hits, Is.Empty, "the particle is on the ground and not below it");
        Assert.That(_manager.InstanceCount, Is.EqualTo(1));

        _manager.Step(0.05f);

        Assert.That(_manager.Hits, Is.EqualTo(new[] { new HitEffectEvent("splash", new Vector3(3, 2, 4)) }));
        Assert.That(_manager.InstanceCount, Is.Zero);

        _manager.Step(0.01f);

        Assert.That(_manager.Hits, Is.Empty, "the hit effect starts one time");
    }

    [Test]
    public void With_no_terrain_the_ground_is_at_a_height_of_0()
    {
        Start(Falling(), new Vector3(3, 0.5f, 4));

        _manager.Step(0.01f);
        _manager.Step(0.1f);

        Assert.That(_manager.Hits.Single().Point, Is.EqualTo(new Vector3(3, 0, 4)));
    }

    [Test]
    public void A_particle_above_the_highest_point_ends_and_starts_its_hit_effect_on_the_ground()
    {
        _manager.Terrain = new Plateau(2);
        Start(Falling(Vector3.Up), new Vector3(3, 49.5f, 4));

        _manager.Step(0.01f);
        _manager.Step(0.1f);

        Assert.That(_manager.Hits.Single().Point, Is.EqualTo(new Vector3(3, 2, 4)));
    }

    [Test]
    public void A_ground_contact_with_no_hit_effect_ends_the_particle_and_starts_nothing()
    {
        Start(Falling() with { HitEffect = null }, new Vector3(3, 0.5f, 4));

        _manager.Step(0.01f);
        _manager.Step(0.1f);

        Assert.That(_manager.Hits, Is.Empty);
        Assert.That(_manager.InstanceCount, Is.Zero);
    }

    [Test]
    public void The_path_moves_the_origin_along_its_points_at_its_speed_and_starts_again_at_its_first_point()
    {
        Start(Continuous(count: 1, life: 0) with
        {
            PathPoints = [Vector3.Zero, new Vector3(2, 0, 0), new Vector3(2, 0, 1)],
            PathSpeed = 2,
            MotionKind = MotionKind.None,
            Offset = new Vector3(0, 1, 0),
        }, new Vector3(10, 0, 0));

        _manager.Step(0.5f);
        AssertNear(Positions(Plane).Single(), new Vector3(11, 1, 0));

        _manager.Step(0.75f);
        AssertNear(Positions(Plane).Single(), new Vector3(12, 1, 0.5f));

        _manager.Step(0.5f);
        AssertNear(Positions(Plane).Single(), new Vector3(10.5f, 1, 0));
    }

    [Test]
    public void At_the_end_of_its_path_a_system_starts_its_hit_effect_on_the_ground_below_the_last_point_one_time()
    {
        _manager.Terrain = new Plateau(2);

        Start(OnPath(Vector3.Zero, new Vector3(0, -3, 0)) with
        {
            EndKind = EndKind.PathEnd,
            HitEffect = "spark",
            Offset = new Vector3(1, 5, 0),
        }, new Vector3(3, 0, 4));

        _manager.Step(2);

        Assert.That(_manager.Hits, Is.Empty);
        Assert.That(_manager.InstanceCount, Is.EqualTo(1));

        _manager.Step(2);

        Assert.That(_manager.Hits, Is.EqualTo(new[] { new HitEffectEvent("spark", new Vector3(4, 2, 4)) }));

        Assert.That(_manager.InstanceCount, Is.Zero, "the effect of one system that stops draws nothing");

        _manager.Step(3);

        Assert.That(_manager.Hits, Is.Empty);
    }

    [Test]
    public void A_path_end_over_the_sea_starts_the_hit_effect_a_tenth_of_a_metre_above_0()
    {
        _manager.Terrain = new Plateau(2);
        Start(OnPath(Vector3.Zero, new Vector3(0, 0, 1)) with { EndKind = EndKind.PathEnd, HitEffect = "spark" },
            new Vector3(-5, 3, 0));

        _manager.Step(1.5f);

        Assert.That(_manager.Hits.Single().Point, Is.EqualTo(new Vector3(-5, 0.1f, 1)));
    }

    [Test]
    public void A_system_that_stops_at_its_path_end_spawns_no_more_and_its_live_particles_continue()
    {
        var other = Continuous(count: 1, life: 10) with { SpawnKind = SpawnKind.Single };

        _manager.Start(new ParticleEffectDefinition([
            OnPath(Vector3.Zero, new Vector3(1, 0, 0)) with
            {
                Life = 1.5f,
                EndKind = EndKind.PathEnd,
                HitEffect = "spark",
            },
            other,
        ]), Transform3D.Identity, loops: true);

        _manager.Step(0.5f);
        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(2));

        _manager.Step(0.5f);

        Assert.That(_manager.Hits, Has.Count.EqualTo(1));
        Assert.That(_manager.InstanceCount, Is.EqualTo(2), "another system plays, so the effect draws");

        _manager.Step(0.5f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(2), "its live particle continues");

        _manager.Step(1.5f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(1), "it spawns no more");
    }

    [Test]
    public void A_billboard_mesh_on_a_spiral_turns_about_its_y_axis_before_the_camera_turn()
    {
        Start(Continuous(count: 1, life: 10) with
        {
            VelocityKind = VelocityKind.Direction,
            Speed = 1,
            Direction = Vector3.Right,
            MotionKind = MotionKind.Spiral,
            OrbitSpeed = Mathf.Pi,
        });

        // The first step spawns the particle, and the next two steps turn it by 90 degrees.
        _manager.Step(0.25f);
        _manager.Step(0.25f);
        _manager.Step(0.25f);

        var basis = TransformAt(BatchOf(Plane), 0).Basis;

        AssertNear(basis.X, new Vector3(0, 0, -1));
        AssertNear(basis.Z, new Vector3(1, 0, 0));
    }

    [Test]
    public void A_system_with_a_segment_origin_stops_when_the_emitter_gives_no_segment()
    {
        Start(Continuous() with { OriginKind = OriginKind.Segment });

        _manager.Step(0.1f);

        Assert.That(_manager.InstanceCount, Is.Zero);
        Assert.That(_manager.Batches.Single().Count, Is.Zero);
    }

    [Test]
    public void A_segment_origin_places_particles_at_the_parts_of_the_segment_and_ignores_offset_and_path()
    {
        // HalfNumber mod 4 is 0, so each particle spawns at the start of the segment.
        var id = Start(Continuous(count: 4, life: 10) with
        {
            OriginKind = OriginKind.Segment,
            Offset = new Vector3(0, 5, 0),
            PathPoints = [Vector3.Zero, new Vector3(9, 0, 0)],
            PathSpeed = 1,
        });

        _manager.SetSegment(id, new EmitterSegment(new Vector3(1, 1, 1), new Vector3(1, 5, 1)));
        _manager.Step(0.1f);

        Assert.That(Positions(Plane), Has.Count.EqualTo(4).And.All.EqualTo(new Vector3(1, 1, 1)));
    }

    [Test]
    public void A_ring_places_one_particle_at_each_equal_angle_and_the_orbit_turns_them_about_the_centre()
    {
        Start(Burst(count: 4, life: 10) with
        {
            SpawnKind = SpawnKind.OneShot,
            OriginKind = OriginKind.Ring,
            RingRadius = 2,
            MotionKind = MotionKind.Orbit,
            OrbitSpeed = Mathf.Pi,
            Offset = new Vector3(0, 1, 0),
        }, new Vector3(10, 0, 0));

        _manager.Step(0.5f);

        var positions = Positions(Plane);

        AssertNear(positions[0], new Vector3(12, 1, 0));
        AssertNear(positions[1], new Vector3(10, 1, -2));
        AssertNear(positions[2], new Vector3(8, 1, 0));
        AssertNear(positions[3], new Vector3(10, 1, 2));
    }

    [Test]
    public void Looping_keys_start_again_after_the_last_key_and_the_last_key_changes_to_the_first()
    {
        Start(Burst(count: 1, life: 2) with
        {
            SpawnKind = SpawnKind.OneShot,
            OverLife = Keys(1, 3),
            LifeLoops = true,
        });

        _manager.Step(1.5f);
        Assert.That(TransformAt(BatchOf(Plane), 0).Basis.X.Length(), Is.EqualTo(2).Within(Tolerance));

        _manager.Step(1);
        Assert.That(_manager.InstanceCount, Is.EqualTo(1), "the particle does not end");

        _manager.Step(0.25f);
        Assert.That(TransformAt(BatchOf(Plane), 0).Basis.X.Length(), Is.EqualTo(2.5f).Within(Tolerance),
            "the time after the last key goes to the first key");
    }

    [Test]
    public void A_one_shot_spawn_spawns_every_particle_one_time_also_with_a_delay()
    {
        Start(Burst(count: 2, life: 0.5f) with { SpawnKind = SpawnKind.OneShot, Delay = 0.5f });

        _manager.Step(0.25f);
        _manager.Step(0.25f);
        Assert.That(_manager.InstanceCount, Is.Zero);

        _manager.Step(0.25f);
        Assert.That(_manager.InstanceCount, Is.EqualTo(2));

        _manager.Step(0.5f);
        Assert.That(_manager.InstanceCount, Is.Zero);
        Assert.That(_manager.Batches.Single().Count, Is.Zero);
    }

    [Test]
    public void The_delay_runs_when_the_camera_looks_away_from_the_effect()
    {
        _manager.Camera = Basis.FromEuler(new Vector3(0, Mathf.Pi, 0));
        Start(Continuous(life: 10) with { Delay = 0.5f }, new Vector3(0, 0, 20));

        _manager.Step(0.25f);
        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.Zero);

        _manager.Step(0.25f);

        Assert.That(_manager.InstanceCount, Is.EqualTo(3));
    }

    [Test]
    public void Worker_threads_draw_the_same_instances_and_bounds_as_the_main_thread()
    {
        using var threaded = new EffectManager(new ConstantRandom(HalfNumber), workerCount: 3);
        var system = Burst(count: 5, life: 0.5f) with
        {
            OriginKind = OriginKind.Box,
            BoxSize = new Vector3(2, 2, 2),
            VelocityKind = VelocityKind.RandomBox,
            Speed = 3,
            Direction = new Vector3(1, 1, 1),
        };

        for (var i = 0; i < 40; i++)
        {
            var emitter = new Transform3D(Basis.Identity, new Vector3(i, 0, -i));
            var effect = new ParticleEffectDefinition([system, Single(ModelEffect(new Vector3(0, 1, 0)))]);

            _manager.Start(effect, emitter, loops: true);
            threaded.Start(effect, emitter, loops: true);
        }

        for (var step = 0; step < 20; step++)
        {
            _manager.Step(0.05f);
            threaded.Step(0.05f);
        }

        foreach (var key in new[] { Plane, Glow })
        {
            var expected = BatchOf(key);
            var actual = threaded.Batches.Single(batch => batch.Key == key);

            Assert.That(actual.Count, Is.EqualTo(expected.Count));
            Assert.That(actual.Bounds, Is.EqualTo(expected.Bounds));
            Assert.That(Origins(actual), Is.EquivalentTo(Origins(expected)));
        }
    }

    private static IEnumerable<Vector3> Origins(EffectBatch batch)
    {
        return Enumerable.Range(0, batch.Count).Select(index => TransformAt(batch, index).Origin);
    }

    [Test]
    public void A_step_with_worker_threads_makes_no_managed_allocation()
    {
        var probe = new AllocationProbe(HalfNumber);
        using var threaded = new EffectManager(probe, workerCount: 3);
        var burst = Burst(count: 20, life: 0.3f) with
        {
            OriginKind = OriginKind.Box,
            BoxSize = Vector3.One,
            RangeDivisor = 2,
        };
        var snow = Continuous(count: 10, life: 0.2f, interval: 0.01f) with
        {
            OriginKind = OriginKind.Box,
            BoxSize = Vector3.One,
            VelocityKind = VelocityKind.RandomRange,
            Speed = 2,
            Direction = Vector3.One,
            RandomSigns = true,
            VelocityRangeDivisor = 2,
            Jitter = Vector3.One,
            EndKind = EndKind.CenterDistance,
            EndDistance = 0.1f,
        };
        var effect = new ParticleEffectDefinition([burst, snow, Single(ModelEffect(Vector3.Zero))]);

        for (var i = 0; i < 200; i++)
        {
            threaded.Start(effect, new Transform3D(Basis.Identity, new Vector3(i, 0, 0)), loops: true);
        }

        // Each worker thread allocates memory one time, at its first run.
        for (var step = 0; step < 20; step++)
        {
            threaded.Step(0.05f);
        }

        var allocated = 0L;

        // .NET makes the objects behind a lock at the first wait or contention, which can come in a later step. So one
        // run without allocations is enough: a step that always allocates fails each run.
        for (var run = 0; run < AllocationRunLimit; run++)
        {
            probe.Reset();

            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var step = 0; step < 50; step++)
            {
                threaded.Step(0.05f);
            }

            allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            if (allocated == 0 && probe.Allocated == 0)
            {
                break;
            }
        }

        Assert.That(allocated, Is.Zero, "the main thread allocated");
        Assert.That(probe.Allocated, Is.Zero, "a thread that takes random numbers allocated");
    }

    /// <summary>
    /// Calculates the sum of the memory that each thread allocates between two of its calls. Because the other threads
    /// of the test run also allocate memory, the total of the process does not show the step allocations.
    /// </summary>
    private class AllocationProbe(int number) : IRandomSource
    {
        [ThreadStatic] private static long _lastAllocated;

        private long _allocated;

        public long Allocated => Interlocked.Read(ref _allocated);

        public void Reset()
        {
            Interlocked.Exchange(ref _allocated, 0);
        }

        public int Next()
        {
            var allocated = GC.GetAllocatedBytesForCurrentThread();

            if (_lastAllocated != 0)
            {
                Interlocked.Add(ref _allocated, allocated - _lastAllocated);
            }

            _lastAllocated = allocated;

            return number;
        }
    }
}
