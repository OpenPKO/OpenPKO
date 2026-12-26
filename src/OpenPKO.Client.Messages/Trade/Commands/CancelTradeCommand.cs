using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Messages.Trade.Commands
{
    public record CancelTradeCommand(TradeKind Kind, uint PartnerId) : IServerCommand;
}
