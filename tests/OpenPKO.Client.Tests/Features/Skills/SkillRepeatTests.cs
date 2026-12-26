using NUnit.Framework;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Tests.Features.Skills;

public class SkillRepeatTests
{
    private const double Interval = 0.5;

    private const double StartTime = 10;

    [TestCase(false, 8f, true)]
    [TestCase(true, 8f, false)]
    [TestCase(false, 0f, false)]
    public void Only_a_skill_that_does_not_loop_and_has_a_distance_repeats(bool loops, float distance, bool repeats)
    {
        var repeat = new SkillRepeat();

        repeat.Start(Skill(loops, distance), Interval, StartTime);

        Assert.That(repeat.Skill != null, Is.EqualTo(repeats));
        Assert.That(repeat.TakeTurn(StartTime + Interval, () => true), Is.EqualTo(repeats));
    }

    [Test]
    public void Each_turn_comes_one_interval_after_the_last()
    {
        var repeat = Started();

        Assert.That(repeat.TakeTurn(StartTime + 0.4, () => true), Is.False);
        Assert.That(repeat.TakeTurn(StartTime + 0.5, () => true), Is.True);
        Assert.That(repeat.TakeTurn(StartTime + 0.9, () => true), Is.False);
        Assert.That(repeat.TakeTurn(StartTime + 1.0, () => true), Is.True);
    }

    [Test]
    public void A_turn_waits_for_the_ready_time_of_the_last_cast()
    {
        var repeat = Started();

        repeat.Delay(StartTime + 2);

        Assert.That(repeat.TakeTurn(StartTime + 1.9, () => true), Is.False);
        Assert.That(repeat.TakeTurn(StartTime + 2, () => true), Is.True);
    }

    [Test]
    public void The_checks_run_only_at_a_turn()
    {
        var repeat = Started();
        var checks = 0;

        bool Check()
        {
            checks++;

            return true;
        }

        repeat.TakeTurn(StartTime + 0.1, Check);
        repeat.TakeTurn(StartTime + Interval, Check);

        Assert.That(checks, Is.EqualTo(1));
    }

    [Test]
    public void A_turn_with_a_failed_check_stops_the_repeat()
    {
        var repeat = Started();

        Assert.That(repeat.TakeTurn(StartTime + Interval, () => false), Is.False);
        Assert.That(repeat.Skill, Is.Null);
        Assert.That(repeat.TakeTurn(StartTime + 10, () => true), Is.False);
    }

    [Test]
    public void A_stop_ends_the_repeat()
    {
        var repeat = Started();

        repeat.Stop();

        Assert.That(repeat.Skill, Is.Null);
        Assert.That(repeat.TakeTurn(StartTime + 10, () => true), Is.False);
    }

    [Test]
    public void A_new_start_replaces_the_skill_and_starts_the_interval_again()
    {
        var repeat = Started();
        var second = Skill(loops: false, 6f);

        repeat.Start(second, Interval, StartTime + 0.3);

        Assert.That(repeat.Skill, Is.SameAs(second));
        Assert.That(repeat.TakeTurn(StartTime + 0.5, () => true), Is.False);
        Assert.That(repeat.TakeTurn(StartTime + 0.8, () => true), Is.True);
    }

    private static SkillRepeat Started()
    {
        var repeat = new SkillRepeat();

        repeat.Start(Skill(loops: false, 8f), Interval, StartTime);

        return repeat;
    }

    private static SkillEntry Skill(bool loops, float distance)
    {
        return new SkillEntry
        {
            Id = 222, Name = "Break Armor",
            Target = new SkillTarget { Type = SkillTargetType.Enemy, Distance = distance },
            Cast = new SkillCast { Repeats = loops },
        };
    }
}
