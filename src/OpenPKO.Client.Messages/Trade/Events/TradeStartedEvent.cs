using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Messages.Trade.Events
{
    public record TradeStartedEvent(TradeKind Kind, uint RequesterId, uint AcceptorId) : IServerEvent;
}
