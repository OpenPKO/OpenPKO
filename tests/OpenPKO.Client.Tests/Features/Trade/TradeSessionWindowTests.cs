using System.Collections.Generic;
using NUnit.Framework;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Features.Trade;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Tests.Features.Trade;

public class TradeSessionWindowTests
{
    private const uint PlayerId = 22;

    private const uint PartnerId = 23;

    private const uint StrangerId = 40;

    private static readonly BagItem Potion = new(850, 0, 5, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
        new Dictionary<CharacterStat, float>());

    private TradeSession _session;

    [SetUp]
    public void OpenSession()
    {
        _session = new TradeSession(new InviteQueue());
        _session.Open(new TradeStartedEvent(TradeKind.Character, PlayerId, PartnerId), PlayerId);
    }

    [Test]
    public void A_new_session_has_empty_sides_with_the_slot_count_of_the_window()
    {
        Assert.That(_session.Own.Items, Has.Count.EqualTo(TradeSession.SlotCount).And.All.Null);
        Assert.That(_session.Partner.Items, Has.Count.EqualTo(18).And.All.Null);
        Assert.That(_session.Own.Gold, Is.Zero);
        Assert.That(_session.IsPartnerShown, Is.False);
    }

    [Test]
    public void Put_asks_for_the_bag_item_in_the_trade_slot_with_the_count()
    {
        Assert.That(_session.Put(3, 7, 5),
            Is.EqualTo(new PutTradeItemCommand(TradeKind.Character, PartnerId, 3, 7, 5)));
    }

    [Test]
    public void An_own_item_fills_its_trade_slot_and_uses_its_bag_slot()
    {
        Assert.That(_session.AddItem(new TradeItemAddedEvent(PlayerId, 3, 7, Potion)), Is.True);

        Assert.That(_session.Own.Items[3], Is.EqualTo(new TradeItem(7, Potion)));
        Assert.That(_session.UsedBagSlots, Is.EquivalentTo(new[] { 7 }));
        Assert.That(_session.Put(4, 7, 1), Is.Null);
        Assert.That(_session.Put(3, 8, 1), Is.Null);
        Assert.That(_session.Put(4, 8, 1), Is.Not.Null);
    }

    [Test]
    public void An_item_of_the_partner_fills_the_partner_side_and_uses_no_own_bag_slot()
    {
        Assert.That(_session.AddItem(new TradeItemAddedEvent(PartnerId, 17, 7, Potion)), Is.True);

        Assert.That(_session.Partner.Items[17], Is.EqualTo(new TradeItem(7, Potion)));
        Assert.That(_session.Own.Items, Is.All.Null);
        Assert.That(_session.UsedBagSlots, Is.Empty);
    }

    [TestCase(StrangerId, 3)]
    [TestCase(PartnerId, 18)]
    [TestCase(PartnerId, -1)]
    public void An_item_of_another_character_or_outside_the_slots_changes_nothing(uint characterId, int tradeSlot)
    {
        Assert.That(_session.AddItem(new TradeItemAddedEvent(characterId, tradeSlot, 7, Potion)), Is.False);
        Assert.That(_session.RemoveItem(new TradeItemRemovedEvent(characterId, tradeSlot, 7)), Is.False);

        Assert.That(_session.Partner.Items, Is.All.Null);
    }

    [Test]
    public void Put_outside_the_slots_asks_for_nothing()
    {
        Assert.That(_session.Put(TradeSession.SlotCount, 7, 1), Is.Null);
        Assert.That(_session.Put(0, 7, 0), Is.Null);
    }

    [Test]
    public void Take_asks_for_the_item_back_to_its_bag_slot()
    {
        _session.AddItem(new TradeItemAddedEvent(PlayerId, 3, 7, Potion));

        Assert.That(_session.Take(3), Is.EqualTo(new TakeTradeItemCommand(TradeKind.Character, PartnerId, 3, 7)));
        Assert.That(_session.Take(4), Is.Null);
    }

    [Test]
    public void A_removed_item_empties_its_trade_slot_and_frees_its_bag_slot()
    {
        _session.AddItem(new TradeItemAddedEvent(PlayerId, 3, 7, Potion));

        Assert.That(_session.RemoveItem(new TradeItemRemovedEvent(PlayerId, 3, 7)), Is.True);

        Assert.That(_session.Own.Items[3], Is.Null);
        Assert.That(_session.UsedBagSlots, Is.Empty);
    }

    [Test]
    public void Set_gold_asks_for_the_gold_and_the_gold_of_each_side_comes_from_the_server()
    {
        Assert.That(_session.SetGold(1000), Is.EqualTo(new SetTradeGoldCommand(TradeKind.Character, PartnerId, 1000)));
        Assert.That(_session.Own.Gold, Is.Zero);

        Assert.That(_session.ChangeGold(new TradeGoldChangedEvent(PlayerId, 1000)), Is.True);
        Assert.That(_session.ChangeGold(new TradeGoldChangedEvent(PartnerId, 250)), Is.True);
        Assert.That(_session.ChangeGold(new TradeGoldChangedEvent(StrangerId, 5)), Is.False);

        Assert.That(_session.Own.Gold, Is.EqualTo(1000));
        Assert.That(_session.Partner.Gold, Is.EqualTo(250));
    }

