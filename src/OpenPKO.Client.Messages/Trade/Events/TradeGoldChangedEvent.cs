namespace OpenPKO.Client.Messages.Trade.Events
{
    public record TradeGoldChangedEvent(uint CharacterId, long Gold) : IServerEvent;
}
