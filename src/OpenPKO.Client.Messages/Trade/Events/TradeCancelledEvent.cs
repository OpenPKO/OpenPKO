namespace OpenPKO.Client.Messages.Trade.Events
{
    public record TradeCancelledEvent(uint CancellerId) : IServerEvent;
}
