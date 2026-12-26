namespace OpenPKO.Client.Messages.Trade.Events
{
    public record TradeItemRemovedEvent(uint CharacterId, int TradeSlot, int BagSlot) : IServerEvent;
}
