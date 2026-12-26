using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Bag;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Storage.Data;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Storage;

public class ItemStorageTests
{
    private const uint PlayerId = 12;

    private const int BagCapacity = 24;

    private const int AppleId = 3_000;

    private const int SwordId = 289;

    private const int AppleStackLimit = 99;

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = AppleId, Name = "Apple", TypeId = 31, MaxStackSize = AppleStackLimit },
        new ItemEntry { Id = SwordId, Name = "Short Sword", TypeId = 1, MaxStackSize = 1 },
    ]);

    [Test]
    public void An_initial_sync_replaces_the_contents_and_the_capacity()
    {
        var storage = BuildStorage(48, new BagSlot(0, BuildItem(SwordId)), new BagSlot(9, BuildItem(AppleId, 5)));

        storage.Change(new BagSync(24, [new BagSlot(2, BuildItem(AppleId, 40))]));

        Assert.That(storage.Capacity, Is.EqualTo(24));
        Assert.That(storage.UsedSlotCount, Is.EqualTo(1));
        Assert.That(storage.Slots[0], Is.Null);
        Assert.That(storage.Slots[2]?.Count, Is.EqualTo(40));
        Assert.That(storage.Slots, Has.Count.EqualTo(48));
    }

    [Test]
    public void Another_sync_changes_only_the_named_slots()
    {
        var storage = BuildStorage(24, new BagSlot(0, BuildItem(SwordId)), new BagSlot(1, BuildItem(AppleId, 5)));

        storage.Change(new BagSync(null, [new BagSlot(1, null), new BagSlot(3, BuildItem(AppleId, 7))])
        {
            Type = BagSyncType.Bank,
        });

        Assert.That(storage.Capacity, Is.EqualTo(24));
        Assert.That(storage.Slots.Take(4).Select(item => item?.ItemId),
            Is.EqualTo(new int?[] { SwordId, null, null, AppleId }));
    }

    [Test]
    public void A_sync_of_a_slot_past_the_48_slots_is_dropped()
    {
        var storage = BuildStorage(60, new BagSlot(48, BuildItem(SwordId)));

        Assert.That(storage.Capacity, Is.EqualTo(48));
        Assert.That(storage.UsedSlotCount, Is.Zero);
    }

    [TestCase(40)]
    [TestCase(5)]
    public void A_deposit_moves_the_count_from_the_bag_slot_to_the_chosen_slot(int count)
    {
        var move = BuildStorage(24).Deposit(4, count, 2, BuildInventory(new BagSlot(4, BuildItem(AppleId, 40))), Items,
            out var failure);

        Assert.That(move, Is.EqualTo(new StorageMove(StorageSide.Bag, 4, count, StorageSide.Storage, 2)));
        Assert.That(failure, Is.Null);
    }

    [TestCase(40)]
    [TestCase(5)]
    public void A_withdrawal_moves_the_count_from_the_slot_to_the_chosen_bag_slot(int count)
    {
        var move = BuildStorage(24, new BagSlot(4, BuildItem(AppleId, 40))).Withdraw(4, count, 2, BuildInventory(),
            Items, out var failure);

        Assert.That(move, Is.EqualTo(new StorageMove(StorageSide.Storage, 4, count, StorageSide.Bag, 2)));
        Assert.That(failure, Is.Null);
    }

    [Test]
    public void A_move_with_no_chosen_slot_leaves_the_target_to_the_server()
    {
        var storage = BuildStorage(24, new BagSlot(0, BuildItem(SwordId)));
        var inventory = BuildInventory(new BagSlot(0, BuildItem(SwordId)));

        var deposit = storage.Deposit(0, 1, null, inventory, Items, out _);
        var withdrawal = storage.Withdraw(0, 1, null, inventory, Items, out _);

        Assert.That(deposit, Is.EqualTo(new StorageMove(StorageSide.Bag, 0, 1, StorageSide.Storage, null)));
        Assert.That(withdrawal, Is.EqualTo(new StorageMove(StorageSide.Storage, 0, 1, StorageSide.Bag, null)));
    }

    [Test]
    public void A_move_inside_the_storage_has_the_count_0()
    {
        var storage = BuildStorage(24, new BagSlot(4, BuildItem(AppleId, 40)), new BagSlot(5, BuildItem(SwordId)));

        var toFreeSlot = storage.Rearrange(4, 7, BuildInventory(), out _);
        var toOtherItem = storage.Rearrange(4, 5, BuildInventory(), out var failure);

        Assert.That(toFreeSlot, Is.EqualTo(new StorageMove(StorageSide.Storage, 4, 0, StorageSide.Storage, 7)));
        Assert.That(toOtherItem, Is.EqualTo(new StorageMove(StorageSide.Storage, 4, 0, StorageSide.Storage, 5)));
        Assert.That(failure, Is.Null);
    }

    [TestCase(4, 4)]
    [TestCase(5, 6)]
    [TestCase(4, 24)]
    [TestCase(24, 4)]
    [TestCase(-1, 4)]
    [TestCase(4, -1)]
    public void A_move_inside_the_storage_needs_an_item_and_another_slot_inside_the_capacity(int source,
        int destination)
    {
        var storage = BuildStorage(24, new BagSlot(4, BuildItem(AppleId, 40)));

        Assert.That(storage.Rearrange(source, destination, BuildInventory(), out _), Is.Null);
    }

    [TestCase(4, 0, 2)]
    [TestCase(4, 41, 2)]
    [TestCase(5, 1, 2)]
    [TestCase(4, 1, 24)]
    [TestCase(-1, 1, 2)]
    public void A_move_to_the_other_side_needs_an_item_its_count_and_a_slot_inside_the_capacity(int source, int count,
        int destination)
    {
        var slot = new BagSlot(4, BuildItem(AppleId, 40));

        Assert.That(BuildStorage(24).Deposit(source, count, destination, BuildInventory(slot), Items,
            out var depositFailure), Is.Null);
        Assert.That(BuildStorage(24, slot).Withdraw(source, count, destination, BuildInventory(), Items,
            out var withdrawalFailure), Is.Null);
        Assert.That(depositFailure, Is.Null);
        Assert.That(withdrawalFailure, Is.Null);
    }

    [Test]
    public void A_locked_bag_stops_each_move_with_a_failure()
    {
        var slot = new BagSlot(0, BuildItem(AppleId, 40));
        var storage = BuildStorage(24, slot);
        var inventory = BuildInventory(slot);

        inventory.ChangeBagLock(new BagLockReportedEvent(true));

        Assert.That(storage.CanMoveFrom(0, inventory), Is.False);
        Assert.That(storage.Deposit(0, 40, 2, inventory, Items, out var depositFailure), Is.Null);
        Assert.That(storage.Withdraw(0, 40, 2, inventory, Items, out var withdrawalFailure), Is.Null);
        Assert.That(storage.Rearrange(0, 2, inventory, out var rearrangeFailure), Is.Null);
        Assert.That(new[] { depositFailure, withdrawalFailure, rearrangeFailure },
            Is.All.EqualTo(StorageMoveFailure.BagLocked));
    }

    [Test]
    public void While_the_client_sorts_the_bag_no_item_moves_and_there_is_no_failure()
    {
        var storage = BuildStorage(24, new BagSlot(0, BuildItem(AppleId, 40)));
        var inventory = BuildInventory(new BagSlot(0, BuildItem(SwordId)), new BagSlot(1, BuildItem(AppleId, 40)));

        inventory.SortBag(BagSortKey.Name, Items);

        Assert.That(inventory.IsSortingBag, Is.True);
        Assert.That(storage.CanMoveFrom(0, inventory), Is.False);
        Assert.That(storage.Deposit(0, 1, 2, inventory, Items, out var depositFailure), Is.Null);
        Assert.That(storage.Withdraw(0, 40, 2, inventory, Items, out var withdrawalFailure), Is.Null);
        Assert.That(storage.Rearrange(0, 2, inventory, out var rearrangeFailure), Is.Null);
        Assert.That(new[] { depositFailure, withdrawalFailure, rearrangeFailure }, Is.All.Null);
    }

    [Test]
    public void A_move_with_no_room_for_any_part_of_the_stack_is_refused()
    {
        var apples = new BagSlot(0, BuildItem(AppleId, 40));

        Assert.That(BuildStorage(24, Fill(24)).Deposit(0, 40, 2, BuildInventory(apples), Items,
            out var depositFailure), Is.Null);
        Assert.That(BuildStorage(24, apples).Withdraw(0, 40, 2, BuildInventory(Fill(BagCapacity)), Items,
            out var withdrawalFailure), Is.Null);
        Assert.That(depositFailure, Is.EqualTo(StorageMoveFailure.StorageFull));
        Assert.That(withdrawalFailure, Is.EqualTo(StorageMoveFailure.BagFull));
    }

    [Test]
    public void A_move_goes_out_when_only_a_part_of_the_stack_fits()
    {
        var apples = new BagSlot(0, BuildItem(AppleId, 40));
        var nearlyFull = Fill(23).Append(new BagSlot(23, BuildItem(AppleId, AppleStackLimit - 1))).ToArray();

        Assert.That(BuildStorage(24, nearlyFull).Deposit(0, 40, 2, BuildInventory(apples), Items, out _)?.Count,
            Is.EqualTo(40));
        Assert.That(BuildStorage(24, apples).Withdraw(0, 40, 2, BuildInventory(nearlyFull), Items, out _)?.Count,
            Is.EqualTo(40));
    }

    [TestCase(0, 0, true, true, true)]
    [TestCase(0, 0, false, false, true)]
    [TestCase(1_800_000_000, 0, true, true, false)]
    [TestCase(0, 1_800_000_000, true, true, false)]
    [TestCase(0, 0, false, true, false)]
    [TestCase(0, 0, true, false, false)]
    public void A_stack_takes_an_item_only_with_no_expiration_and_the_same_tradable_flag(int movedExpiration,
        int heldExpiration, bool isMovedTradable, bool isHeldTradable, bool isTaken)
    {
        var moved = new BagSlot(0,
            BuildItem(AppleId, 5) with { Expiration = movedExpiration, IsTradable = isMovedTradable });
        var held = BuildItem(AppleId, 5) with { Expiration = heldExpiration, IsTradable = isHeldTradable };
        var filled = Fill(23).Append(new BagSlot(23, held)).ToArray();

        var deposit = BuildStorage(24, filled).Deposit(0, 5, 23, BuildInventory(moved), Items, out _);
        var withdrawal = BuildStorage(24, moved).Withdraw(0, 5, 23, BuildInventory(filled), Items, out _);

        Assert.That(deposit != null, Is.EqualTo(isTaken));
        Assert.That(withdrawal != null, Is.EqualTo(isTaken));
    }

    private static ItemStorage BuildStorage(int capacity, params BagSlot[] slots)
    {
        var storage = new ItemStorage();

        storage.Change(new BagSync(capacity, slots));

        return storage;
    }

    private static BagSlot[] Fill(int count)
    {
        return Enumerable.Range(0, count).Select(slot => new BagSlot(slot, BuildItem(SwordId))).ToArray();
    }

    private static CharacterInventory BuildInventory(params BagSlot[] slots)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId, "T1");

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player,
            new BagSync(BagCapacity, slots), false, new BagItem?[CharacterInventory.EquipmentSlotCount], [],
            player.WorldId));
    }

    private static BagItem BuildItem(int itemId, int count = 1)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }
}
