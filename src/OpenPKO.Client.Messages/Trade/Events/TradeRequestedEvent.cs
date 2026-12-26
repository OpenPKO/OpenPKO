using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Messages.Trade.Events
{
    public record TradeRequestedEvent(TradeKind Kind, uint RequesterId) : IServerEvent;
}
