using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Assets.Effects;
using Original = System.Numerics;

namespace OpenPKO.Client.Tests.Rendering.Effects.Fidelity;

/// <summary>
/// Each original system type runs two times: as the literal copy of its original formula and as its module set. Both
/// runs use the same random numbers and must draw the same particles and start the same hit effects at each step.
/// </summary>
public class ParticleFidelityTests
{
    private const float Tolerance = 1e-4f;

    private const uint Seed = 118;

    private const int StepCount = 400;

    private static readonly DrawKey Plane = new DrawKey(BuiltInMesh.RectPlane, "textures/effect/smoke.png",
        BlendClass.Normal, Billboard: true, BaseMaterial3D.TextureFilterEnum.Nearest);

    private static readonly Original.Vector4[] FadeOut =
    [
        new Original.Vector4(1, 1, 1, 1), new Original.Vector4(1, 0.5f, 0.25f, 0.75f), new Original.Vector4(0, 0, 1, 0)
    ];

    private static readonly OriginalPath Arc = new OriginalPath(
        Enumerable.Range(0, 11)
            .Select(point => new Original.Vector3(point * 0.3f, MathF.Sin(point * 0.5f), 4 - (point * 0.41f)))
            .ToArray(), 2.5f);

    private static readonly Original.Vector3[] ItemDummies =
    [
        new Original.Vector3(10.5f, -3, 3.5f), new Original.Vector3(10, -4, 1.5f)
    ];

    public record OriginalValues(
        int Type,
        int Count,
        float[] Range,
        float[] Sizes,
        Original.Vector4[] Colors,
        float Life,
        float Velocity,
        Original.Vector3 Direction,
        Original.Vector3 Acceleration,
        Original.Vector3 Offset,
        float Delay,
        float PlayTime,
        int Roadom,
        float Step = 0,
        OriginalPath? Path = null,
        string HitEffect = "");

    public record OriginalPath(Original.Vector3[] Points, float Velocity);

    public record FidelityCase(string Name, bool Loops, float[] Deltas)
    {
        public OriginalValues Values { get; init; } = null!;

        public SlopedGround? Map { get; init; }

        /// <summary>
        /// The positions of item dummy 1 and item dummy 2.
        /// </summary>
        public Original.Vector3[]? Dummies { get; init; }

        public override string ToString() => Name;
    }

    private record DrawnParticle(Vector3 Position, float Size, Color Color);

    /// <summary>
    /// A ground with a height for each original grid cell, partly below 0.
    /// </summary>
    public class SlopedGround : OriginalParticleSystem.IGridHeight, ITerrain
    {
        public float GetGridHeight(int nX, int nY)
        {
            return (Math.Abs((nX * 7) + (nY * 3)) % 5 * 0.3f) - 0.4f;
        }

        public float GroundHeightAt(float x, float z)
        {
            return GetGridHeight((int)x * 2, (int)z * 2);
        }
    }

