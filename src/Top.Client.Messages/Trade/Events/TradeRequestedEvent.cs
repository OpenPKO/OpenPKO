using Top.Client.Messages.Trade.Data;

namespace Top.Client.Messages.Trade.Events
{
    public record TradeRequestedEvent(TradeKind Kind, uint RequesterId) : IServerEvent;
}
