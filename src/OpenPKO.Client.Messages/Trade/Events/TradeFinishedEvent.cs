namespace OpenPKO.Client.Messages.Trade.Events
{
    public record TradeFinishedEvent(bool IsSuccessful) : IServerEvent;
}
