using System;
using NUnit.Framework;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Tests.Tools.Debug.ServerPaths;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Tests.Features.Combat;

public class HitQueueTests
{
    private const uint AttackerId = 1;

    private const uint OtherAttackerId = 2;

    private const uint MonsterId = 11;

    private const uint OtherMonsterId = 12;

    private const uint MainCharacterId = 3;

    private const int SkillId = 25;

    private const int OtherSkillId = 26;

    private const int FightId = 1;

    private const int OtherFightId = 2;

    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(1.5);

    private static readonly HitTrigger[] Moments =
        [HitTrigger.Begin, HitTrigger.Hit, HitTrigger.End, HitTrigger.Projectile];

    private FakeTimeProvider _time;

    private HitQueue _queue;

    [SetUp]
    public void CreateQueue()
    {
        _time = new FakeTimeProvider();
        _queue = new HitQueue(_time, WaitLimit);
    }

    private static CharacterHitEvent Hit(uint targetId, int hp, uint attackerId = AttackerId,
        int skillId = SkillId, int fightId = FightId)
    {
        return new CharacterHitEvent(targetId, attackerId, skillId,
            new HitResult(IsDead: false, new ChangedAttributes { Hp = hp }), null, isCritical: false,
            isMissed: false, knockBackPosition: null) { FightId = fightId };
    }

    private static CharacterHitEvent Kill(uint targetId, uint attackerId, bool killsTarget, bool killsAttacker)
    {
        return new CharacterHitEvent(targetId, attackerId, SkillId,
            new HitResult(killsTarget, new ChangedAttributes { Hp = killsTarget ? 0 : 50 }),
            new HitResult(killsAttacker, new ChangedAttributes { Hp = killsAttacker ? 0 : 50 }),
            isCritical: false, isMissed: false, knockBackPosition: null);
    }

    [TestCase(MainCharacterId, MonsterId, true, false, ExpectedResult = true)]
    [TestCase(MonsterId, MainCharacterId, false, true, ExpectedResult = true)]
    [TestCase(MonsterId, MainCharacterId, true, false, ExpectedResult = false)]
    [TestCase(MonsterId, AttackerId, true, true, ExpectedResult = false)]
    [TestCase(MainCharacterId, MonsterId, false, false, ExpectedResult = false)]
    public bool A_hit_that_kills_the_main_character_kills_it_on_arrival(uint targetId, uint attackerId,
        bool killsTarget, bool killsAttacker)
    {
        return HitQueue.KillsOnArrival(Kill(targetId, attackerId, killsTarget, killsAttacker), MainCharacterId);
    }

