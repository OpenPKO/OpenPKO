using OpenPKO.Client.Messages.Inventory.Data;

namespace OpenPKO.Client.Features.Trade;

public record TradeItem(int BagSlot, BagItem Item);
