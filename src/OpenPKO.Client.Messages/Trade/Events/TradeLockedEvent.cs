namespace OpenPKO.Client.Messages.Trade.Events
{
    public record TradeLockedEvent(uint CharacterId) : IServerEvent;
}
