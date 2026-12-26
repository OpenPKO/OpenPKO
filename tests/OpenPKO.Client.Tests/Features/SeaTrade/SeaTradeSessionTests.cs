using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.SeaTrade;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.SeaTrade.Data;
using OpenPKO.Client.Messages.SeaTrade.Events;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.SeaTrade;

public class SeaTradeSessionTests
{
    private const uint PlayerId = 12;

    private const uint NpcId = 42;

    private const uint ShipId = 40;

    private const int CargoCapacity = 4;

    private const int SilkId = 4_000;

    private const int SpiceId = 4_100;

    private const int CannonId = 4_200;

    private const int RumId = 4_300;

    private const int PermitId = 4_605;

    private static readonly SeaTradeItem Silk = new(SilkId, 30, 100, 0);

    private static readonly SeaTradeItem Spice = new(SpiceId, 5, 250, 2);

    private static readonly SeaTradeItem Cannon = new(CannonId, 3, 1_000, 0);

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = SilkId, Name = "Silk", TypeId = 31, MaxStackSize = 50, Price = 80 },
        new ItemEntry { Id = SpiceId, Name = "Spice", TypeId = 31, MaxStackSize = 50, Price = 200 },
        new ItemEntry { Id = CannonId, Name = "Cannon", TypeId = 31, MaxStackSize = 1, Price = 900 },
        new ItemEntry { Id = RumId, Name = "Rum", TypeId = 31, MaxStackSize = 99, Price = 60 },
        new ItemEntry { Id = PermitId, Name = "Commerce Permit", TypeId = CommercePermit.ItemTypeId },
    ]);

    [Test]
    public void An_opened_sea_trade_has_the_npc_the_ship_and_the_sale_and_purchase_lists()
    {
        var trade = OpenTrade();

        Assert.That(trade.IsOpen, Is.True);
        Assert.That(trade.NpcId, Is.EqualTo(NpcId));
        Assert.That(trade.NpcName, Is.EqualTo("Chiroro"));
        Assert.That(trade.ShipId, Is.EqualTo(ShipId));
        Assert.That(trade.ShipName, Is.EqualTo("Probe6"));
        Assert.That(trade.ItemAt(1), Is.EqualTo(Spice));
        Assert.That(trade.ItemAt(9), Is.Null);
        Assert.That(trade.PurchaseOf(RumId)?.Price, Is.EqualTo(90));
        Assert.That(trade.PurchaseOf(CannonId), Is.Null);
    }

    [Test]
    public void A_change_of_a_sale_item_takes_its_stock_and_price_and_keeps_its_level()
    {
        var trade = OpenTrade();

        var isChanged = trade.Change(new SeaTradeItemChangedEvent(NpcId, SeaTradeList.Sale, 1, SpiceId, 2, 260));

        Assert.That(isChanged, Is.True);
        Assert.That(trade.ItemAt(1), Is.EqualTo(new SeaTradeItem(SpiceId, 2, 260, 2)));
    }

    [Test]
    public void A_change_for_a_different_npc_or_a_closed_trade_changes_nothing()
    {
        var trade = OpenTrade();

        Assert.That(trade.Change(new SeaTradeItemChangedEvent(7, SeaTradeList.Sale, 0, SilkId, 1, 1)), Is.False);

        trade.Close();

        Assert.That(trade.Change(new SeaTradeItemChangedEvent(NpcId, SeaTradeList.Sale, 0, SilkId, 1, 1)),
            Is.False);
        Assert.That(trade.ItemAt(0), Is.EqualTo(Silk));
    }

    [Test]
    public void A_reset_replaces_all_items_of_the_npc()
    {
        var trade = OpenTrade();

        var isReset = trade.Reset(new SeaTradeItemsResetEvent(NpcId,
            new SeaTradeItems([new SeaTradeItem(SilkId, 50, 90, 0)], [new SeaTradeItem(SilkId, 0, 70, 0)])));

        Assert.That(isReset, Is.True);
        Assert.That(trade.ItemAt(0)?.Stock, Is.EqualTo(50));
        Assert.That(trade.ItemAt(1), Is.Null);
        Assert.That(trade.PurchaseOf(SilkId)?.Price, Is.EqualTo(70));
        Assert.That(trade.PurchaseOf(RumId), Is.Null);
    }

    [Test]
    public void A_buy_count_is_at_most_the_gold_the_stock_the_cargo_room_and_the_stack_size()
    {
        var trade = OpenTrade();

        Assert.That(trade.PrepareBuy(0, null, BuildCargo(), Items, 1_000, null, out _)?.MaximumCount,
            Is.EqualTo(10));
        Assert.That(trade.PrepareBuy(0, null, BuildCargo(), Items, 100_000, null, out _)?.MaximumCount,
            Is.EqualTo(30));
        Assert.That(trade.PrepareBuy(0, null, BuildCargo(new BagSlot(0, BuildItem(SilkId, 45)),
                new BagSlot(1, BuildItem(RumId)), new BagSlot(2, BuildItem(RumId)), new BagSlot(3, BuildItem(RumId))),
            Items, 100_000, null, out _)?.MaximumCount, Is.EqualTo(5));
        Assert.That(trade.PrepareBuy(2, null, BuildCargo(), Items, 100_000, null, out _)?.MaximumCount,
            Is.EqualTo(1));
    }

    [Test]
    public void A_prepared_buy_has_the_price_and_the_stock_of_the_sale_item()
    {
        var buy = OpenTrade().PrepareBuy(0, null, BuildCargo(), Items, 1_000, null, out _);

        Assert.That(buy?.PricePerItem, Is.EqualTo(100));
        Assert.That(buy?.Stock, Is.EqualTo(30));
        Assert.That(buy?.ShopItemIndex, Is.Zero);
    }

    [Test]
    public void A_buy_goes_into_the_cargo_slot_it_was_dropped_on_or_else_onto_the_first_stack_or_empty_slot()
    {
        var trade = OpenTrade();
        var cargo = BuildCargo(new BagSlot(0, BuildItem(RumId)), new BagSlot(2, BuildItem(SilkId, 3)));

        Assert.That(trade.PrepareBuy(0, 3, cargo, Items, 1_000, null, out _)?.BagSlot, Is.EqualTo(3));
        Assert.That(trade.PrepareBuy(0, 0, cargo, Items, 1_000, null, out _)?.BagSlot, Is.EqualTo(2));
        Assert.That(trade.PrepareBuy(0, null, cargo, Items, 1_000, null, out _)?.BagSlot, Is.EqualTo(2));
        Assert.That(trade.PrepareBuy(2, null, cargo, Items, 1_000, null, out _)?.BagSlot, Is.EqualTo(1));
    }

    [TestCase(0, 99, SeaTradeFailure.NotEnoughGold)]
    [TestCase(1, 100_000, SeaTradeFailure.PermitLevelTooLow)]
    public void A_buy_that_the_server_refuses_is_not_prepared(int index, long gold, SeaTradeFailure expected)
    {
        var buy = OpenTrade().PrepareBuy(index, null, BuildCargo(), Items, gold, null, out var failure);

        Assert.That(buy, Is.Null);
        Assert.That(failure, Is.EqualTo(expected));
    }

    [Test]
    public void A_buy_into_a_full_cargo_is_not_prepared()
    {
        var cargo = BuildCargo(new BagSlot(0, BuildItem(RumId)), new BagSlot(1, BuildItem(RumId)),
            new BagSlot(2, BuildItem(RumId)), new BagSlot(3, BuildItem(RumId)));

        Assert.That(OpenTrade().PrepareBuy(0, null, cargo, Items, 1_000, null, out var failure), Is.Null);
        Assert.That(failure, Is.EqualTo(SeaTradeFailure.CargoFull));
    }

    [Test]
    public void A_sold_out_sale_item_is_not_prepared()
    {
        var trade = OpenTrade();
        trade.Change(new SeaTradeItemChangedEvent(NpcId, SeaTradeList.Sale, 0, SilkId, 0, 100));

        Assert.That(trade.PrepareBuy(0, null, BuildCargo(), Items, 1_000, null, out var failure), Is.Null);
        Assert.That(failure, Is.EqualTo(SeaTradeFailure.SoldOut));
    }

    [Test]
    public void A_commerce_permit_of_the_level_of_the_sale_item_allows_the_buy()
    {
        var permit = new CommercePermit(2, 100);

        Assert.That(OpenTrade().CanBuyLevelOf(Spice, permit), Is.True);
        Assert.That(OpenTrade().CanBuyLevelOf(Spice, new CommercePermit(1, 100)), Is.False);
        Assert.That(OpenTrade().PrepareBuy(1, null, BuildCargo(), Items, 1_000, permit, out _), Is.Not.Null);
    }

    [Test]
    public void A_buy_command_names_the_npc_the_ship_the_index_the_cargo_slot_and_the_count()
    {
        var command = OpenTrade().Buy(1, 3, 4);

        Assert.That(command?.NpcId, Is.EqualTo(NpcId));
        Assert.That(command?.ShipId, Is.EqualTo(ShipId));
        Assert.That(command?.Index, Is.EqualTo(1));
        Assert.That(command?.CargoSlot, Is.EqualTo(3));
        Assert.That(command?.Count, Is.EqualTo(4));
    }

    [TestCase(9, 1)]
    [TestCase(0, 0)]
    [TestCase(0, 256)]
    public void A_buy_command_of_no_sale_item_or_a_count_out_of_range_is_not_made(int index, int count)
    {
        Assert.That(OpenTrade().Buy(index, 0, count), Is.Null);
    }

    [Test]
    public void A_prepared_sale_has_the_full_stack_and_the_purchase_price_after_the_sale_tax()
    {
        var cargo = BuildCargo(new BagSlot(1, BuildItem(RumId, 12)));

        var sale = OpenTrade().PrepareSale(1, cargo, Items, null, out var failure);

        Assert.That(failure, Is.Null);
        Assert.That(sale?.BagSlot, Is.EqualTo(1));
        Assert.That(sale?.MaximumCount, Is.EqualTo(12));
        Assert.That(sale?.SaleTax, Is.EqualTo(27));
        Assert.That(sale?.PricePerItem, Is.EqualTo(63));
    }

    [Test]
    public void A_cargo_item_that_the_npc_does_not_buy_is_not_prepared()
    {
        var trade = OpenTrade();
        var cargo = BuildCargo(new BagSlot(0, BuildItem(CannonId)));

        Assert.That(trade.Buys(CannonId), Is.False);
        Assert.That(trade.PrepareSale(0, cargo, Items, null, out var failure), Is.Null);
        Assert.That(failure, Is.EqualTo(SeaTradeFailure.NotBought));
        Assert.That(trade.Sell(0, 1, cargo), Is.Null);
    }

    [Test]
    public void A_sale_command_names_the_npc_the_ship_the_cargo_slot_and_the_count()
    {
        var cargo = BuildCargo(new BagSlot(1, BuildItem(RumId, 12)));

        var command = OpenTrade().Sell(1, 12, cargo);

        Assert.That(command?.NpcId, Is.EqualTo(NpcId));
        Assert.That(command?.ShipId, Is.EqualTo(ShipId));
        Assert.That(command?.CargoSlot, Is.EqualTo(1));
        Assert.That(command?.Count, Is.EqualTo(12));
        Assert.That(OpenTrade().Sell(1, 13, cargo), Is.Null);
        Assert.That(OpenTrade().Sell(2, 1, cargo), Is.Null);
    }

    [TestCase(0, 100, 30)]
    [TestCase(1, 100, 30)]
    [TestCase(100, 100, 20)]
    [TestCase(400, 100, 10)]
    [TestCase(900, 1_000, 0)]
    [TestCase(900, 3_000, 1)]
    [TestCase(10_000, 100_000, 10)]
    public void The_sale_tax_per_item_follows_the_server_formula(int taxPoints, int price, int expected)
    {
        var permit = taxPoints == 0 ? null : new CommercePermit(1, taxPoints);

        Assert.That(SaleTax.PerItem(price, permit), Is.EqualTo(expected));
    }

    [Test]
    public void The_commerce_permit_is_the_first_bag_item_of_the_permit_item_type()
    {
        var inventory = BuildInventory(new BagSlot(0, BuildItem(RumId)),
            new BagSlot(3, BuildItem(PermitId) with { Energy = 4, MaxEnergy = 250 }),
            new BagSlot(5, BuildItem(PermitId) with { Energy = 9, MaxEnergy = 900 }));

        Assert.That(CommercePermit.Find(inventory, Items), Is.EqualTo(new CommercePermit(4, 250)));
        Assert.That(CommercePermit.Find(BuildInventory(new BagSlot(0, BuildItem(RumId))), Items), Is.Null);
    }

    [Test]
    public void A_trade_closes_when_the_player_walks_away_from_the_npc()
    {
        var trade = OpenTrade();

        Assert.That(trade.CloseByDistance(Vector2.Zero, new Vector2(1, 1)), Is.False);
        Assert.That(trade.CloseByDistance(Vector2.Zero, new Vector2(100, 100)), Is.True);
        Assert.That(trade.IsOpen, Is.False);
    }

    private static SeaTradeSession OpenTrade()
    {
        var trade = new SeaTradeSession();

        trade.Open(new SeaTradeOpenedEvent(NpcId, ShipId, new SeaTradeItems([Silk, Spice, Cannon],
            [new SeaTradeItem(RumId, 0, 90, 0), null, new SeaTradeItem(SilkId, 0, 120, 0)])),
            "Trader - Chiroro", "Probe6");

        return trade;
    }

    private static ShipCargo BuildCargo(params BagSlot[] slots)
    {
        var cargo = new ShipCargo(ShipId);

        cargo.Change(new BagSync(CargoCapacity, slots));

        return cargo;
    }

    private static CharacterInventory BuildInventory(params BagSlot[] slots)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId, "T1");

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player,
            new BagSync(24, slots), false, new BagItem?[CharacterInventory.EquipmentSlotCount], [],
            player.WorldId));
    }

    private static BagItem BuildItem(int itemId, int count = 1)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }
}
