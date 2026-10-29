using Godot;
using NUnit.Framework;
using Top.Client.Features.Combat;

namespace Top.Client.Tests.Features.Combat;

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
    public void A_target_out_of_range_of_the_path_end_gives_the_full_path()
    {
        var path = AttackRange.CutPath([Start, new Vector2(4f, 0f)], new Vector2(10f, 0f), Range);

        Assert.That(path, Is.EqualTo(new[] { Start, new Vector2(4f, 0f) }));
    }
}
