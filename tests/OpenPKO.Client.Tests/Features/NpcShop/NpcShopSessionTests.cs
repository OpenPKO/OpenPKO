using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.NpcShop;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.NpcShop.Data;
using OpenPKO.Client.Messages.NpcShop.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.NpcShop;

public class NpcShopSessionTests
{
    private const uint PlayerId = 12;

    private const uint NpcId = 42;

    private const int BagCapacity = 24;

    private const int AppleId = 3_000;

    private const int CutlassId = 289;

    private const int BarrelId = 3_100;

    private const int FreeAppleId = 3_200;

    private const int OtherPageIndex = 1;

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = AppleId, Name = "Apple", TypeId = 31, MaxStackSize = 99, Price = 10 },
        new ItemEntry { Id = CutlassId, Name = "Sturdy Cutlass", TypeId = 1, MaxStackSize = 1, Price = 2_480 },
        new ItemEntry { Id = BarrelId, Name = "Barrel", TypeId = 31, MaxStackSize = 1_000, Price = 1 },
        new ItemEntry { Id = FreeAppleId, Name = "Free Apple", TypeId = 31, MaxStackSize = 99, Price = 0 },
    ]);

    [Test]
    public void An_opened_shop_has_the_pages_with_items_in_the_order_weapons_armor_other()
    {
        var shop = new NpcShopSession();

        shop.Open(new NpcShopOpenedEvent(NpcId, [
            new NpcShopPage(NpcShopPageKind.Other, [AppleId]),
            new NpcShopPage(NpcShopPageKind.Armor, []),
            new NpcShopPage(NpcShopPageKind.Weapons, [CutlassId]),
            new NpcShopPage(NpcShopPageKind.Synthesis, [AppleId]),
        ]), "Trader - Marcus");

        Assert.That(shop.IsOpen, Is.True);
        Assert.That(shop.NpcId, Is.EqualTo(NpcId));
        Assert.That(shop.NpcName, Is.EqualTo("Marcus"));
        Assert.That(shop.NpcRole, Is.EqualTo("Trader"));
        Assert.That(shop.Pages.Select(page => page.Kind),
            Is.EqualTo(new[] { NpcShopPageKind.Weapons, NpcShopPageKind.Other }));
        Assert.That(shop.SelectedPage?.Kind, Is.EqualTo(NpcShopPageKind.Weapons));
    }

    [Test]
    public void A_selected_page_shows_its_shop_items()
    {
        var shop = OpenShop(0);

        shop.SelectPage(OtherPageIndex);

        Assert.That(shop.SelectedPage?.Kind, Is.EqualTo(NpcShopPageKind.Other));
        Assert.That(shop.SelectedPage?.ItemIds, Is.EqualTo(new int?[] { AppleId, BarrelId, FreeAppleId }));
    }

    [TestCase(12_345, 99)]
    [TestCase(305, 30)]
    public void The_largest_buy_count_is_the_lowest_of_gold_by_price_and_the_stack_limit(long gold, int expected)
    {
        var buy = OpenShop().PrepareBuy(OtherPage(AppleId), null, BuildInventory(), Items, gold, out var failure);

        Assert.That(buy?.MaximumCount, Is.EqualTo(expected));
        Assert.That(failure, Is.Null);
    }

    [Test]
    public void The_largest_buy_count_is_at_most_255_because_the_request_count_is_one_byte()
    {
        var buy = OpenShop().PrepareBuy(OtherPage(BarrelId), null, BuildInventory(), Items, 1_000_000, out _);

        Assert.That(buy?.MaximumCount, Is.EqualTo(255));
    }

    [Test]
    public void Shop_items_with_no_price_have_no_gold_limit()
    {
        var buy = OpenShop().PrepareBuy(OtherPage(FreeAppleId), null, BuildInventory(), Items, 0, out var failure);

        Assert.That(buy?.MaximumCount, Is.EqualTo(99));
        Assert.That(failure, Is.Null);
    }

    [Test]
    public void The_largest_buy_count_is_at_most_the_room_in_the_bag()
    {
        var inventory = BuildFullInventoryExcept(new BagSlot(5, BuildItem(AppleId, 90)));

        var buy = OpenShop().PrepareBuy(OtherPage(AppleId), null, inventory, Items, 12_345, out _);

        Assert.That(buy?.MaximumCount, Is.EqualTo(9));
        Assert.That(buy?.BagSlot, Is.EqualTo(5));
    }

    [Test]
    public void A_buy_with_no_drop_goes_to_the_first_stack_of_the_same_item_that_has_room()
    {
        var inventory = BuildInventory(new BagSlot(1, BuildItem(AppleId, 99)), new BagSlot(3, BuildItem(AppleId, 4)));

        var buy = OpenShop().PrepareBuy(OtherPage(AppleId), null, inventory, Items, 12_345, out _);

        Assert.That(buy?.BagSlot, Is.EqualTo(3));
    }

    [Test]
    public void A_buy_with_no_drop_and_no_stack_goes_to_the_first_free_slot()
    {
        var inventory = BuildInventory(new BagSlot(0, BuildItem(CutlassId)), new BagSlot(1, BuildItem(AppleId, 4)));

        var buy = OpenShop(0).PrepareBuy(0, null, inventory, Items, 12_345, out _);

        Assert.That(buy?.BagSlot, Is.EqualTo(2));
        Assert.That(buy?.MaximumCount, Is.EqualTo(1));
    }

    [Test]
    public void A_buy_dropped_on_a_bag_slot_that_takes_the_shop_item_goes_to_that_slot()
    {
        var inventory = BuildInventory(new BagSlot(3, BuildItem(AppleId, 4)));

        var buy = OpenShop().PrepareBuy(OtherPage(AppleId), 10, inventory, Items, 12_345, out _);

        Assert.That(buy?.BagSlot, Is.EqualTo(10));
    }

    [Test]
    public void A_bag_slot_takes_a_shop_item_when_it_is_free_or_holds_a_stack_of_the_same_item_with_room()
    {
        var inventory = BuildInventory(new BagSlot(1, BuildItem(AppleId, 99)), new BagSlot(2, BuildItem(AppleId, 4)),
            new BagSlot(3, BuildItem(CutlassId)));
        var apple = Items[AppleId];
        var cutlass = Items[CutlassId];

        Assert.That(inventory.CanAddToBagSlot(0, apple, Items), Is.True);
        Assert.That(inventory.CanAddToBagSlot(1, apple, Items), Is.False);
        Assert.That(inventory.CanAddToBagSlot(2, apple, Items), Is.True);
        Assert.That(inventory.CanAddToBagSlot(3, cutlass, Items), Is.False);
        Assert.That(inventory.CanAddToBagSlot(BagCapacity, apple, Items), Is.False);
    }

    [Test]
    public void A_buy_that_the_player_cannot_pay_for_is_refused_for_gold()
    {
        var buy = OpenShop(0).PrepareBuy(0, null, BuildInventory(), Items, 2_479, out var failure);

        Assert.That(failure, Is.EqualTo(BuyFailure.NotEnoughGold));
    }

    [Test]
    public void A_buy_into_a_full_bag_is_refused_for_room()
    {
        var buy = OpenShop().PrepareBuy(OtherPage(AppleId), null, BuildFullInventoryExcept(), Items, 12_345,
            out var failure);

        Assert.That(failure, Is.EqualTo(BuyFailure.BagFull));
    }

    [Test]
    public void A_buy_command_carries_the_page_the_index_the_bag_slot_and_the_count()
    {
        var shop = OpenShop();

        var command = shop.Buy(1, 7, 5);

        Assert.That(command?.NpcId, Is.EqualTo(NpcId));
        Assert.That(command?.Page, Is.EqualTo(NpcShopPageKind.Other));
        Assert.That(command?.Index, Is.EqualTo(1));
        Assert.That(command?.BagSlot, Is.EqualTo(7));
        Assert.That(command?.Count, Is.EqualTo(5));
    }

    [TestCase(0)]
    [TestCase(256)]
    public void A_buy_command_needs_a_count_from_1_to_255(int count)
    {
        Assert.That(OpenShop().Buy(0, 7, count), Is.Null);
    }

    [Test]
    public void A_sale_starts_at_the_full_stack_and_pays_half_the_item_price()
    {
        var inventory = BuildInventory(new BagSlot(4, BuildItem(AppleId, 16)));

        var sale = OpenShop().PrepareSale(4, inventory, Items);

        Assert.That(sale?.Item.Id, Is.EqualTo(AppleId));
        Assert.That(sale?.MaximumCount, Is.EqualTo(16));
        Assert.That(sale?.PricePerItem, Is.EqualTo(5));
    }

    [Test]
    public void A_sale_of_a_larger_stack_starts_at_255_because_the_request_count_is_one_byte()
    {
        var inventory = BuildInventory(new BagSlot(4, BuildItem(BarrelId, 300)));

        var sale = OpenShop().PrepareSale(4, inventory, Items);

        Assert.That(sale?.MaximumCount, Is.EqualTo(255));
    }

    [Test]
    public void A_sale_of_an_empty_slot_has_no_plan()
    {
        Assert.That(OpenShop().PrepareSale(4, BuildInventory(), Items), Is.Null);
    }

    [Test]
    public void A_sale_command_carries_the_bag_slot_and_the_count()
    {
        var inventory = BuildInventory(new BagSlot(4, BuildItem(AppleId, 16)));

        var command = OpenShop().Sell(4, 12, inventory);

        Assert.That(command?.NpcId, Is.EqualTo(NpcId));
        Assert.That(command?.BagSlot, Is.EqualTo(4));
        Assert.That(command?.Count, Is.EqualTo(12));
    }

    [Test]
    public void A_sale_command_needs_a_count_up_to_the_stack()
    {
        var inventory = BuildInventory(new BagSlot(4, BuildItem(AppleId, 16)));

        Assert.That(OpenShop().Sell(4, 17, inventory), Is.Null);
    }

    [Test]
    public void A_shop_closes_when_the_player_moves_away_from_the_npc()
    {
        var shop = OpenShop();

        Assert.That(shop.CloseByDistance(new Vector2(1f, 1f), new Vector2(2f, 2f)), Is.False);
        Assert.That(shop.CloseByDistance(new Vector2(1f, 1f), new Vector2(9f, 1f)), Is.True);
        Assert.That(shop.IsOpen, Is.False);
    }

    private static int OtherPage(int itemId)
    {
        return new[] { AppleId, BarrelId, FreeAppleId }.ToList().IndexOf(itemId);
    }

    private static NpcShopSession OpenShop(int page = OtherPageIndex)
    {
        var shop = new NpcShopSession();

        shop.Open(new NpcShopOpenedEvent(NpcId, [
            new NpcShopPage(NpcShopPageKind.Weapons, [CutlassId]),
            new NpcShopPage(NpcShopPageKind.Other, [AppleId, BarrelId, FreeAppleId]),
        ]), "Trader - Marcus");
        shop.SelectPage(page);

        return shop;
    }

    private static CharacterInventory BuildInventory(params BagSlot[] slots)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId, "T1");

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player,
            new BagSync(BagCapacity, slots), false, new BagItem?[CharacterInventory.EquipmentSlotCount], [],
            player.WorldId));
    }

    private static CharacterInventory BuildFullInventoryExcept(params BagSlot[] slots)
    {
        var filled = Enumerable.Range(0, BagCapacity)
            .Where(slot => slots.All(kept => kept.Index != slot))
            .Select(slot => new BagSlot(slot, BuildItem(CutlassId)));

        return BuildInventory(filled.Concat(slots).ToArray());
    }

    private static BagItem BuildItem(int itemId, int count = 1)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }
}
