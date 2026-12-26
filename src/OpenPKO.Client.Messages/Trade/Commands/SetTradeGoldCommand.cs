using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Messages.Trade.Commands
{
    public record SetTradeGoldCommand(TradeKind Kind, uint PartnerId, long Gold) : IServerCommand;
}
