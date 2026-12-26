using Top.Contracts.Tables.Items;

namespace Top.Client.Features.NpcShop;

public record PreparedSale(ItemEntry Item, int BagSlot, int PricePerItem, int MaximumCount, int? SaleTax = null);
