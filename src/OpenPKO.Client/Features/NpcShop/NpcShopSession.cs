using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Messages.NpcShop.Commands;
using OpenPKO.Client.Messages.NpcShop.Data;
using OpenPKO.Client.Messages.NpcShop.Events;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.NpcShop;

public class NpcShopSession
{
    public const int MaximumRequestCount = byte.MaxValue;

    // Synthesis is skipped on purpose.
    // No NPC on the server sells anything there, and the original client hides it too.
    private static readonly NpcShopPageKind[] ShownPageKinds =
        [NpcShopPageKind.Weapons, NpcShopPageKind.Armor, NpcShopPageKind.Other];

    public bool IsOpen { get; private set; }

    public uint NpcId { get; private set; }

    public string NpcName { get; private set; } = string.Empty;

    public string NpcRole { get; private set; } = string.Empty;

    public IReadOnlyList<NpcShopPage> Pages { get; private set; } = [];

    public int SelectedPageIndex { get; private set; }

    public NpcShopPage? SelectedPage => SelectedPageIndex < Pages.Count ? Pages[SelectedPageIndex] : null;

    public void Open(NpcShopOpenedEvent opened, string npcFullName)
    {
        var name = NpcFullName.Parse(npcFullName);

        NpcId = opened.NpcId;
        NpcName = name.Name;
        NpcRole = name.Role;
        Pages = ShownPageKinds
            .Select(kind => opened.Pages.FirstOrDefault(page => page.Kind == kind))
            .OfType<NpcShopPage>()
            .Where(page => page.ItemIds.Any(itemId => itemId != null))
            .ToList();
        SelectedPageIndex = 0;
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

    public void SelectPage(int index)
    {
        if (index >= 0 && index < Pages.Count)
        {
            SelectedPageIndex = index;
        }
    }

    public int? ShopItemAt(int index)
    {
        return SelectedPage is { } page && index >= 0 && index < page.ItemIds.Count ? page.ItemIds[index] : null;
    }

    public PreparedBuy? PrepareBuy(int shopItemIndex, int? destination, CharacterInventory inventory, ItemTable items,
        long gold, out BuyFailure? failure)
    {
        failure = null;

        if (!IsOpen || ShopItemAt(shopItemIndex) is not { } itemId || !items.TryGetById(itemId, out var item))
        {
            return null;
        }

        if (gold < item.Price)
        {
            failure = BuyFailure.NotEnoughGold;

            return null;
        }

        var bagSlot = destination is { } slot && inventory.CanAddToBagSlot(slot, item, items)
            ? slot
            : inventory.FindBagSlotFor(item, items);
        var room = inventory.RoomInBagFor(item, items);

        if (bagSlot is not { } freeSlot || room == 0)
        {
            failure = BuyFailure.BagFull;

            return null;
        }

        var affordable = item.Price > 0 ? gold / item.Price : long.MaxValue;
        var maximum = (int)Math.Min(affordable, Math.Min(Math.Max(1, item.MaxStackSize),
            Math.Min(room, MaximumRequestCount)));

        return new PreparedBuy(item, shopItemIndex, freeSlot, item.Price, maximum);
    }

    public BuyShopItemCommand? Buy(int shopItemIndex, int bagSlot, int count)
    {
        return IsOpen && SelectedPage is { } page && ShopItemAt(shopItemIndex) != null
               && count is >= 1 and <= MaximumRequestCount
            ? new BuyShopItemCommand(NpcId, page.Kind, shopItemIndex, bagSlot, count)
            : null;
    }

    public PreparedSale? PrepareSale(int bagSlot, CharacterInventory inventory, ItemTable items)
    {
        if (!IsOpen || !inventory.CanMoveBagItemFrom(bagSlot) || inventory.Bag[bagSlot] is not { } stack
            || !items.TryGetById(stack.ItemId, out var item))
        {
            return null;
        }

        return new PreparedSale(item, bagSlot, item.Price / 2, Math.Min(stack.Count, MaximumRequestCount));
    }

    public SellBagItemCommand? Sell(int bagSlot, int count, CharacterInventory inventory)
    {
        return IsOpen && inventory.CanMoveBagItemFrom(bagSlot) && inventory.Bag[bagSlot] is { } stack
               && count >= 1 && count <= Math.Min(stack.Count, MaximumRequestCount)
            ? new SellBagItemCommand(NpcId, bagSlot, count)
            : null;
    }
}
