using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.World;

namespace OpenPKO.Client.Tests.Features.World;

public class BoundsPickerTests
{
    private const int MonsterPriority = 10;

    private const int NpcPriority = 2;

    private const float RayLength = 100f;

    private static readonly PickRay Ray = new(Vector3.Zero, Vector3.Back);

    [Test]
    public void A_higher_priority_wins_over_a_nearer_candidate()
    {
        var npc = new Candidate(5f, NpcPriority);
        var monster = new Candidate(10f, MonsterPriority);

        Assert.That(Pick(npc, monster), Is.SameAs(monster));
    }

    [Test]
    public void The_nearest_candidate_wins_at_the_same_priority()
    {
        var near = new Candidate(5f, MonsterPriority);
        var far = new Candidate(10f, MonsterPriority);

        Assert.That(Pick(far, near), Is.SameAs(near));
    }

    [Test]
    public void A_candidate_off_the_ray_is_not_picked()
    {
        var off = new Candidate(5f, MonsterPriority) { Offset = 3f };
        var npc = new Candidate(10f, NpcPriority);

        Assert.That(Pick(off, npc), Is.SameAs(npc));
    }

    [Test]
    public void With_no_priority_the_nearest_candidate_wins()
    {
        var npc = new Candidate(5f, NpcPriority);
        var monster = new Candidate(10f, MonsterPriority);

        Assert.That(BoundsPicker.PickNearest(Ray, RayLength, [npc, monster], MeasureBounds), Is.SameAs(npc));
    }

    private static Candidate? Pick(params Candidate[] candidates)
    {
        return BoundsPicker.PickNearest(Ray, RayLength, candidates, MeasureBounds, candidate => candidate.Priority);
    }

    private static Aabb? MeasureBounds(Candidate candidate)
    {
        return new Aabb(new Vector3(candidate.Offset - 0.5f, -0.5f, candidate.Distance - 0.5f), Vector3.One);
    }

    private class Candidate(float distance, int priority)
    {
        public float Distance { get; } = distance;

        public int Priority { get; } = priority;

        public float Offset { get; init; }
    }
}
