using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Combat;

namespace OpenPKO.Client.Tests.Features.Combat;

public class AttackRangeTests
{
    private const float Range = 1.8f;

    private static readonly Vector2 Start = new(0f, 0f);

    [Test]
    public void A_target_in_range_at_the_start_gives_no_walk()
    {
        var path = AttackRange.CutPath([Start, new Vector2(1.5f, 0f)], new Vector2(1.5f, 0f), Range);

        Assert.That(path, Is.EqualTo(new[] { Start }));
    }

    [Test]
    public void The_walk_stops_at_the_first_step_in_range()
    {
        var path = AttackRange.CutPath([Start, new Vector2(10f, 0f)], new Vector2(10f, 0f), Range);

        Assert.That(path, Is.EqualTo(new[] { Start, new Vector2(9f, 0f) }));
    }

    [Test]
    public void A_step_that_ends_on_the_range_edge_is_not_in_range()
    {
        var path = AttackRange.CutPath([Start, new Vector2(10f, 0f)], new Vector2(10f, 0f), 2.5f);

        Assert.That(path, Is.EqualTo(new[] { Start, new Vector2(9f, 0f) }));
    }

    [Test]
    public void A_corner_of_the_path_starts_a_new_step()
    {
        var path = AttackRange.CutPath([Start, new Vector2(1f, 0f), new Vector2(1f, 10f)], new Vector2(1f, 10f),
            Range);

        Assert.That(path, Is.EqualTo(new[] { Start, new Vector2(1f, 0f), new Vector2(1f, 9f) }));
    }

    [Test]
    public void A_corner_in_range_ends_the_walk()
    {
        var path = AttackRange.CutPath([Start, new Vector2(2f, 0f), new Vector2(2f, 10f)], new Vector2(3f, 0f),
            1.2f);

        Assert.That(path, Is.EqualTo(new[] { Start, new Vector2(2f, 0f) }));
    }

    [Test]
    public void The_attack_range_on_a_character_adds_both_radii_to_the_skill_distance()
    {
        Assert.That(AttackRange.Measure(0.5f, 8f, 0.75f), Is.EqualTo(9.25f));
    }

    [Test]
    public void The_attack_range_on_a_ground_point_adds_only_the_caster_radius_to_the_skill_distance()
    {
        Assert.That(AttackRange.Measure(0.5f, 6f), Is.EqualTo(6.5f));
    }

    [Test]
    public void The_walk_to_a_ground_point_stops_at_the_first_step_in_its_attack_range()
    {
        var groundPoint = new Vector2(12f, 0f);
        var path = AttackRange.CutPath([Start, new Vector2(4f, 0f), groundPoint], groundPoint,
            AttackRange.Measure(0.5f, 6f));

        Assert.That(path, Is.EqualTo(new[] { Start, new Vector2(4f, 0f), new Vector2(7f, 0f) }));
    }

    [Test]
    public void A_target_out_of_range_of_the_path_end_gives_the_full_path()
    {
        var path = AttackRange.CutPath([Start, new Vector2(4f, 0f)], new Vector2(10f, 0f), Range);

        Assert.That(path, Is.EqualTo(new[] { Start, new Vector2(4f, 0f) }));
    }
}
