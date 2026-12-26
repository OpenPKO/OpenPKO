namespace Top.Client.Messages.Trade.Events
{
    public record TradeConfirmedEvent(uint CharacterId) : IServerEvent;
}
