using System;
using System.Linq;
using NUnit.Framework;
using Top.Client.Features.Combat;
using Top.Client.Features.SkillStates;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Client.Tests.Tools.Debug.ServerPaths;

namespace Top.Client.Tests.Features.SkillStates;

public class StateListQueueTests
{
    private const uint MonsterId = 11;

    private const uint OtherMonsterId = 12;

    private const int Stun = 45;

    private HitQueue _hits;

    private StateListQueue _queue;

    [SetUp]
    public void CreateQueue()
    {
        _hits = new HitQueue(new FakeTimeProvider(), TimeSpan.FromSeconds(1.5));
        _queue = new StateListQueue(_hits);
    }

    [Test]
    public void A_state_list_waits_for_each_hit_on_its_character_that_was_queued_before_it()
    {
        _hits.Add(Hit(MonsterId));
        _queue.Add(MonsterId, [new CharacterSkillState(Stun, 1)], SkillStateListType.Full);
        _queue.Add(OtherMonsterId, [], SkillStateListType.Full);

        Assert.That(_queue.TakeReady().Select(list => list.WorldId), Is.EqualTo(new[] { OtherMonsterId }));
        Assert.That(_queue.TakeReady(), Is.Empty);

        _hits.TakeShownHits();

        Assert.That(_queue.TakeReady().Select(list => list.WorldId), Is.EqualTo(new[] { MonsterId }));
        Assert.That(_queue.TakeReady(), Is.Empty);
    }

    [Test]
    public void A_cleared_queue_gives_no_state_list()
    {
        _queue.Add(MonsterId, [], SkillStateListType.Full);
        _queue.Clear();

        Assert.That(_queue.TakeReady(), Is.Empty);
    }

    private static CharacterHitEvent Hit(uint targetId)
    {
        return new CharacterHitEvent(targetId, 1, 25, new HitResult(IsDead: false, new ChangedAttributes()), null,
            isCritical: false, isMissed: false, knockBackPosition: null);
    }
}
