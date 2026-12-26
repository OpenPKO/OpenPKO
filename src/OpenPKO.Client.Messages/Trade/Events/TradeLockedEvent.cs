namespace Top.Client.Messages.Trade.Events
{
    public record TradeLockedEvent(uint CharacterId) : IServerEvent;
}
