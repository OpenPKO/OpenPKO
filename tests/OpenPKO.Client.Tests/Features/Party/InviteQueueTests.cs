using System;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Party;

namespace OpenPKO.Client.Tests.Features.Party;

public class InviteQueueTests
{
    private static readonly DateTime Monday = new DateTime(2026, 9, 21, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime Tuesday = Monday.AddDays(1);

    private static readonly DateTime Wednesday = Monday.AddDays(2);

    private InviteQueue _queue;

    [SetUp]
    public void CreateQueue()
    {
        _queue = new InviteQueue();
    }

    [Test]
    public void A_new_invite_shows_at_once()
    {
        _queue.AddInvite(InviteKind.Party, 1, "Anne", Monday);

        Assert.That(_queue.Invites, Is.EqualTo(new[] { new PendingInvite(InviteKind.Party, 1, "Anne", Monday) }));
    }

    [Test]
    public void A_repeat_invite_from_the_same_inviter_is_ignored()
    {
        _queue.AddInvite(InviteKind.Party, 1, "Anne", Monday);
        _queue.AddInvite(InviteKind.Party, 1, "Anne", Tuesday);

        Assert.That(_queue.Invites, Is.EqualTo(new[] { new PendingInvite(InviteKind.Party, 1, "Anne", Monday) }));
    }

    [Test]
    public void A_party_invite_and_a_trade_request_from_the_same_inviter_both_show()
    {
        _queue.AddInvite(InviteKind.Party, 1, "Anne", Monday);
        _queue.AddInvite(InviteKind.Trade, 1, "Anne", Tuesday);

        Assert.That(_queue.Invites.Select(invite => invite.Kind),
            Is.EqualTo(new[] { InviteKind.Party, InviteKind.Trade }));
    }

    [Test]
    public void At_most_two_invites_show_and_the_rest_wait()
    {
        _queue.AddInvite(InviteKind.Party, 1, "Anne", Monday);
        _queue.AddInvite(InviteKind.Trade, 2, "Blackbeard", Tuesday);
        _queue.AddInvite(InviteKind.Party, 3, "Gorn", Wednesday);

        Assert.That(_queue.Invites.Select(invite => invite.InviterId), Is.EqualTo(new uint[] { 1, 2 }));
    }

    [Test]
    public void Removing_a_shown_invite_lets_the_next_waiting_invite_show()
    {
        _queue.AddInvite(InviteKind.Party, 1, "Anne", Monday);
        _queue.AddInvite(InviteKind.Party, 2, "Blackbeard", Tuesday);
        _queue.AddInvite(InviteKind.Party, 3, "Gorn", Wednesday);

        _queue.RemoveInvite(InviteKind.Party, 1);

        Assert.That(_queue.Invites.Select(invite => invite.InviterId), Is.EqualTo(new uint[] { 2, 3 }));
    }

    [Test]
    public void An_ended_event_removes_a_waiting_invite_too()
    {
        _queue.AddInvite(InviteKind.Party, 1, "Anne", Monday);
        _queue.AddInvite(InviteKind.Party, 2, "Blackbeard", Tuesday);
        _queue.AddInvite(InviteKind.Party, 3, "Gorn", Wednesday);

        _queue.RemoveInvite(InviteKind.Party, 3);
        _queue.RemoveInvite(InviteKind.Party, 1);

        Assert.That(_queue.Invites.Select(invite => invite.InviterId), Is.EqualTo(new uint[] { 2 }));
    }

    [Test]
    public void Accepting_or_declining_removes_the_invite_at_once()
    {
        _queue.AddInvite(InviteKind.Party, 1, "Anne", Monday);

        _queue.RemoveInvite(InviteKind.Party, 1);

        Assert.That(_queue.Invites, Is.Empty);
    }

    [Test]
    public void Removing_an_unknown_inviter_or_another_kind_does_nothing()
    {
        _queue.AddInvite(InviteKind.Party, 1, "Anne", Monday);

        _queue.RemoveInvite(InviteKind.Party, 99);
        _queue.RemoveInvite(InviteKind.Trade, 1);

        Assert.That(_queue.Invites.Select(invite => invite.InviterId), Is.EqualTo(new uint[] { 1 }));
    }

    [Test]
    public void Removing_all_invites_of_a_kind_keeps_the_invites_of_the_other_kind()
    {
        _queue.AddInvite(InviteKind.Trade, 1, "Anne", Monday);
        _queue.AddInvite(InviteKind.Party, 2, "Blackbeard", Tuesday);
        _queue.AddInvite(InviteKind.Trade, 3, "Gorn", Wednesday);

        Assert.That(_queue.RemoveInvites(InviteKind.Trade), Is.True);
        Assert.That(_queue.Invites.Select(invite => invite.InviterId), Is.EqualTo(new uint[] { 2 }));
        Assert.That(_queue.RemoveInvites(InviteKind.Trade), Is.False);
    }

    [Test]
    public void Expired_invites_of_a_kind_go_when_their_time_ends()
    {
        _queue.AddInvite(InviteKind.Trade, 1, "Anne", Monday);
        _queue.AddInvite(InviteKind.Party, 2, "Blackbeard", Monday);
        _queue.AddInvite(InviteKind.Trade, 3, "Gorn", Monday.AddSeconds(10));

        Assert.That(_queue.RemoveExpiredInvites(InviteKind.Trade, Monday.AddSeconds(29)), Is.False);
        Assert.That(_queue.RemoveExpiredInvites(InviteKind.Trade, Monday.AddSeconds(30)), Is.True);
        Assert.That(_queue.Invites.Select(invite => invite.InviterId), Is.EqualTo(new uint[] { 2, 3 }));
    }
}
