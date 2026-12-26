using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.NpcShop;

public record PreparedSale(ItemEntry Item, int BagSlot, int PricePerItem, int MaximumCount, int? SaleTax = null);
