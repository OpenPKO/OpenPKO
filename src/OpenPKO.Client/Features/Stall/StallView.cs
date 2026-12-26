using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.Messages.Stall.Data;
using OpenPKO.Client.Messages.Stall.Events;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Stall;

public class StallView
{
    public const int SlotCount = 18;

    private readonly StallItem?[] _items = new StallItem?[SlotCount];

    public bool IsOpen { get; private set; }

    public uint SellerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public IReadOnlyList<StallItem?> Items => _items;

    public void Open(StallShownEvent shown)
    {
        ArgumentNullException.ThrowIfNull(shown);

        Array.Clear(_items);

        foreach (var item in shown.Items)
        {
            if (IsSlot(item.Slot))
            {
                _items[item.Slot] = item;
            }
        }

        SellerId = shown.SellerId;
        Name = shown.Name;
        IsOpen = true;
    }

    public bool Sell(StallItemSoldEvent sold)
    {
        ArgumentNullException.ThrowIfNull(sold);

        if (!IsOpen || sold.SellerId != SellerId || !IsSlot(sold.Slot) || _items[sold.Slot] is not { } item)
        {
            return false;
        }

        _items[sold.Slot] = sold.Count >= item.Count ? null : item with { Count = item.Count - sold.Count };

        return true;
    }

    public StallBuyStep Buy(int slot, int count, int bagSlot)
    {
        if (!IsOpen || !IsSlot(slot) || _items[slot] is not { } item)
        {
            return new StallBuyStep(new LocalizedText("stall.buy.sold"));
        }

        if (count < 1)
        {
            return new StallBuyStep(new LocalizedText("stall.count.too-low"));
        }

        return new StallBuyStep(Command: new BuyStallItemCommand(SellerId, slot, Math.Min(count, item.Count), bagSlot));
    }

    public bool CloseFor(uint sellerId)
    {
        if (!IsOpen || sellerId != SellerId)
        {
            return false;
        }

        Close();

        return true;
    }

    public void Close()
    {
        Array.Clear(_items);
        IsOpen = false;
        SellerId = 0;
        Name = string.Empty;
    }

    private static bool IsSlot(int slot)
    {
        return slot is >= 0 and < SlotCount;
    }
}
