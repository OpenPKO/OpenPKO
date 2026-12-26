using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Features.NpcShop;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.SeaTrade.Commands;
using OpenPKO.Client.Messages.SeaTrade.Data;
using OpenPKO.Client.Messages.SeaTrade.Events;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.SeaTrade;

public class SeaTradeSession
{
    public const int MaximumRequestCount = byte.MaxValue;

    private SeaTradeItem?[] _items = [];

    private SeaTradeItem?[] _purchaseItems = [];

    public bool IsOpen { get; private set; }

    public uint NpcId { get; private set; }

    public string NpcName { get; private set; } = string.Empty;

    public uint ShipId { get; private set; }

    public string ShipName { get; private set; } = string.Empty;

    public IReadOnlyList<SeaTradeItem?> Items => _items;

    public void Open(SeaTradeOpenedEvent opened, string npcFullName, string shipName)
    {
        NpcId = opened.NpcId;
        NpcName = NpcFullName.Parse(npcFullName).Name;
        ShipId = opened.ShipId;
        ShipName = shipName;
        Load(opened.Items);
        IsOpen = true;
    }

    public void Close()
    {
        IsOpen = false;
    }

    public bool CloseByDistance(Vector2 playerPosition, Vector2? npcPosition)
    {
        if (!IsOpen || npcPosition is not { } position || NpcDialog.IsInRange(playerPosition, position))
        {
            return false;
        }

        Close();

        return true;
    }

    public bool Reset(SeaTradeItemsResetEvent reset)
    {
        if (!IsOpen || reset.NpcId != NpcId)
        {
            return false;
        }

        Load(reset.Items);

        return true;
    }

    public bool Change(SeaTradeItemChangedEvent changed)
    {
        var items = changed.List == SeaTradeList.Sale ? _items : _purchaseItems;

        if (!IsOpen || changed.NpcId != NpcId || changed.Index < 0 || changed.Index >= items.Length)
        {
            return false;
        }

        var level = items[changed.Index]?.Level ?? 0;

        items[changed.Index] = new SeaTradeItem(changed.ItemId, changed.Stock, changed.Price, level);

        return true;
    }

    public SeaTradeItem? ItemAt(int index)
    {
        return index >= 0 && index < _items.Length ? _items[index] : null;
    }

    public SeaTradeItem? PurchaseOf(int itemId)
    {
        return _purchaseItems.FirstOrDefault(item => item?.ItemId == itemId);
    }

    public bool Buys(int itemId)
    {
        return PurchaseOf(itemId) != null;
    }

    public bool CanBuyLevelOf(SeaTradeItem item, CommercePermit? permit)
    {
        return item.Level <= (permit?.Level ?? 0);
    }

    public int? SellPriceOf(int itemId, CommercePermit? permit)
    {
        return PurchaseOf(itemId) is { } purchase ? purchase.Price - SaleTax.PerItem(purchase.Price, permit) : null;
    }

    public PreparedBuy? PrepareBuy(int index, int? destination, ShipCargo cargo, ItemTable items, long gold,
        CommercePermit? permit, out SeaTradeFailure? failure)
    {
        failure = null;

        if (!IsOpen || ItemAt(index) is not { } saleItem || !items.TryGetById(saleItem.ItemId, out var item))
        {
            return null;
        }

        failure = saleItem.Stock <= 0 ? SeaTradeFailure.SoldOut
            : !CanBuyLevelOf(saleItem, permit) ? SeaTradeFailure.PermitLevelTooLow
            : gold < saleItem.Price ? SeaTradeFailure.NotEnoughGold
            : null;

        var cargoSlot = destination is { } slot && cargo.CanAddToSlot(slot, item) ? slot : cargo.FindSlotFor(item);
        var room = cargo.RoomFor(item);

        if (failure == null && (cargoSlot == null || room == 0))
        {
            failure = SeaTradeFailure.CargoFull;
        }

        if (failure != null)
        {
            return null;
        }

        var affordable = saleItem.Price > 0 ? gold / saleItem.Price : long.MaxValue;
        var maximum = new[] { affordable, saleItem.Stock, room, Math.Max(1, item.MaxStackSize), MaximumRequestCount }
            .Min();

        return new PreparedBuy(item, index, cargoSlot!.Value, saleItem.Price, (int)maximum, saleItem.Stock);
    }

    public BuySeaTradeItemCommand? Buy(int index, int cargoSlot, int count)
    {
        return IsOpen && ItemAt(index) != null && count is >= 1 and <= MaximumRequestCount
            ? new BuySeaTradeItemCommand(NpcId, ShipId, index, cargoSlot, count)
            : null;
    }

    public PreparedSale? PrepareSale(int cargoSlot, ShipCargo cargo, ItemTable items, CommercePermit? permit,
        out SeaTradeFailure? failure)
    {
        failure = null;

        if (!IsOpen || !cargo.CanMoveItemFrom(cargoSlot) || cargo.ItemAt(cargoSlot) is not { } stack
            || !items.TryGetById(stack.ItemId, out var item))
        {
            return null;
        }

        if (PurchaseOf(stack.ItemId) is not { } purchase)
        {
            failure = SeaTradeFailure.NotBought;

            return null;
        }

        var tax = SaleTax.PerItem(purchase.Price, permit);

        return new PreparedSale(item, cargoSlot, purchase.Price - tax, Math.Min(stack.Count, MaximumRequestCount),
            tax);
    }

    public SellCargoItemCommand? Sell(int cargoSlot, int count, ShipCargo cargo)
    {
        return IsOpen && cargo.CanMoveItemFrom(cargoSlot) && cargo.ItemAt(cargoSlot) is { } stack
               && Buys(stack.ItemId) && count >= 1 && count <= Math.Min(stack.Count, MaximumRequestCount)
            ? new SellCargoItemCommand(NpcId, ShipId, cargoSlot, count)
            : null;
    }

    private void Load(SeaTradeItems items)
    {
        _items = items.Sale.ToArray();
        _purchaseItems = items.Purchase.ToArray();
    }
}
