using OpenPKO.Client.Messages.Inventory.Data;

namespace OpenPKO.Client.Messages.Trade.Events
{
    public record TradeItemAddedEvent(uint CharacterId, int TradeSlot, int BagSlot, BagItem Item) : IServerEvent;
}