    [Test]
    public void Lock_asks_one_time_and_stops_the_item_and_gold_changes_of_the_own_side()
    {
        _session.AddItem(new TradeItemAddedEvent(PlayerId, 3, 7, Potion));

        Assert.That(_session.Lock(), Is.EqualTo(new LockTradeCommand(TradeKind.Character, PartnerId)));

        Assert.That(_session.Own.IsLocked, Is.True);
        Assert.That(_session.Lock(), Is.Null);
        Assert.That(_session.Put(4, 8, 1), Is.Null);
        Assert.That(_session.Take(3), Is.Null);
        Assert.That(_session.SetGold(5), Is.Null);
    }

    [Test]
    public void The_partner_side_shows_only_after_the_partner_locks()
    {
        Assert.That(_session.ReceiveLock(new TradeLockedEvent(PartnerId)), Is.True);

        Assert.That(_session.IsPartnerShown, Is.True);
        Assert.That(_session.Partner.IsLocked, Is.True);
        Assert.That(_session.Own.IsLocked, Is.False);
    }

    [Test]
    public void Confirm_asks_only_after_both_sides_lock_and_one_time()
    {
        Assert.That(_session.Confirm(), Is.Null);

        _session.Lock();

        Assert.That(_session.CanConfirm, Is.False);
        Assert.That(_session.Confirm(), Is.Null);

        _session.ReceiveLock(new TradeLockedEvent(PartnerId));

        Assert.That(_session.CanConfirm, Is.True);
        Assert.That(_session.Confirm(), Is.EqualTo(new ConfirmTradeCommand(TradeKind.Character, PartnerId)));
        Assert.That(_session.Own.IsConfirmed, Is.True);
        Assert.That(_session.CanConfirm, Is.False);
        Assert.That(_session.Confirm(), Is.Null);
    }

    [Test]
    public void A_confirm_of_the_partner_marks_the_partner_side()
    {
        Assert.That(_session.ReceiveConfirm(new TradeConfirmedEvent(PartnerId)), Is.True);
        Assert.That(_session.ReceiveConfirm(new TradeConfirmedEvent(StrangerId)), Is.False);

        Assert.That(_session.Partner.IsConfirmed, Is.True);
    }

    [Test]
    public void After_the_cancel_the_session_asks_for_nothing_more()
    {
        _session.Cancel();

        Assert.That(_session.Put(0, 7, 1), Is.Null);
        Assert.That(_session.SetGold(5), Is.Null);
        Assert.That(_session.Lock(), Is.Null);
        Assert.That(_session.CanLock, Is.False);
    }

    [Test]
    public void A_success_closes_the_session_with_the_success_notice()
    {
        _session.AddItem(new TradeItemAddedEvent(PartnerId, 0, 7, Potion));

        var outcome = _session.Finish(new TradeFinishedEvent(true), 1);

        Assert.That(outcome, Is.EqualTo(new TradeOutcome(null, new LocalizedText("trade.result.success"))));
        Assert.That(_session.IsOpen, Is.False);
        Assert.That(_session.Partner.Items, Is.All.Null);
    }

    [Test]
    public void A_success_with_fewer_free_bag_slots_than_partner_items_adds_the_bag_slot_warning()
    {
        _session.AddItem(new TradeItemAddedEvent(PartnerId, 0, 7, Potion));
        _session.AddItem(new TradeItemAddedEvent(PartnerId, 5, 8, Potion));

        Assert.That(_session.Finish(new TradeFinishedEvent(true), 1), Is.EqualTo(new TradeOutcome(
            new LocalizedText("trade.result.bag-slots"), new LocalizedText("trade.result.success"))));
    }

    [Test]
    public void A_failure_closes_the_session_with_the_failure_notice()
    {
        Assert.That(_session.Finish(new TradeFinishedEvent(false), 0),
            Is.EqualTo(new TradeOutcome(null, new LocalizedText("trade.result.failure"))));
        Assert.That(_session.IsOpen, Is.False);
    }

    [Test]
    public void A_new_trade_starts_with_empty_sides()
    {
        _session.AddItem(new TradeItemAddedEvent(PlayerId, 3, 7, Potion));
        _session.ChangeGold(new TradeGoldChangedEvent(PartnerId, 250));
        _session.Lock();
        _session.ReceiveLock(new TradeLockedEvent(PartnerId));
        _session.Close(new TradeCancelledEvent(PlayerId), PlayerId);

        _session.Open(new TradeStartedEvent(TradeKind.Character, PartnerId, PlayerId), PlayerId);

        Assert.That(_session.Own.Items, Is.All.Null);
        Assert.That(_session.Partner.Gold, Is.Zero);
        Assert.That(_session.Own.IsLocked, Is.False);
        Assert.That(_session.IsPartnerShown, Is.False);
        Assert.That(_session.UsedBagSlots, Is.Empty);
    }
}
