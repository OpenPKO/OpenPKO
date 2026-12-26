using NUnit.Framework;
using OpenPKO.Client.Features.Combat;

namespace OpenPKO.Client.Tests.Features.Combat;

public class AttackSendGuardTests
{
    private const double Interval = 0.3;

    private const int MaximumSendsWithoutFight = 3;

    private const double StartTime = 10.0;

    [Test]
    public void A_new_send_waits_for_the_interval_after_the_last_send()
    {
        var guard = new AttackSendGuard(Interval, MaximumSendsWithoutFight, StartTime);

        Assert.That(guard.CanSend(StartTime + 0.2), Is.False);
        Assert.That(guard.CanSend(StartTime + 0.35), Is.True);

        guard.CountSend(StartTime + 0.35);

        Assert.That(guard.CanSend(StartTime + 0.6), Is.False);
        Assert.That(guard.CanSend(StartTime + 0.7), Is.True);
    }

    [Test]
    public void The_guard_runs_out_after_the_maximum_sends_with_no_fight()
    {
        var guard = new AttackSendGuard(Interval, MaximumSendsWithoutFight, StartTime);

        guard.CountSend(StartTime + 1);
        guard.CountSend(StartTime + 2);

        Assert.That(guard.IsSpent, Is.False);

        guard.CountSend(StartTime + 3);

        Assert.That(guard.IsSpent, Is.True);
    }

    [Test]
    public void A_fight_resets_the_sends_with_no_fight()
    {
        var guard = new AttackSendGuard(Interval, MaximumSendsWithoutFight, StartTime);

        guard.CountSend(StartTime + 1);
        guard.CountSend(StartTime + 2);
        guard.CountFight();
        guard.CountSend(StartTime + 3);
        guard.CountSend(StartTime + 4);

        Assert.That(guard.IsSpent, Is.False);
    }
}
