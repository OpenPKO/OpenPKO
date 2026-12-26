using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Ships;

public class ShipCargo
{
    public const int MaxSlotCount = 255;

    private BagItem?[] _items = [];

    private bool _isCapacityKnown;

    public ShipCargo(uint shipId)
    {
        ShipId = shipId;
    }

    public uint ShipId { get; }

    public int Capacity { get; private set; }

    public IReadOnlyList<BagItem?> Items => _items;

    public int UsedCount => _items.Take(Capacity).Count(item => item != null);

    public void Change(BagSync sync)
    {
        if (sync.Capacity is { } capacity)
        {
            Capacity = Math.Min(capacity, MaxSlotCount);
            _isCapacityKnown = true;
        }

        foreach (var slot in sync.Slots)
        {
            if (slot.Index < 0 || slot.Index >= MaxSlotCount)
            {
                Log.Warning($"the cargo of ship {ShipId} has at most {MaxSlotCount} slots and the server filled "
                            + $"slot {slot.Index}");

                continue;
            }

            if (slot.Index >= _items.Length)
            {
                Array.Resize(ref _items, slot.Index + 1);
            }

            _items[slot.Index] = slot.Item;
        }
    }

    public void UseCapacityIfUnknown(int capacity)
    {
        if (!_isCapacityKnown)
        {
            Capacity = Math.Clamp(capacity, 0, MaxSlotCount);
        }
    }

    public BagItem? ItemAt(int slot)
    {
        return slot >= 0 && slot < _items.Length ? _items[slot] : null;
    }

    public bool CanMoveItemFrom(int slot)
    {
        return IsUsableSlot(slot) && ItemAt(slot) != null;
    }

    public bool CanMoveItem(int source, int destination)
    {
        return CanMoveItemFrom(source) && source != destination && IsUsableSlot(destination);
    }

    public MoveBagItemCommand? MoveItem(int source, int destination)
    {
        return CanMoveItem(source, destination)
            ? new MoveBagItemCommand(ShipId, source, ItemAt(source)!.Count, destination)
            : null;
    }

    public bool CanSplitItem(int source, int destination)
    {
        return CanMoveItem(source, destination) && ItemAt(source) is { Count: > 1 } stack
            && (ItemAt(destination) is not { } target || target.ItemId == stack.ItemId);
    }

    public MoveBagItemCommand? SplitItem(int source, int count, int destination)
    {
        return CanSplitItem(source, destination) && count >= 1 && count < ItemAt(source)!.Count
            ? new MoveBagItemCommand(ShipId, source, count, destination)
            : null;
    }

    public bool CanThrowItem(int source, ItemTable items)
    {
        return CanMoveItemFrom(source) && items.TryGetById(ItemAt(source)!.ItemId, out var item)
            && !ItemTooltipMapper.RestrictionsOf(item, ItemAt(source)!).HasFlag(ItemRestrictions.Throw);
    }

    public ThrowBagItemCommand? ThrowItem(int source, int count, Vector2 dropPosition, ItemTable items)
    {
        return CanThrowItem(source, items) && count >= 1 && count <= ItemAt(source)!.Count
            ? new ThrowBagItemCommand(ShipId, source, count, dropPosition)
            : null;
    }

    public bool CanAddToSlot(int destination, ItemEntry item)
    {
        return IsUsableSlot(destination) && RoomInSlotFor(destination, item) > 0;
    }

    public int RoomFor(ItemEntry item)
    {
        return UsableSlots.Sum(slot => RoomInSlotFor(slot, item));
    }

    public int? FindSlotFor(ItemEntry item)
    {
        var slots = UsableSlots.Where(slot => CanAddToSlot(slot, item)).ToList();

        return slots.Where(slot => ItemAt(slot) != null).Concat(slots).Select(slot => (int?)slot).FirstOrDefault();
    }

    private IEnumerable<int> UsableSlots => Enumerable.Range(0, Capacity);

    private bool IsUsableSlot(int slot)
    {
        return slot >= 0 && slot < Capacity;
    }

    private int RoomInSlotFor(int slot, ItemEntry item)
    {
        var stackLimit = Math.Max(1, item.MaxStackSize);

        return ItemAt(slot) switch
        {
            null => stackLimit,
            { } stack when stack.ItemId == item.Id => Math.Max(0, stackLimit - stack.Count),
            _ => 0,
        };
    }
}
