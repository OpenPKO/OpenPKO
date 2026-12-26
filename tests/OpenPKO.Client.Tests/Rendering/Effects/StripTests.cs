using System.Collections.Generic;
using System.Linq;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Contracts.Tables.Effects;

namespace OpenPKO.Client.Tests.Rendering.Effects;

public class StripTests
{
    private const float Tolerance = 1e-4f;

    private const uint StartDummy = 3;

    private const uint EndDummy = 6;

    private const float Interval = 0.05f;

    private const float Life = 0.5f;

    private static readonly DrawKey Trail = new DrawKey(DrawKey.StripMesh, "textures/effect/swordlight02.png",
        BlendClass.Additive, Billboard: false, BaseMaterial3D.TextureFilterEnum.Linear);

    private static readonly Color Orange = new Color(1, 0.5f, 0);

    private static readonly Vector3 Up = new Vector3(0, 1, 0);

    private EffectManager _manager;

    private FakeWeapon _weapon;

    [SetUp]
    public void CreateManager()
    {
        _manager = new EffectManager();
        _weapon = new FakeWeapon();
        _weapon.Move(Vector3.Zero);
    }

    [TearDown]
    public void DisposeManager()
    {
        _manager.Dispose();
    }

    private class FakeWeapon : IFollowedItem
    {
        public readonly Dictionary<uint, Transform3D> Dummies = [];

        public void Move(Vector3 handle)
        {
            Dummies[StartDummy] = new Transform3D(Basis.Identity, handle);
            Dummies[EndDummy] = new Transform3D(Basis.Identity, handle + Up);
        }

        public Transform3D GetBodyTransform()
        {
            return Transform3D.Identity;
        }

        public Transform3D? GetDummyTransform(uint dummyId)
        {
            return Dummies.TryGetValue(dummyId, out var dummy) ? dummy : null;
        }
    }

    private static ParticleEffectDefinition Swinging(int maxSamples = 50)
    {
        return new ParticleEffectDefinition([],
            [new StripDefinition(Trail, StartDummy, EndDummy, maxSamples, Interval, Life, Orange)]);
    }

    private void Start(int maxSamples = 50, bool loops = false, FollowMode follow = FollowMode.None,
        bool stripsLoop = false)
    {
        _manager.Start(Swinging(maxSamples), _weapon, follow, 0, loops, stripsLoop: stripsLoop);
    }

    private StripSample[] Samples()
    {
        return _manager.Strips.Single().Samples.ToArray();
    }

    private static void AssertNear(Vector3 actual, Vector3 expected)
    {
        Assert.That(actual.DistanceTo(expected), Is.LessThan(Tolerance), $"{actual} is not {expected}");
    }

    [TestCase(FollowMode.None)]
    [TestCase(FollowMode.Bind)]
    public void A_strip_takes_a_sample_pair_from_its_two_dummies_at_the_start_and_one_after_each_interval(
        FollowMode follow)
    {
        Start(follow: follow);
        _manager.Step(0.01f);

        Assert.That(_manager.Strips, Is.Empty, "a strip of one sample draws nothing");

        _weapon.Move(new Vector3(1, 0, 0));
        _manager.Step(0.03f);

        Assert.That(_manager.Strips, Is.Empty, "the interval has not passed");

        _manager.Step(0.03f);

        var samples = Samples();

        Assert.That(samples, Has.Length.EqualTo(2));
        AssertNear(samples[0].Start, Vector3.Zero);
        AssertNear(samples[0].End, Up);
        AssertNear(samples[1].Start, new Vector3(1, 0, 0));
        AssertNear(samples[1].End, new Vector3(1, 0, 0) + Up);
        Assert.That(_manager.Strips.Single().Definition.Key, Is.EqualTo(Trail));
    }

    [Test]
    public void The_time_past_the_interval_counts_toward_the_next_sample()
    {
        Start();
        _manager.Step(0.01f);
        _manager.Step(0.08f);
        _manager.Step(0.03f);

        Assert.That(Samples(), Has.Length.EqualTo(3));
    }

    [Test]
    public void Sample_positions_change_from_global_space_to_the_effect_space()
    {
        _manager.GlobalToLocal = new Transform3D(Basis.Identity, new Vector3(-100, 0, 0));

        Start();
        _manager.Step(0.1f);
        _manager.Step(0.1f);

        AssertNear(Samples()[0].Start, new Vector3(-100, 0, 0));
    }

    [Test]
    public void The_alpha_of_a_sample_falls_from_one_to_zero_over_the_life_and_its_color_stays()
    {
        Start();

        for (var i = 0; i < 3; i++)
        {
            _manager.Step(0.1f);
        }

        var samples = Samples();

        Assert.That(samples.Select(sample => sample.Color.A),
            Is.EqualTo(new[] { 0.8f, 0.8f, 1f }).Within(Tolerance),
            "a sample does not age while it is the only sample");
        Assert.That(samples[0].Color with { A = 1 }, Is.EqualTo(Orange));

        for (var i = 0; i < 4; i++)
        {
            _manager.Step(0.1f);
        }

        Assert.That(Samples()[0].Color.A, Is.EqualTo(0).Within(Tolerance));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void A_strip_at_its_maximum_samples_stops_at_its_next_sample_also_when_the_effect_loops(bool loops)
    {
        Start(maxSamples: 3, loops);

        for (var i = 0; i < 3; i++)
        {
            _manager.Step(0.1f);
        }

        Assert.That(Samples(), Has.Length.EqualTo(3));

        _manager.Step(0.1f);

        Assert.That(_manager.Strips, Is.Empty);
    }

    [TestCase(50, 1000)]
    [TestCase(3, 953)]
    public void A_looped_strip_takes_50_more_samples_each_time_until_its_maximum_passes_1000(int maxSamples,
        int lastCount)
    {
        Start(maxSamples, stripsLoop: true);

        for (var i = 0; i < lastCount; i++)
        {
            _manager.Step(0.1f);
        }

        Assert.That(Samples(), Has.Length.EqualTo(lastCount));

        _manager.Step(0.1f);

        Assert.That(_manager.Strips, Is.Empty);
    }

    [Test]
    public void A_strip_of_an_effect_that_follows_no_object_does_not_play()
    {
        _manager.Start(Swinging(), Transform3D.Identity, loops: false);
        _manager.Step(0.1f);
        _manager.Step(0.1f);

        Assert.That(_manager.Strips, Is.Empty);
    }

    [Test]
    public void A_strip_on_an_object_without_its_dummies_does_not_play()
    {
        _weapon.Dummies.Remove(EndDummy);

        Start();
        _manager.Step(0.1f);
        _weapon.Move(Vector3.Zero);
        _manager.Step(0.1f);

        Assert.That(_manager.Strips, Is.Empty);
    }
}
