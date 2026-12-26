using System;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Inventory;

public static class ItemStacking
{
    public static int MeasureRoom(BagItem? held, BagItem moved, ItemTable items)
    {
        var stackLimit = items.TryGetById(moved.ItemId, out var item) ? Math.Max(1, item.MaxStackSize) : 1;

        if (held == null)
        {
            return stackLimit;
        }

        return CanStack(held, moved) ? Math.Max(0, stackLimit - held.Count) : 0;
    }

    private static bool CanStack(BagItem held, BagItem moved)
    {
        return held.ItemId == moved.ItemId && held.Expiration == 0 && moved.Expiration == 0
               && held.IsTradable == moved.IsTradable;
    }
}