    private static OriginalValues Blast(float delay = 0, float playTime = 0.7f, int roadom = 2)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_BLAST, 20, [2, 4, 0], [0.5f, 1.2f, 2], FadeOut,
            0.9f, 10, new Original.Vector3(0.16f, 0.1f, 0.3f), new Original.Vector3(0, 1, -2),
            new Original.Vector3(0.5f, -1, 1), delay, playTime, roadom);
    }

    private static OriginalValues Model(float delay = 0, float playTime = 0)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_MODEL, 1, [5, 5, 0], [0.3f, 1, 0.6f], FadeOut, 1,
            2.8f, new Original.Vector3(1.23f, 1.25f, 3.48f), Original.Vector3.Zero, new Original.Vector3(0, 0, 2.3f),
            delay, playTime, 2);
    }

    private static OriginalValues Snow(float delay = 0, float playTime = 0, int roadom = 3, float step = 0.05f)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_SNOW, 10, [2, 4, 1], [0.5f, 1.2f, 2], FadeOut,
            1.5f, 3, new Original.Vector3(0.5f, 1, 2), new Original.Vector3(1, 2, 0.5f),
            new Original.Vector3(0.5f, -1, 1), delay, playTime, roadom, step);
    }

    private static OriginalValues Fire(float playTime = 0, Original.Vector3? direction = null)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_FIRE, 8, [1, 1, 0.5f], [1, 0.4f], FadeOut, 1,
            2, direction ?? new Original.Vector3(1, 0, 2), new Original.Vector3(0.3f, 0.3f, 0.1f),
            new Original.Vector3(0, 0, 0.5f), 0, playTime, 2, 0.1f);
    }

    private static OriginalValues Ripple(float delay = 0.3f, float playTime = 3)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_RIPPLE, 5, [2, 2, 0], [0.5f, 1.5f, 3], FadeOut,
            1.8f, 15, new Original.Vector3(1.23f, 1.25f, 3.48f), Original.Vector3.Zero, Original.Vector3.Zero, delay,
            playTime, 2, 0.3f);
    }

    private static OriginalValues Shrink(float playTime = 0)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_SHRINK, 10, [6, 6, 6], [1, 0.5f, 0.2f], FadeOut, 1,
            8, new Original.Vector3(1.23f, 1.25f, 3.48f), Original.Vector3.Zero, new Original.Vector3(0, 0, 2), 0,
            playTime, 2, 0.05f);
    }

    private static OriginalValues Range2(Original.Vector3 direction, float life = 2, float playTime = 0)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_RANGE2, 4, [5, 5, 0], [0.9f, 2], FadeOut, life,
            20, direction, Original.Vector3.Zero, new Original.Vector3(0, 0, 8), 0, playTime, 3, 0.3f);
    }

    private static OriginalValues Wind(float playTime = 0)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_WIND, 12, [2, 2, 1], [0.6f, 1.2f, 0.4f], FadeOut,
            0.9f, 10, new Original.Vector3(3, 2.5f, 0.5f), Original.Vector3.Zero, new Original.Vector3(0, 0, 0.5f), 0,
            playTime, 5, 0.1f);
    }

    private static OriginalValues Round(float delay = 0, float playTime = 0, OriginalPath? path = null)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_ROUND, 6, [1.5f, 1.5f, 0], [0.5f, 1, 0.8f],
            FadeOut, 0.9f, 2.8f, new Original.Vector3(1.23f, 1.25f, 3.48f), Original.Vector3.Zero,
            new Original.Vector3(0, 0, 4), delay, playTime, 2, Path: path);
    }

    private static OriginalValues Dummy(float playTime = 0)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_DUMMY, 30, [0, 0, 0], [0.5f, 0.1f], FadeOut, 0.2f,
            2.8f, new Original.Vector3(0, 1, 0), new Original.Vector3(0.2f, 0.1f, 0.3f), Original.Vector3.Zero, 0,
            playTime, 4, 0.02f);
    }

    private static OriginalValues Arrow(float playTime = 0)
    {
        return Model(playTime: playTime) with { Type = OriginalParticleSystem.PARTTICLE_ARRAW };
    }

    private static OriginalValues Strip(float delay = 0, float playTime = 0)
    {
        return new OriginalValues(OriginalParticleSystem.PARTTICLE_STRIP, 1, [1, 2, 0.5f], [0.7f, 2], FadeOut, 0,
            2.8f, new Original.Vector3(1.23f, 1.25f, 3.48f), Original.Vector3.Zero, new Original.Vector3(0, 0, 1.5f),
            delay, playTime, 2);
    }

    private static float[] Every(float delta)
    {
        return Enumerable.Repeat(delta, StepCount).ToArray();
    }

    private static float[] Mixed()
    {
        float[] pattern = [1 / 30f, 1 / 144f, 1 / 60f, 0.05f, 1 / 240f];

        return Enumerable.Range(0, StepCount).Select(step => pattern[step % pattern.Length]).ToArray();
    }

    private static IEnumerable<FidelityCase> Cases()
    {
        yield return new FidelityCase("Blast with a play time", false, Every(1 / 60f)) { Values = Blast() };
        yield return new FidelityCase("Blast with a delay and a play time", false, Every(1 / 60f))
        {
            Values = Blast(delay: 0.1f, playTime: 1.5f)
        };
        yield return new FidelityCase("Blast with a delay and no play time", false, Every(1 / 60f))
        {
            Values = Blast(delay: 0.1f, playTime: 0)
        };
        yield return new FidelityCase("Blast that loops", true, Mixed()) { Values = Blast(roadom: 3) };
        yield return new FidelityCase("Blast that loops with a delay", true, Every(1 / 60f))
        {
            Values = Blast(delay: 0.2f)
        };
        yield return new FidelityCase("Blast with the full life", true, Every(1 / 144f)) { Values = Blast(roadom: 1) };
        yield return new FidelityCase("Blast with fractions of metres", false, Mixed())
        {
            Values = Blast(playTime: 0) with { Range = [0.5f, 1.25f, 2.75f], Velocity = 0.3f, Life = 2.5f }
        };
        yield return new FidelityCase("Blast with steps longer than its keys", true, Every(0.1f))
        {
            Values = Blast() with
            {
                Life = 0.2f,
                Sizes = [1, 2, 3, 4, 5],
                Colors = Enumerable.Repeat(FadeOut[1], 5).ToArray(),
            }
        };
        yield return new FidelityCase("Model with a delay and a play time", false, Every(1 / 60f))
        {
            Values = Model(delay: 0.17f, playTime: 1)
        };
        yield return new FidelityCase("Model that loops", true, Mixed()) { Values = Model(delay: 0.3f) };
        yield return new FidelityCase("Model with no play time that loops", true, Every(0.1f)) { Values = Model() };
        yield return new FidelityCase("Snow that loops", true, Mixed()) { Values = Snow() };
        yield return new FidelityCase("Snow with a play time", false, Every(1 / 60f)) { Values = Snow(playTime: 2) };
        yield return new FidelityCase("Snow with a delay and a play time", false, Every(1 / 60f))
        {
            Values = Snow(delay: 0.4f, playTime: 3)
        };
        yield return new FidelityCase("Snow with no spawn interval", true, Every(1 / 60f)) { Values = Snow(step: 0) };
        yield return new FidelityCase("Snow with the full speed and life", true, Mixed())
        {
            Values = Snow(roadom: 1)
        };
        yield return new FidelityCase("Snow with steps longer than its spawn interval", true, Every(0.1f))
        {
            Values = Snow(step: 0.03f)
        };
        yield return new FidelityCase("Snow with no acceleration", true, Mixed())
        {
            Values = Snow() with { Acceleration = Original.Vector3.Zero }
        };
        yield return new FidelityCase("Fire that loops", true, Mixed()) { Values = Fire() };
        yield return new FidelityCase("Fire with no acceleration", true, Mixed())
        {
            Values = Fire() with { Acceleration = Original.Vector3.Zero }
        };
        yield return new FidelityCase("Fire with a play time", false, Every(1 / 60f)) { Values = Fire(playTime: 1.2f) };
        yield return new FidelityCase("Fire with no direction", true, Every(1 / 60f))
        {
            Values = Fire(direction: Original.Vector3.Zero)
        };
        yield return new FidelityCase("Ripple with a delay and a play time", false, Every(1 / 60f))
        {
            Values = Ripple()
        };
        yield return new FidelityCase("Ripple that loops", true, Mixed()) { Values = Ripple(delay: 0) };
        yield return new FidelityCase("Shrink that loops", true, Mixed()) { Values = Shrink() };
        yield return new FidelityCase("Shrink with a play time", false, Every(1 / 60f)) { Values = Shrink(playTime: 2) };
        yield return new FidelityCase("Range2 that falls to the ground", false, Mixed())
        {
            Values = Range2(new Original.Vector3(1, 1, -5))
        };
        yield return new FidelityCase("Range2 that rises above the highest point", false, Every(1 / 30f))
        {
            Values = Range2(new Original.Vector3(0, 0.2f, 5), life: 3)
        };
        yield return new FidelityCase("Range2 with a play time", false, Every(1 / 60f))
        {
            Values = Range2(new Original.Vector3(0, 0, -5), playTime: 1)
        };
        yield return new FidelityCase("Strip with a delay and a play time", false, Every(1 / 60f))
        {
            Values = Strip(delay: 0.2f, playTime: 1.5f)
        };
        yield return new FidelityCase("Strip that loops", true, Mixed()) { Values = Strip() };
        yield return new FidelityCase("Wind that loops", true, Mixed()) { Values = Wind() };
        yield return new FidelityCase("Wind with a play time", false, Every(1 / 60f)) { Values = Wind(playTime: 1.5f) };
        yield return new FidelityCase("Round that loops", true, Mixed()) { Values = Round() };
        yield return new FidelityCase("Round with a delay and no play time", false, Every(1 / 60f))
        {
            Values = Round(delay: 0.5f)
        };
        yield return new FidelityCase("Round with a play time and steps longer than its keys", false, Every(0.4f))
        {
            Values = Round(playTime: 3)
        };
        yield return new FidelityCase("Round that turns the other way on a path", true, Mixed())
        {
            Values = Round(delay: 0.2f, path: Arc) with { Velocity = -1.3f }
        };
        yield return new FidelityCase("Dummy that loops", true, Mixed()) { Values = Dummy(), Dummies = ItemDummies };
        yield return new FidelityCase("Dummy with a play time", false, Every(1 / 60f))
        {
            Values = Dummy(playTime: 1), Dummies = ItemDummies
        };
        yield return new FidelityCase("Dummy with no item", true, Every(1 / 60f)) { Values = Dummy() };
        yield return new FidelityCase("Arrow that loops", true, Mixed()) { Values = Arrow() };
        yield return new FidelityCase("Arrow with a play time", false, Every(1 / 60f)) { Values = Arrow(playTime: 2) };
        yield return new FidelityCase("Fire on a path that loops", true, Mixed())
        {
            Values = Fire() with { Path = Arc }
        };
        yield return new FidelityCase("Fire that starts its hit effect at the end of its path", false, Mixed())
        {
            Values = Fire(playTime: 60) with { Path = Arc, HitEffect = "spark" }, Map = new SlopedGround()
        };
        yield return new FidelityCase("Fire that starts its hit effect on the sea", false, Every(1 / 60f))
        {
            Values = Fire() with { Path = Arc with { Velocity = 6 }, HitEffect = "spark", Offset = new(0.3f, 0.2f, 0) },
            Map = new SlopedGround()
        };
        yield return new FidelityCase("Model on a path with a delay", true, Mixed())
        {
            Values = Model(delay: 0.3f) with { Path = Arc }
        };
        yield return new FidelityCase("Snow on a path", true, Mixed()) { Values = Snow() with { Path = Arc } };
        yield return new FidelityCase("Range2 that starts its hit effect on the ground", false, Mixed())
        {
            Values = Range2(new Original.Vector3(1, 1, -5)) with { HitEffect = "splash" }, Map = new SlopedGround()
        };
        yield return new FidelityCase("Range2 that starts its hit effect above the highest point", false,
            Every(1 / 30f))
        {
            Values = Range2(new Original.Vector3(0, 0.2f, 5), life: 3) with { HitEffect = "splash" },
            Map = new SlopedGround()
        };
    }

    [TestCaseSource(nameof(Cases))]
    public void A_system_draws_the_particles_of_its_original_formula_at_every_step(FidelityCase testCase)
    {
        var values = testCase.Values;
        var emitter = new Original.Vector3(10, -4, 1.5f);
        var original = CreateOriginal(values);
        using var manager = new EffectManager(new LinearCongruentialRandom(Seed));

        original.m_pMap = testCase.Map;
        original._pItem = testCase.Dummies;
        original.MoveTo(emitter);
        original.Play(testCase.Loops ? 0 : 1);

        if (testCase.Loops)
        {
            original.SetLoop(true);
        }

        manager.Terrain = testCase.Map;

        var id = manager.Start(new ParticleEffectDefinition([CreateModuleSet(values)]),
            new Transform3D(Basis.Identity, ToClient(emitter)), testCase.Loops);

        if (testCase.Dummies is [var first, var second])
        {
            manager.SetSegment(id, new EmitterSegment(ToClient(second), ToClient(first)));
        }

        var isRemoved = false;
        var hits = new List<HitEffectEvent>();

        for (var step = 0; step < testCase.Deltas.Length; step++)
        {
            var delta = testCase.Deltas[step];

            original._pfDailTime = delta;
            original.FrameMove();

            // The original removes an effect before it draws, when no system of the effect plays.
            isRemoved |= !original.IsPlaying();

            var expected = !isRemoved && original.Render()
                ? InSlotOrder(original).Where(particle => particle.m_bLive)
                    .Select(particle => new DrawnParticle(ToClient(particle.m_vPos), particle.m_fSize,
                        ToColor(particle.m_SCurColor)))
                    .ToList()
                : [];

            manager.Step(delta);
            hits.AddRange(manager.Hits);

            AssertSame(Drawn(manager), expected, step);
            AssertSameHits(hits, original.SentHits, step);
        }
    }

    /// <summary>
    /// Because the axis swap mirrors the space, the ring of the module set places the slots in the other direction.
    /// </summary>
    private static IEnumerable<OriginalParticleSystem.CMPParticle> InSlotOrder(OriginalParticleSystem original)
    {
        var particles = original._vecParticle;

        return original._iType == OriginalParticleSystem.PARTTICLE_ROUND
            ? particles.Select((_, slot) => particles[(particles.Length - slot) % particles.Length])
            : particles;
    }

    private static void AssertSameHits(List<HitEffectEvent> actual, List<OriginalParticleSystem.SentHit> expected,
        int step)
    {
        Assert.That(actual.Select(hit => hit.Name), Is.EqualTo(expected.Select(hit => hit.Name)),
            $"hit effects at step {step}");

        for (var i = 0; i < expected.Count; i++)
        {
            Assert.That(actual[i].Point.DistanceTo(ToClient(expected[i].Point)), Is.LessThan(Tolerance),
                $"point of hit effect {i} at step {step}: {actual[i].Point} is not {ToClient(expected[i].Point)}");
        }
    }

    [Test]
    public void The_fire_and_range2_cases_start_hit_effects()
    {
        var hitCases = Cases().Where(testCase => testCase.Values.HitEffect != "").ToList();

        foreach (var testCase in hitCases)
        {
            var original = CreateOriginal(testCase.Values);

            original.m_pMap = testCase.Map;
            original.MoveTo(new Original.Vector3(10, -4, 1.5f));
            original.Play(1);

            foreach (var delta in testCase.Deltas)
            {
                original._pfDailTime = delta;
                original.FrameMove();
                original.Render();
            }

            Assert.That(original.SentHits, Is.Not.Empty, $"{testCase} starts no hit effect");
        }

        Assert.That(hitCases.Any(testCase => testCase.Values.Path != null), Is.True);
    }

    [TestCase(1, 2, 0)]
    [TestCase(-1, 2, 0.5f)]
    [TestCase(-3, -1, -2)]
    [TestCase(0.5f, -2, 4)]
    [TestCase(0, 0, -5)]
    [TestCase(0, 0, 3)]
    [TestCase(0, 0, 0)]
    public void A_particle_that_aligns_to_its_velocity_turns_as_the_original_shrink_and_range2_model_effect(
        float directionX, float directionY, float directionZ)
    {
        var direction = new Original.Vector3(directionX, directionY, directionZ);
        var turn = OriginalParticleSystem.DirectionTurn(direction);
        using var manager = new EffectManager(new LinearCongruentialRandom(Seed));

        manager.Start(new ParticleEffectDefinition([
            new ParticleSystemDefinition(Plane with { Billboard = false }, [new ParticleKey(1, Colors.White, Vector3.Zero)])
            {
                SpawnKind = SpawnKind.Continuous,
                OriginKind = OriginKind.BoxCenter,
                VelocityKind = VelocityKind.Direction,
                Speed = 2,
                Direction = ToClient(direction),
                MotionKind = MotionKind.Linear,
                AlignToVelocity = true,
                Life = 10,
            }
        ]), Transform3D.Identity, loops: true);
        manager.Step(0.1f);

        var basis = BatchInstances.TransformAt(manager.Batches.Single(), 0).Basis;

        // The mesh axes change as the vertices do: the original Z axis is the client Y axis.
        AssertNear(basis.X, ToClient(new Original.Vector3(turn.M11, turn.M12, turn.M13)), "X");
        AssertNear(basis.Y, ToClient(new Original.Vector3(turn.M31, turn.M32, turn.M33)), "Y");
        AssertNear(basis.Z, ToClient(new Original.Vector3(turn.M21, turn.M22, turn.M23)), "Z");
    }

    private static void AssertNear(Vector3 actual, Vector3 expected, string axis)
    {
        Assert.That(actual.DistanceTo(expected), Is.LessThan(Tolerance), $"{axis} axis {actual} is not {expected}");
    }

    private static OriginalParticleSystem CreateOriginal(OriginalValues values)
    {
        return new OriginalParticleSystem(new LinearCongruentialRandom(Seed))
        {
            _iType = values.Type,
            _iParNum = values.Count,
            _vecParticle = Enumerable.Range(0, values.Count)
                .Select(_ => new OriginalParticleSystem.CMPParticle())
                .ToArray(),
            _fRange = values.Range,
            _wFrameCount = (ushort)values.Sizes.Length,
            _vecFrameSize = values.Sizes,
            _vecFrameColor = values.Colors,
            _fLife = values.Life,
            _fVecl = values.Velocity,
            _vDir = values.Direction,
            _vAccel = values.Acceleration,
            _vOffset = values.Offset,
            _fDelayTime = values.Delay,
            _fPlayTime = values.PlayTime,
            _iRoadom = values.Roadom,
            _fStep = values.Step,
            _pcPath = values.Path is { } path ? new OriginalParticleSystem.CEffPath(path.Points, path.Velocity) : null,
            m_strHitEff = values.HitEffect,
        };
    }

    // This conversion is the same as in the converter. It uses the client axes. It puts the negative Y speed of the
    // original into the sign of the factor of that axis.
    private static ParticleSystemDefinition CreateModuleSet(OriginalValues values)
    {
        var overLife = values.Sizes
            .Select((size, key) => new ParticleKey(size, ToColor(values.Colors[key]), Vector3.Zero))
            .ToArray();
        var system = new ParticleSystemDefinition(Plane, overLife)
        {
            ParticleCount = values.Count,
            Offset = ToClient(values.Offset),
            Delay = values.Delay,
            PlayTime = values.PlayTime,
            Life = values.Life,
            HitEffect = values.HitEffect == "" ? null : values.HitEffect,
            PathPoints = values.Path?.Points.Select(ToClient).ToArray() ?? [],
            PathSpeed = values.Path?.Velocity ?? 0,
        };

        var boxSize = ToClient(new Original.Vector3(values.Range[0], values.Range[1], values.Range[2]));
        var continuous = system with
        {
            SpawnKind = SpawnKind.Continuous,
            SpawnInterval = values.Step,
            OriginKind = OriginKind.Box,
            BoxSize = boxSize,
            MotionKind = MotionKind.Linear,
            RangeDivisor = values.Roadom,
        };

        switch (values.Type)
        {
            case OriginalParticleSystem.PARTTICLE_MODEL:
            case OriginalParticleSystem.PARTTICLE_ARRAW:
                return system with
                {
                    SpawnKind = SpawnKind.Single,
                    OriginKind = OriginKind.BoxCenter,
                    MotionKind = MotionKind.None,
                };
            case OriginalParticleSystem.PARTTICLE_STRIP:
                return system with
                {
                    OverLife = overLife[..1],
                    Offset = ToClient(values.Offset) - (boxSize / 2),
                    SpawnKind = SpawnKind.Single,
                    OriginKind = OriginKind.BoxCenter,
                    MotionKind = MotionKind.None,
                    Life = 0,
                };
            case OriginalParticleSystem.PARTTICLE_SNOW:
                return continuous with
                {
                    VelocityKind = VelocityKind.RandomRange,
                    Speed = values.Velocity,
                    Direction = ToClient(values.Direction),
                    RandomSigns = true,
                    VelocityRangeDivisor = values.Roadom,
                    Jitter = ToClient(values.Acceleration),
                    StopBehavior = StopBehavior.StopEmitting,
                };
            case OriginalParticleSystem.PARTTICLE_FIRE:
                return continuous with
                {
                    VelocityKind = VelocityKind.Direction,
                    Speed = values.Velocity,
                    Direction = ToClient(values.Direction),
                    Jitter = ToClient(values.Acceleration),
                    StopBehavior = StopBehavior.StopEmitting,
                    EndKind = values.HitEffect != "" ? EndKind.PathEnd : null,
                };
            case OriginalParticleSystem.PARTTICLE_WIND:
                var spiral = new Vector3(0, ToClient(values.Direction).Y, ToClient(values.Direction).Z);

                return continuous with
                {
                    VelocityKind = VelocityKind.Direction,
                    Speed = spiral.Length(),
                    Direction = spiral,
                    MotionKind = MotionKind.Spiral,
                    OrbitSpeed = -values.Velocity,
                    RangeDivisor = 1,
                };
            case OriginalParticleSystem.PARTTICLE_ROUND:
                return system with
                {
                    SpawnKind = SpawnKind.OneShot,
                    OriginKind = OriginKind.Ring,
                    RingRadius = values.Range[1],
                    MotionKind = MotionKind.Orbit,
                    OrbitSpeed = -values.Velocity,
                    LifeLoops = true,
                };
            case OriginalParticleSystem.PARTTICLE_DUMMY:
                return continuous with
                {
                    OriginKind = OriginKind.Segment,
                    VelocityKind = VelocityKind.Direction,
                    Speed = values.Velocity,
                    Direction = ToClient(values.Direction),
                    Jitter = ToClient(values.Acceleration),
                };
            case OriginalParticleSystem.PARTTICLE_RIPPLE:
                return continuous with { SpawnAtStart = true };
            case OriginalParticleSystem.PARTTICLE_SHRINK:
                return continuous with
                {
                    VelocityKind = VelocityKind.TowardCenter,
                    Speed = values.Velocity,
                    EndKind = EndKind.CenterDistance,
                    EndDistance = 0.5f,
                    StopBehavior = StopBehavior.StopEmitting,
                };
            case OriginalParticleSystem.PARTTICLE_RANGE2:
                return continuous with
                {
                    OverLife = [overLife[0] with { Color = Colors.White, Angle = Vector3.Zero }],
                    SpawnDuration = values.Life,
                    OriginKind = OriginKind.BoxTop,
                    VelocityKind = VelocityKind.Direction,
                    Speed = values.Velocity,
                    Direction = ToClient(values.Direction),
                    EndKind = EndKind.GroundContact,
                    Life = 0,
                };
        }

        return system with
        {
            SpawnKind = SpawnKind.Burst,
            OriginKind = OriginKind.Box,
            BoxSize = ToClient(new Original.Vector3(values.Range[0], values.Range[1], values.Range[2])),
            VelocityKind = VelocityKind.RandomBox,
            Speed = values.Velocity,
            Direction = new Vector3(values.Direction.X, values.Direction.Z, -values.Direction.Y),
            RandomSigns = true,
            MotionKind = MotionKind.Ballistic,
            Acceleration = ToClient(values.Acceleration),
            RangeDivisor = values.Roadom,
        };
    }

    private static List<DrawnParticle> Drawn(EffectManager manager)
    {
        var drawn = new List<DrawnParticle>();

        foreach (var batch in manager.Batches)
        {
            for (var i = 0; i < batch.Count; i++)
            {
                var transform = BatchInstances.TransformAt(batch, i);

                drawn.Add(new DrawnParticle(transform.Origin, transform.Basis.X.Length(),
                    BatchInstances.ColorAt(batch, i)));
            }
        }

        return drawn;
    }

    private static void AssertSame(List<DrawnParticle> actual, List<DrawnParticle> expected, int step)
    {
        Assert.That(actual, Has.Count.EqualTo(expected.Count), $"particles drawn at step {step}");

        for (var i = 0; i < expected.Count; i++)
        {
            Assert.That(actual[i].Position.DistanceTo(expected[i].Position), Is.LessThan(Tolerance),
                $"position of particle {i} at step {step}: {actual[i].Position} is not {expected[i].Position}");
            Assert.That(actual[i].Size, Is.EqualTo(expected[i].Size).Within(Tolerance),
                $"size of particle {i} at step {step}");
            Assert.That(ToVector4(actual[i].Color).DistanceTo(ToVector4(expected[i].Color)), Is.LessThan(Tolerance),
                $"color of particle {i} at step {step}: {actual[i].Color} is not {expected[i].Color}");
        }
    }

    private static Vector3 ToClient(Original.Vector3 vector)
    {
        return new Vector3(vector.X, vector.Z, vector.Y);
    }

    private static Color ToColor(Original.Vector4 color)
    {
        return new Color(color.X, color.Y, color.Z, color.W);
    }

    private static Vector4 ToVector4(Color color)
    {
        return new Vector4(color.R, color.G, color.B, color.A);
    }
}
