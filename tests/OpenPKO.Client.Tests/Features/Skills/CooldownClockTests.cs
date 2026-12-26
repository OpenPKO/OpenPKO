using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Tests.Features.Skills;

public class CooldownClockTests
{
    private const int FrostShield = 65;

    private const int Heal = 97;

    private static readonly DateTime Start = new(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void A_started_clock_runs_for_its_length_and_its_part_left_goes_down()
    {
        var clock = new CooldownClock();

        clock.Start(FrostShield, 10f, Start);

        Assert.That(clock.IsRunning(FrostShield, At(2.5)), Is.True);
        Assert.That(clock.MeasureLeft(FrostShield, At(2.5)), Is.EqualTo(0.75f).Within(0.0001f));
        Assert.That(clock.IsRunning(FrostShield, At(9.9)), Is.True);
        Assert.That(clock.IsRunning(FrostShield, At(10)), Is.False);
        Assert.That(clock.MeasureLeft(FrostShield, At(10)), Is.Zero);
    }

    [TestCase(0f)]
    [TestCase(-1f)]
    public void A_skill_with_no_cooldown_gets_no_clock(float length)
    {
        var clock = new CooldownClock();

        clock.Start(FrostShield, length, Start);

        Assert.That(clock.IsRunning(FrostShield, Start), Is.False);
        Assert.That(clock.MeasureLeft(FrostShield, Start), Is.Zero);
    }

    [Test]
    public void A_skill_that_was_never_cast_has_no_clock()
    {
        var clock = new CooldownClock();

        Assert.That(clock.IsRunning(FrostShield, Start), Is.False);
        Assert.That(clock.MeasureLeft(FrostShield, Start), Is.Zero);
        Assert.That(clock.TakeNoticeSeconds(FrostShield, Start), Is.Null);
    }

    [Test]
    public void A_stop_takes_the_clock_away_at_once()
    {
        var clock = new CooldownClock();
        clock.Start(FrostShield, 10f, Start);

        clock.Stop(FrostShield);

        Assert.That(clock.IsRunning(FrostShield, At(1)), Is.False);
        Assert.That(clock.MeasureLeft(FrostShield, At(1)), Is.Zero);
    }

    [Test]
    public void A_fight_end_with_off_stops_the_clock()
    {
        var clock = new CooldownClock();
        clock.Start(FrostShield, 10f, Start);

        clock.FollowFight(FrostShield, FightStates.Off);

        Assert.That(clock.IsRunning(FrostShield, At(1)), Is.False);
    }

    [TestCase(FightStates.None)]
    [TestCase(FightStates.Stop)]
    [TestCase(FightStates.NoTarget)]
    [TestCase(FightStates.TargetOut)]
    [TestCase(FightStates.TargetImmune)]
    [TestCase(FightStates.NoExpend)]
    public void A_fight_end_that_the_server_counts_as_a_cast_keeps_the_clock(FightStates fightState)
    {
        var clock = new CooldownClock();
        clock.Start(FrostShield, 10f, Start);

        clock.FollowFight(FrostShield, fightState);

        Assert.That(clock.IsRunning(FrostShield, At(1)), Is.True);
    }

    [Test]
    public void Each_skill_id_has_its_own_clock()
    {
        var clock = new CooldownClock();
        clock.Start(FrostShield, 10f, Start);
        clock.Start(Heal, 4f, At(1));

        clock.Stop(Heal);

        Assert.That(clock.IsRunning(FrostShield, At(2)), Is.True);
        Assert.That(clock.IsRunning(Heal, At(2)), Is.False);
    }

    [Test]
    public void A_new_cast_of_the_same_skill_starts_its_clock_again()
    {
        var clock = new CooldownClock();
        clock.Start(FrostShield, 10f, Start);

        clock.Start(FrostShield, 4f, At(8));

        Assert.That(clock.MeasureLeft(FrostShield, At(9)), Is.EqualTo(0.75f).Within(0.0001f));
    }

    [Test]
    public void A_clear_takes_all_clocks_away()
    {
        var clock = new CooldownClock();
        clock.Start(FrostShield, 10f, Start);
        clock.Start(Heal, 4f, Start);

        clock.Clear();

        Assert.That(clock.IsRunning(FrostShield, At(1)), Is.False);
        Assert.That(clock.IsRunning(Heal, At(1)), Is.False);
    }

    [Test]
    public void The_notice_gives_each_number_of_whole_seconds_left_one_time_and_nothing_below_one_second()
    {
        var clock = new CooldownClock();
        clock.Start(FrostShield, 5f, Start);

        Assert.That(clock.TakeNoticeSeconds(FrostShield, At(0.2)), Is.EqualTo(4));
        Assert.That(clock.TakeNoticeSeconds(FrostShield, At(0.9)), Is.Null);
        Assert.That(clock.TakeNoticeSeconds(FrostShield, At(1.1)), Is.EqualTo(3));
        Assert.That(clock.TakeNoticeSeconds(FrostShield, At(3.5)), Is.EqualTo(1));
        Assert.That(clock.TakeNoticeSeconds(FrostShield, At(4.5)), Is.Null);
        Assert.That(clock.TakeNoticeSeconds(FrostShield, At(5)), Is.Null);
    }

    [Test]
    public void A_new_cast_shows_the_seconds_of_the_new_clock_again()
    {
        var clock = new CooldownClock();
        clock.Start(FrostShield, 5f, Start);
        clock.TakeNoticeSeconds(FrostShield, At(0.2));

        clock.Start(FrostShield, 5f, At(6));

        Assert.That(clock.TakeNoticeSeconds(FrostShield, At(6.2)), Is.EqualTo(4));
    }

    [Test]
    public void The_check_refuses_a_skill_in_cooldown_with_the_seconds_left_one_time_and_passes_after_it()
    {
        var clock = new CooldownClock();
        var skill = new SkillEntry { Id = FrostShield, Name = "Frost Shield" };
        clock.Start(FrostShield, 5f, Start);

        var first = clock.Check(skill, At(1.5));
        var second = clock.Check(skill, At(1.6));

        Assert.That(first?.Text?.Key, Is.EqualTo("skill-check.not-ready"));
        Assert.That(first?.Text?.Arguments,
            Is.EquivalentTo(new Dictionary<string, object> { ["name"] = "Frost Shield", ["seconds"] = 3 }));
        Assert.That(second, Is.EqualTo(new CastFailure(null)));
        Assert.That(clock.Check(skill, At(5)), Is.Null);
    }

    [Test]
    public void The_skill_bag_keeps_its_clocks_after_a_map_entry_and_a_level_change_and_clears_them_at_its_clear()
    {
        var bag = new SkillBag();
        bag.CooldownClock.Start(FrostShield, 10f, Start);

        bag.Change(Sync(SkillBagSyncType.Initial, Skill(FrostShield, 1)));
        bag.Change(Sync(SkillBagSyncType.Modify, Skill(FrostShield, 2)));

        Assert.That(bag.CooldownClock.IsRunning(FrostShield, At(1)), Is.True);

        bag.Clear();

        Assert.That(bag.CooldownClock.IsRunning(FrostShield, At(1)), Is.False);
    }

    private static DateTime At(double seconds)
    {
        return Start.AddSeconds(seconds);
    }

    private static SkillBagChangedEvent Sync(SkillBagSyncType syncType, params BagSkill[] skills)
    {
        return new SkillBagChangedEvent(1, syncType, 25, skills);
    }

    private static BagSkill Skill(int id, int level)
    {
        return new BagSkill(id, true, level, 10, 0, 0, 10f, CastArea.None);
    }
}
