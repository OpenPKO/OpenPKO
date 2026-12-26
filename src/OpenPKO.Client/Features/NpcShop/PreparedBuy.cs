using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.NpcShop;

public record PreparedBuy(ItemEntry Item, int ShopItemIndex, int BagSlot, int PricePerItem, int MaximumCount,
    int? Stock = null);
