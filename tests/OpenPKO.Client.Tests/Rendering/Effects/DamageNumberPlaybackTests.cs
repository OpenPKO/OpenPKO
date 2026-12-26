using System.Linq;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Rendering.Effects;
using static OpenPKO.Client.Tests.Rendering.Effects.BatchInstances;

namespace OpenPKO.Client.Tests.Rendering.Effects;

public class DamageNumberPlaybackTests
{
    private const string Texture = "textures/effect/subblood.png";

    private const float Step = 1f / 60;

    private const float Tolerance = 1e-4f;

    private EffectManager _manager;

    [SetUp]
    public void CreateManager()
    {
        _manager = new EffectManager();
    }

    [TearDown]
    public void DisposeManager()
    {
        _manager.Dispose();
    }

    private EffectBatch NumberBatch()
    {
        return _manager.Batches.Single(batch => batch.Key.Texture == Texture);
    }

    [Test]
    public void A_number_draws_one_billboard_quad_for_each_digit_with_its_part_of_the_texture()
    {
        _manager.StartDamageNumber(Texture, 305, new Vector3(10, 0, 0), delay: 0);
        _manager.Step(Step);

        var batch = NumberBatch();

        Assert.That(batch.Key.Billboard, Is.True);
        Assert.That(batch.Key.DepthTest, Is.False);
        Assert.That(batch.Count, Is.EqualTo(3));
        Assert.That(Enumerable.Range(0, 3).Select(index => CustomAt(batch, index)), Is.EqualTo(new[]
        {
            new Vector4(3 / 12f, 0, 1 / 12f, 1), new Vector4(0, 0, 1 / 12f, 1), new Vector4(5 / 12f, 0, 1 / 12f, 1),
        }));

        var first = TransformAt(batch, 0);
        var second = TransformAt(batch, 1);

        Assert.That(first.Origin.Y, Is.EqualTo(6).Within(Tolerance));
        Assert.That(first.Basis.Z.Length() / first.Basis.X.Length(), Is.EqualTo(1.4f).Within(Tolerance));
        Assert.That(first.Origin.DistanceTo(second.Origin), Is.EqualTo(first.Basis.X.Length()).Within(Tolerance));
    }

    [Test]
    public void A_miss_draws_one_quad_of_the_whole_texture_twice_as_wide_as_high()
    {
        _manager.StartDamageNumber(Texture, amount: null, Vector3.Zero, delay: 0);
        _manager.Step(Step);

        var miss = TransformAt(NumberBatch(), 0);

        Assert.That(NumberBatch().Count, Is.EqualTo(1));
        Assert.That(CustomAt(NumberBatch(), 0), Is.EqualTo(new Vector4(0, 0, 1, 1)));
        Assert.That(miss.Basis.X.Length() / miss.Basis.Z.Length(), Is.EqualTo(2).Within(Tolerance));
    }

    [Test]
    public void A_number_starts_after_its_delay_and_ends_after_its_frames()
    {
        _manager.StartDamageNumber(Texture, 7, Vector3.Zero, delay: 0.1f);
        _manager.Step(0.05f);

        Assert.That(NumberBatch().Count, Is.Zero);

        _manager.Step(0.06f);

        Assert.That(NumberBatch().Count, Is.EqualTo(1));

        for (var time = 0f; time < 1.4f; time += Step)
        {
            _manager.Step(Step);
        }

        Assert.That(_manager.EffectCount, Is.Zero);
    }
}
