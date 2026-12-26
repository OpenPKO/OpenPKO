using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.Messages.Stall.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Stall;

public class StallSetup
{
    public const int SlotsPerLevel = 6;

    public const int NameLengthLimit = 32;

    private const long TotalPriceLimit = 1_000_000_000;

    private StallSetupItem?[] _items = [];

    public bool IsActive { get; private set; }

    public bool IsOpen { get; private set; }

    public IReadOnlyList<StallSetupItem?> Items => _items;

    public IReadOnlyCollection<int> UsedBagSlots =>
        _items.OfType<StallSetupItem>().Select(item => item.BagSlot).ToHashSet();

    public static LocalizedText? CheckItem(int count, long price)
    {
        if (count < 1)
        {
            return new LocalizedText("stall.count.too-low");
        }

        if (price < 1)
        {
            return new LocalizedText("stall.price.too-low");
        }

        return count * price >= TotalPriceLimit ? new LocalizedText("stall.price.total-too-high") : null;
    }

    public void Begin(int level)
    {
        _items = new StallSetupItem?[Math.Max(level, 0) * SlotsPerLevel];
        IsActive = true;
        IsOpen = false;
    }

    public bool CanPut(int slot, int bagSlot, BagItem item, ItemEntry entry)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(entry);

        return IsActive && !IsOpen && IsSlot(slot) && item.IsValid && entry.CanTrade
               && !UsedBagSlots.Contains(bagSlot);
    }

    public void Put(int slot, int bagSlot, BagItem item, int count, long price)
    {
        if (IsActive && !IsOpen && IsSlot(slot))
        {
            _items[slot] = new StallSetupItem(bagSlot, item, count, price);
        }
    }

    public bool Take(int slot)
    {
        if (IsOpen || !IsSlot(slot) || _items[slot] == null)
        {
            return false;
        }

        _items[slot] = null;

        return true;
    }

    public StallSetupStep SetUp(string name, NameFilterTable nameFilter)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(nameFilter);

        if (!IsActive || IsOpen)
        {
            return StallSetupStep.None;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return new StallSetupStep(new LocalizedText("stall.name.empty"));
        }

        if (!nameFilter.IsAllowed(name))
        {
            return new StallSetupStep(new LocalizedText("stall.name.illegal"));
        }

        var items = _items
            .Select((item, slot) => item is { } filled
                ? new SetUpStallItem(slot, filled.BagSlot, filled.Count, filled.Price)
                : null)
            .OfType<SetUpStallItem>()
            .ToArray();

        return items.Length > 0 ? new StallSetupStep(Command: new SetUpStallCommand(name, items)) : StallSetupStep.None;
    }

    public bool RemoveChangedItems(IReadOnlyList<BagItem?> bag)
    {
        ArgumentNullException.ThrowIfNull(bag);

        if (IsOpen)
        {
            return false;
        }

        var isChanged = false;

        for (var slot = 0; slot < _items.Length; slot++)
        {
            if (_items[slot] is not { } item || IsInBag(item, bag))
            {
                continue;
            }

            _items[slot] = null;
            isChanged = true;
        }

        return isChanged;
    }

    public void Open()
    {
        if (IsActive)
        {
            IsOpen = true;
        }
    }

    public StartOfflineModeCommand? StartOfflineMode()
    {
        return IsOpen ? new StartOfflineModeCommand() : null;
    }

    public bool Sell(int slot, int count)
    {
        if (!IsSlot(slot) || _items[slot] is not { } item)
        {
            return false;
        }

        _items[slot] = count >= item.Count ? null : item with { Count = item.Count - count };

        return true;
    }

    public CloseStallCommand? Close()
    {
        var wasOpen = IsOpen;

        End();

        return wasOpen ? new CloseStallCommand() : null;
    }

    public void End()
    {
        _items = [];
        IsActive = false;
        IsOpen = false;
    }

    private static bool IsInBag(StallSetupItem item, IReadOnlyList<BagItem?> bag)
    {
        return item.BagSlot >= 0 && item.BagSlot < bag.Count && bag[item.BagSlot] is { } bagItem
               && bagItem.ItemId == item.Item.ItemId && bagItem.Count >= item.Count;
    }

    private bool IsSlot(int slot)
    {
        return slot >= 0 && slot < _items.Length;
    }
}
