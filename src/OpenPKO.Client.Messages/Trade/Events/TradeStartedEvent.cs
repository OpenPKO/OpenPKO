using Top.Client.Messages.Trade.Data;

namespace Top.Client.Messages.Trade.Events
{
    public record TradeStartedEvent(TradeKind Kind, uint RequesterId, uint AcceptorId) : IServerEvent;
}