    [Test]
    public void A_result_of_an_attacker_with_no_open_attack_shows_on_the_next_frame()
    {
        var hit = Hit(MonsterId, 90);

        _queue.Add(hit);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { hit }));
        Assert.That(_queue.TakeShownHits(), Is.Empty);
    }

    [Test]
    public void A_result_of_a_skill_with_no_trigger_shows_on_the_next_frame_and_no_moment_is_a_trigger()
    {
        var hit = Hit(MonsterId, 90);

        _queue.Open(AttackerId, SkillId, HitTrigger.None, isCyclic: false);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.Add(hit);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { hit }));

        foreach (var moment in Moments)
        {
            Assert.That(_queue.ReleaseAtMoment(AttackerId, moment), Is.False);
        }
    }

    [TestCase(HitTrigger.Begin)]
    [TestCase(HitTrigger.Hit)]
    [TestCase(HitTrigger.End)]
    [TestCase(HitTrigger.Projectile)]
    public void A_result_waits_for_the_trigger_of_its_skill(HitTrigger trigger)
    {
        var hit = Hit(MonsterId, 90);

        _queue.Open(AttackerId, SkillId, trigger, isCyclic: false);
        _queue.Add(hit);
        _queue.StartPose(AttackerId, hitEventCount: 1);

        foreach (var moment in Moments)
        {
            if (moment != trigger)
            {
                Assert.That(_queue.ReleaseAtMoment(AttackerId, moment), Is.False);
                Assert.That(_queue.TakeShownHits(), Is.Empty);
            }
        }

        Assert.That(_queue.ReleaseAtMoment(AttackerId, trigger), Is.True);
        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { hit }));
    }

    [Test]
    public void A_trigger_with_no_result_in_the_queue_is_still_a_trigger()
    {
        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.StartPose(AttackerId, hitEventCount: 1);

        Assert.That(_queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit), Is.True);
        Assert.That(_queue.TakeShownHits(), Is.Empty);
    }

    [Test]
    public void A_pose_with_no_hit_event_uses_the_pose_end_as_the_trigger()
    {
        var hit = Hit(MonsterId, 90);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.StartPose(AttackerId, hitEventCount: 0);
        _queue.Add(hit);

        Assert.That(_queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit), Is.False);
        Assert.That(_queue.TakeShownHits(), Is.Empty);
        Assert.That(_queue.ReleaseAtMoment(AttackerId, HitTrigger.End), Is.True);
        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { hit }));
    }

    [Test]
    public void One_trigger_shows_the_results_of_all_targets_in_arrival_order()
    {
        var first = Hit(MonsterId, 90);
        var second = Hit(OtherMonsterId, 80);
        var third = Hit(MonsterId, 70);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.Add(first);
        _queue.Add(second);
        _queue.Add(third);
        _queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { first, second, third }));
    }

    [Test]
    public void A_later_hit_event_shows_only_the_results_that_came_after_the_earlier_hit_event()
    {
        var first = Hit(MonsterId, 90);
        var second = Hit(MonsterId, 80);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.StartPose(AttackerId, hitEventCount: 2);
        _queue.Add(first);

        Assert.That(_queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit), Is.True);
        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { first }));

        _queue.Add(second);

        Assert.That(_queue.TakeShownHits(), Is.Empty);
        Assert.That(_queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit), Is.True);
        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { second }));
    }

    [Test]
    public void A_result_after_the_last_trigger_of_a_pose_that_is_not_cyclic_shows_on_the_next_frame()
    {
        var late = Hit(MonsterId, 90);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit);
        _queue.Add(late);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { late }));
    }

    [Test]
    public void A_result_before_the_first_pose_waits_for_the_trigger()
    {
        var early = Hit(MonsterId, 90);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.Add(early);

        Assert.That(_queue.TakeShownHits(), Is.Empty);

        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { early }));
    }

    [Test]
    public void In_a_cyclic_pose_a_result_after_the_trigger_waits_for_the_hit_event_of_the_next_loop()
    {
        var late = Hit(MonsterId, 90);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: true);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit);
        _queue.Add(late);

        Assert.That(_queue.TakeShownHits(), Is.Empty);

        _queue.ReleaseAtMoment(AttackerId, HitTrigger.End);
        _queue.StartPose(AttackerId, hitEventCount: 1);

        Assert.That(_queue.TakeShownHits(), Is.Empty);
        Assert.That(_queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit), Is.True);
        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { late }));
    }

    [Test]
    public void A_late_result_shows_on_the_next_frame_once_the_cyclic_pose_stops()
    {
        var waiting = Hit(MonsterId, 90);
        var late = Hit(MonsterId, 80);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: true);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit);
        _queue.Add(waiting);

        Assert.That(_queue.TakeShownHits(), Is.Empty);

        _queue.StopPose(AttackerId);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { waiting }));

        _queue.Add(late);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { late }));
    }

    [Test]
    public void A_cyclic_pose_that_stops_before_its_trigger_keeps_its_results_waiting()
    {
        var early = Hit(MonsterId, 90);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: true);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.Add(early);
        _queue.StopPose(AttackerId);

        Assert.That(_queue.TakeShownHits(), Is.Empty);
    }

    [Test]
    public void A_result_of_another_skill_of_the_attacker_shows_on_the_next_frame()
    {
        var hit = Hit(MonsterId, 90, skillId: OtherSkillId);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: true);
        _queue.Add(hit);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { hit }));
    }

    [TestCase(0, 1000)]
    [TestCase(1, 1000)]
    [TestCase(2, 875)]
    [TestCase(4, 750)]
    [TestCase(16, 1)]
    public void With_two_or_more_waiting_results_the_next_loop_takes_a_shorter_time(int waitingCount,
        int loopMilliseconds)
    {
        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: true);

        for (var i = 0; i < waitingCount; i++)
        {
            _queue.Add(Hit(MonsterId, 90 - i));
        }

        Assert.That(_queue.FindLoopTime(AttackerId, TimeSpan.FromSeconds(1)),
            Is.EqualTo(TimeSpan.FromMilliseconds(loopMilliseconds)));
    }

    [Test]
    public void A_result_shows_at_most_one_and_a_half_seconds_after_it_came()
    {
        var hit = Hit(MonsterId, 90);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.Add(hit);
        _time.Advance(WaitLimit - TimeSpan.FromMilliseconds(1));

        Assert.That(_queue.CountWaiting(AttackerId), Is.EqualTo(1));
        Assert.That(_queue.TakeShownHits(), Is.Empty);

        _time.Advance(TimeSpan.FromMilliseconds(1));

        Assert.That(_queue.CountWaiting(AttackerId), Is.Zero);
        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { hit }));
    }

    [Test]
    public void Closing_an_attack_shows_all_its_results_at_once_and_ends_its_triggers()
    {
        var first = Hit(MonsterId, 90);
        var second = Hit(OtherMonsterId, 80);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: true);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.Add(first);
        _queue.Add(second);
        _queue.Close(AttackerId);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { first, second }));
        Assert.That(_queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit), Is.False);
    }

    [Test]
    public void A_new_attack_of_the_same_attacker_shows_the_results_of_the_old_attack()
    {
        var hit = Hit(MonsterId, 90);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: true);
        _queue.Add(hit);
        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: true);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { hit }));
    }

    [Test]
    public void A_result_for_a_target_waits_while_an_earlier_result_for_that_target_waits()
    {
        var earlier = Hit(MonsterId, 90);
        var later = Hit(MonsterId, 80, OtherAttackerId);
        var otherTarget = Hit(OtherMonsterId, 70, OtherAttackerId);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.Add(earlier);
        _queue.Add(later);
        _queue.Add(otherTarget);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { otherTarget }));

        _queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { earlier, later }));
    }

    [Test]
    public void The_queued_hits_of_a_target_stay_queued_until_they_are_shown()
    {
        var hit = Hit(MonsterId, 90);
        var otherTarget = Hit(OtherMonsterId, 70);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.Add(hit);
        _queue.Add(otherTarget);

        Assert.That(_queue.ListQueued(MonsterId), Is.EqualTo(new[] { hit }));

        _queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit);

        Assert.That(_queue.IsQueued(hit), Is.True);

        _queue.TakeShownHits();

        Assert.That(_queue.IsQueued(hit), Is.False);
        Assert.That(_queue.ListQueued(MonsterId), Is.Empty);
    }

    [Test]
    public void A_trigger_of_one_attacker_does_not_show_the_results_of_another()
    {
        var hit = Hit(MonsterId, 90, OtherAttackerId);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.Open(OtherAttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.StartPose(AttackerId, hitEventCount: 1);
        _queue.Add(hit);
        _queue.ReleaseAtMoment(AttackerId, HitTrigger.Hit);

        Assert.That(_queue.TakeShownHits(), Is.Empty);
        Assert.That(_queue.CountWaiting(OtherAttackerId), Is.EqualTo(1));
    }

    [Test]
    public void A_result_of_another_fight_of_the_attacker_shows_on_the_next_frame()
    {
        var sameFight = Hit(MonsterId, 90);
        var otherFight = Hit(OtherMonsterId, 80, fightId: OtherFightId);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.SetFight(AttackerId, FightId);
        _queue.Add(sameFight);
        _queue.Add(otherFight);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { otherFight }));
        Assert.That(_queue.CountWaiting(AttackerId), Is.EqualTo(1));
    }

    [Test]
    public void A_result_before_the_fight_is_known_waits_for_the_trigger()
    {
        var hit = Hit(MonsterId, 90, fightId: OtherFightId);

        _queue.Open(AttackerId, SkillId, HitTrigger.Hit, isCyclic: false);
        _queue.Add(hit);

        Assert.That(_queue.TakeShownHits(), Is.Empty);
    }

    [Test]
    public void A_held_result_waits_until_its_release()
    {
        var held = Hit(MonsterId, 90);
        var other = Hit(OtherMonsterId, 80);

        _queue.Hold(held);
        _queue.Hold(other);

        Assert.That(_queue.TakeShownHits(), Is.Empty);

        _queue.Release(held);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { held }));
        Assert.That(_queue.CountWaiting(AttackerId), Is.EqualTo(1));
    }

    [Test]
    public void A_held_result_shows_at_most_one_and_a_half_seconds_after_it_came()
    {
        var hit = Hit(MonsterId, 90);

        _queue.Hold(hit);
        _time.Advance(WaitLimit);

        Assert.That(_queue.TakeShownHits(), Is.EqualTo(new[] { hit }));
    }
}
