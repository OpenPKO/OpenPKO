using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.BlackMarket;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Messages.BlackMarket.Data;
using OpenPKO.Client.Messages.BlackMarket.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Tests.Features.BlackMarket;

public class BlackMarketSessionTests
{
    private const uint PlayerId = 12;

    private const uint NpcId = 42;

    private const int BagCapacity = 4;

    private const int LogId = 3_989;

    private const int PlankId = 3_100;

    private const int CoinId = 855;

    private const int ChestId = 3_457;

    private static readonly BlackMarketExchange LogsForPlank = new(LogId, 3, PlankId, 1, 0);

    private static readonly BlackMarketExchange CoinsForChest = new(CoinId, 600, ChestId, 1, 0);

    [Test]
    public void An_opened_black_market_has_the_npc_and_its_exchanges_and_nothing_received()
    {
        var market = OpenMarket();

        Assert.That(market.IsOpen, Is.True);
        Assert.That(market.NpcId, Is.EqualTo(NpcId));
        Assert.That(market.NpcName, Is.EqualTo("Wood Processing Merchant"));
        Assert.That(market.Exchanges, Is.EqualTo(new[] { LogsForPlank, CoinsForChest }));
        Assert.That(market.Received, Is.Empty);
    }

    [Test]
    public void The_bag_can_pay_for_an_exchange_when_its_stacks_together_hold_the_give_count()
    {
        var market = OpenMarket();
        var inventory = BuildInventory(new BagSlot(0, BuildItem(LogId, 2)), new BagSlot(2, BuildItem(LogId)));

        Assert.That(market.CanPay(0, inventory), Is.True);
        Assert.That(market.CanPay(1, inventory), Is.False);
        Assert.That(market.CanPay(5, inventory), Is.False);
    }

    [Test]
    public void An_exchange_command_names_the_npc_the_exchange_and_its_index()
    {
        var command = OpenMarket().Exchange(0, BuildInventory(new BagSlot(0, BuildItem(LogId, 3))), out var failure);

        Assert.That(failure, Is.Null);
        Assert.That(command?.NpcId, Is.EqualTo(NpcId));
        Assert.That(command?.Exchange, Is.EqualTo(LogsForPlank));
        Assert.That(command?.Index, Is.Zero);
    }

    [Test]
    public void An_exchange_the_bag_cannot_pay_for_is_refused()
    {
        var command = OpenMarket().Exchange(1, BuildInventory(new BagSlot(0, BuildItem(CoinId, 599))),
            out var failure);

        Assert.That(command, Is.Null);
        Assert.That(failure, Is.EqualTo(BlackMarketFailure.NotEnoughItems));
    }

    [Test]
    public void An_exchange_into_a_bag_with_no_free_slot_is_refused()
    {
        var inventory = BuildInventory(Enumerable.Range(0, BagCapacity)
            .Select(slot => new BagSlot(slot, BuildItem(LogId, 3))).ToArray());

        Assert.That(OpenMarket().Exchange(0, inventory, out var failure), Is.Null);
        Assert.That(failure, Is.EqualTo(BlackMarketFailure.BagFull));
    }

    [Test]
    public void An_exchange_with_a_locked_bag_is_refused()
    {
        var inventory = BuildInventory(true, new BagSlot(0, BuildItem(LogId, 3)));

        Assert.That(OpenMarket().Exchange(0, inventory, out var failure), Is.Null);
        Assert.That(failure, Is.EqualTo(BlackMarketFailure.BagLocked));
    }

    [Test]
    public void A_change_for_the_npc_of_the_open_market_replaces_the_exchanges()
    {
        var market = OpenMarket();

        Assert.That(market.Change(new BlackMarketExchangesChangedEvent(7, [CoinsForChest])), Is.False);
        Assert.That(market.Change(new BlackMarketExchangesChangedEvent(NpcId, [CoinsForChest])), Is.True);
        Assert.That(market.Exchanges, Is.EqualTo(new[] { CoinsForChest }));
    }

    [Test]
    public void A_done_exchange_adds_the_received_item_while_the_market_is_open_and_closing_clears_it()
    {
        var market = OpenMarket();

        Assert.That(market.Receive(new BlackMarketExchangedEvent(LogsForPlank)), Is.True);
        Assert.That(market.Received, Is.EqualTo(new[] { LogsForPlank }));

        market.Close();

        Assert.That(market.Received, Is.Empty);
        Assert.That(market.Receive(new BlackMarketExchangedEvent(LogsForPlank)), Is.False);
        Assert.That(market.Received, Is.Empty);
    }

    [Test]
    public void A_market_closes_when_the_player_walks_away_from_the_npc()
    {
        var market = OpenMarket();

        Assert.That(market.CloseByDistance(Vector2.Zero, new Vector2(1, 1)), Is.False);
        Assert.That(market.CloseByDistance(Vector2.Zero, new Vector2(100, 100)), Is.True);
        Assert.That(market.IsOpen, Is.False);
    }

    private static BlackMarketSession OpenMarket()
    {
        var market = new BlackMarketSession();

        market.Open(new BlackMarketOpenedEvent(NpcId, [LogsForPlank, CoinsForChest]), "Wood Processing Merchant");

        return market;
    }

    private static CharacterInventory BuildInventory(params BagSlot[] slots)
    {
        return BuildInventory(false, slots);
    }

    private static CharacterInventory BuildInventory(bool isBagLocked, params BagSlot[] slots)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId, "T1");

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player,
            new BagSync(BagCapacity, slots), isBagLocked, new BagItem?[CharacterInventory.EquipmentSlotCount], [],
            player.WorldId));
    }

    private static BagItem BuildItem(int itemId, int count = 1)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }
}
