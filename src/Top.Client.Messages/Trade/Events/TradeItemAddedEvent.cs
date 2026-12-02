using Top.Client.Messages.Inventory.Data;

namespace Top.Client.Messages.Trade.Events
{
    public record TradeItemAddedEvent(uint CharacterId, int TradeSlot, int BagSlot, BagItem Item) : IServerEvent;
}
