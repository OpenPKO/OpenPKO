using System;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Features.Trade;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Tests.Features.Trade;

public class TradeSessionTests
{
    private const uint PlayerId = 22;

    private const uint PartnerId = 23;

    private const uint StrangerId = 40;

    private static readonly DateTime Monday = new DateTime(2026, 9, 21, 10, 0, 0, DateTimeKind.Utc);

    private InviteQueue _invites;

    private TradeSession _session;

    [SetUp]
    public void CreateSession()
    {
        _invites = new InviteQueue();
        _session = new TradeSession(_invites);
    }

    [Test]
    public void A_character_trade_request_adds_a_trade_card_with_the_name_of_the_requester()
    {
        Assert.That(_session.Request(new TradeRequestedEvent(TradeKind.Character, PartnerId), "Anne", Monday),
            Is.True);

        Assert.That(_invites.Invites,
            Is.EqualTo(new[] { new PendingInvite(InviteKind.Trade, PartnerId, "Anne", Monday) }));
    }

    [Test]
    public void A_ship_trade_request_adds_no_card()
    {
        Assert.That(_session.Request(new TradeRequestedEvent(TradeKind.Ship, PartnerId), "Anne", Monday), Is.False);

        Assert.That(_invites.Invites, Is.Empty);
    }

    [Test]
    public void Accept_removes_the_card_and_asks_for_a_character_trade_with_the_requester()
    {
        _session.Request(new TradeRequestedEvent(TradeKind.Character, PartnerId), "Anne", Monday);

        Assert.That(_session.Accept(PartnerId), Is.EqualTo(new AcceptTradeCommand(TradeKind.Character, PartnerId)));
        Assert.That(_invites.Invites, Is.Empty);
        Assert.That(_session.IsOpen, Is.False);
    }

    [Test]
    public void Decline_removes_the_card_only()
    {
        _session.Request(new TradeRequestedEvent(TradeKind.Character, PartnerId), "Anne", Monday);

        _session.Decline(PartnerId);

        Assert.That(_invites.Invites, Is.Empty);
    }

    [Test]
    public void A_trade_start_opens_the_session_with_the_kind_of_the_trade()
    {
        _session.Open(new TradeStartedEvent(TradeKind.Ship, PlayerId, PartnerId), PlayerId);

        Assert.That(_session.IsOpen, Is.True);
        Assert.That(_session.CanCancel, Is.True);
        Assert.That(_session.Cancel(), Is.EqualTo(new CancelTradeCommand(TradeKind.Ship, PartnerId)));
    }

    [Test]
    public void A_trade_start_removes_the_trade_cards_that_are_still_open_and_keeps_the_party_cards()
    {
        _session.Request(new TradeRequestedEvent(TradeKind.Character, PartnerId), "Anne", Monday);
        _invites.AddInvite(InviteKind.Party, StrangerId, "Gorn", Monday);
        _session.Request(new TradeRequestedEvent(TradeKind.Character, StrangerId), "Gorn", Monday);

        _session.Open(new TradeStartedEvent(TradeKind.Character, PartnerId, PlayerId), PlayerId);

        Assert.That(_invites.Invites,
            Is.EqualTo(new[] { new PendingInvite(InviteKind.Party, StrangerId, "Gorn", Monday) }));
    }

    [TestCase(PlayerId, PartnerId, PartnerId)]
    [TestCase(PartnerId, PlayerId, PartnerId)]
    public void Cancel_names_the_other_player_of_the_session(uint requesterId, uint acceptorId, uint partnerId)
    {
        _session.Open(new TradeStartedEvent(TradeKind.Character, requesterId, acceptorId), PlayerId);

        Assert.That(_session.Cancel(), Is.EqualTo(new CancelTradeCommand(TradeKind.Character, partnerId)));
        Assert.That(_session.IsOpen, Is.True);
    }

    [Test]
    public void Cancel_asks_one_time_only_and_not_with_no_session()
    {
        Assert.That(_session.Cancel(), Is.Null);

        _session.Open(new TradeStartedEvent(TradeKind.Character, PlayerId, PartnerId), PlayerId);

        Assert.That(_session.Cancel(), Is.Not.Null);
        Assert.That(_session.CanCancel, Is.False);
        Assert.That(_session.Cancel(), Is.Null);
    }

    [Test]
    public void A_cancel_of_the_own_character_closes_the_session_with_the_own_cancel_notice()
    {
        _session.Open(new TradeStartedEvent(TradeKind.Character, PlayerId, PartnerId), PlayerId);
        _session.Cancel();

        Assert.That(_session.Close(new TradeCancelledEvent(PlayerId), PlayerId),
            Is.EqualTo(new LocalizedText("trade.cancelled.self")));
        Assert.That(_session.IsOpen, Is.False);
    }

    [Test]
    public void A_cancel_of_the_other_player_closes_the_session_with_the_partner_cancel_notice()
    {
        _session.Open(new TradeStartedEvent(TradeKind.Character, PartnerId, PlayerId), PlayerId);

        Assert.That(_session.Close(new TradeCancelledEvent(PartnerId), PlayerId),
            Is.EqualTo(new LocalizedText("trade.cancelled.partner")));
        Assert.That(_session.IsOpen, Is.False);
    }

    [Test]
    public void A_new_session_after_a_cancel_can_be_cancelled_again()
    {
        _session.Open(new TradeStartedEvent(TradeKind.Character, PlayerId, PartnerId), PlayerId);
        _session.Cancel();
        _session.Close(new TradeCancelledEvent(PlayerId), PlayerId);

        _session.Open(new TradeStartedEvent(TradeKind.Character, PartnerId, PlayerId), PlayerId);

        Assert.That(_session.Cancel(), Is.EqualTo(new CancelTradeCommand(TradeKind.Character, PartnerId)));
    }

    [Test]
    public void Leave_closes_the_session_with_no_notice_and_removes_the_trade_cards()
    {
        _session.Open(new TradeStartedEvent(TradeKind.Character, PlayerId, PartnerId), PlayerId);
        _session.Request(new TradeRequestedEvent(TradeKind.Character, StrangerId), "Gorn", Monday);
        _invites.AddInvite(InviteKind.Party, StrangerId, "Gorn", Monday);

        _session.Leave();

        Assert.That(_session.IsOpen, Is.False);
        Assert.That(_session.Cancel(), Is.Null);
        Assert.That(_invites.Invites.Select(invite => invite.Kind), Is.EqualTo(new[] { InviteKind.Party }));
    }

    [Test]
    public void A_trade_card_goes_when_its_time_ends()
    {
        _session.Request(new TradeRequestedEvent(TradeKind.Character, PartnerId), "Anne", Monday);
        _invites.AddInvite(InviteKind.Party, StrangerId, "Gorn", Monday);

        Assert.That(_session.RemoveExpiredRequests(Monday.AddSeconds(InviteQueue.InviteSeconds)), Is.True);
        Assert.That(_invites.Invites.Select(invite => invite.Kind), Is.EqualTo(new[] { InviteKind.Party }));
    }
}
