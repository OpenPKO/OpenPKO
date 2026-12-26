using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Storage.Data;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Storage;

public class ItemStorage
{
    public const int SlotCount = 48;

    private const int RearrangeCount = 0;

    private readonly BagItem?[] _slots = new BagItem?[SlotCount];

    public IReadOnlyList<BagItem?> Slots => _slots;

    public int Capacity { get; private set; }

    public int UsedSlotCount => UsableSlots.Count(slot => _slots[slot] != null);

    private IEnumerable<int> UsableSlots => Enumerable.Range(0, Capacity);

    public void Change(BagSync sync)
    {
        if (sync.Type == BagSyncType.Initial)
        {
            Clear();
            Capacity = Math.Clamp(sync.Capacity ?? 0, 0, SlotCount);
        }

        foreach (var slot in sync.Slots)
        {
            if (slot.Index is < 0 or >= SlotCount)
            {
                Log.Warning($"the storage has {SlotCount} slots and the server filled slot {slot.Index}");

                continue;
            }

            _slots[slot.Index] = slot.Item;
        }
    }

    public void Clear()
    {
        Array.Clear(_slots);
        Capacity = 0;
    }

    public bool IsUsableSlot(int slot)
    {
        return slot >= 0 && slot < Capacity;
    }

    public bool CanMoveFrom(int slot, CharacterInventory inventory)
    {
        return inventory.CanChangeBag && IsUsableSlot(slot) && _slots[slot] != null;
    }

    public StorageMove? Deposit(int bagSlot, int count, int? slot, CharacterInventory inventory, ItemTable items,
        out StorageMoveFailure? failure)
    {
        failure = FindBagFailure(inventory);

        if (!inventory.CanMoveBagItemFrom(bagSlot) || !IsCountOf(inventory.Bag[bagSlot]!, count)
            || (slot is { } chosen && !IsUsableSlot(chosen)))
        {
            return null;
        }

        if (MeasureRoomFor(inventory.Bag[bagSlot]!, items) == 0)
        {
            failure = StorageMoveFailure.StorageFull;

            return null;
        }

        return new StorageMove(StorageSide.Bag, bagSlot, count, StorageSide.Storage, slot);
    }

    public StorageMove? Withdraw(int slot, int count, int? bagSlot, CharacterInventory inventory, ItemTable items,
        out StorageMoveFailure? failure)
    {
        failure = FindBagFailure(inventory);

        if (!CanMoveFrom(slot, inventory) || !IsCountOf(_slots[slot]!, count)
            || (bagSlot is { } chosen && !inventory.IsUsableBagSlot(chosen)))
        {
            return null;
        }

        if (inventory.RoomInBagFor(_slots[slot]!, items) == 0)
        {
            failure = StorageMoveFailure.BagFull;

            return null;
        }

        return new StorageMove(StorageSide.Storage, slot, count, StorageSide.Bag, bagSlot);
    }

    public StorageMove? Rearrange(int source, int destination, CharacterInventory inventory,
        out StorageMoveFailure? failure)
    {
        failure = FindBagFailure(inventory);

        return CanMoveFrom(source, inventory) && source != destination && IsUsableSlot(destination)
            ? new StorageMove(StorageSide.Storage, source, RearrangeCount, StorageSide.Storage, destination)
            : null;
    }

    private int MeasureRoomFor(BagItem item, ItemTable items)
    {
        return UsableSlots.Sum(slot => ItemStacking.MeasureRoom(_slots[slot], item, items));
    }

    private static StorageMoveFailure? FindBagFailure(CharacterInventory inventory)
    {
        return inventory.IsBagLocked ? StorageMoveFailure.BagLocked : null;
    }

    private static bool IsCountOf(BagItem stack, int count)
    {
        return count >= 1 && count <= stack.Count;
    }
}
