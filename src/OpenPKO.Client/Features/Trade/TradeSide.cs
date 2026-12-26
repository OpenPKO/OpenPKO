using System.Collections.Generic;

namespace OpenPKO.Client.Features.Trade;

public class TradeSide
{
    private readonly TradeItem?[] _items = new TradeItem?[TradeSession.SlotCount];

    public IReadOnlyList<TradeItem?> Items => _items;

    public long Gold { get; private set; }

    public bool IsLocked { get; private set; }

    public bool IsConfirmed { get; private set; }

    public int ItemCount
    {
        get
        {
            var count = 0;

            foreach (var item in _items)
            {
                count += item != null ? 1 : 0;
            }

            return count;
        }
    }

    public static bool IsSlot(int tradeSlot)
    {
        return tradeSlot is >= 0 and < TradeSession.SlotCount;
    }

    public void SetItem(int tradeSlot, TradeItem? item)
    {
        _items[tradeSlot] = item;
    }

    public void SetGold(long gold)
    {
        Gold = gold;
    }

    public void Lock()
    {
        IsLocked = true;
    }

    public void Confirm()
    {
        IsConfirmed = true;
    }

    public void Clear()
    {
        System.Array.Clear(_items);
        Gold = 0;
        IsLocked = false;
        IsConfirmed = false;
    }
}
