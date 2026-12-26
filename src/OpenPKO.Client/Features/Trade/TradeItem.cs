using Top.Client.Messages.Inventory.Data;

namespace Top.Client.Features.Trade;

public record TradeItem(int BagSlot, BagItem Item);
