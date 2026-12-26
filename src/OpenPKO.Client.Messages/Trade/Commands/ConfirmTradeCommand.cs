using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Messages.Trade.Commands
{
    public record ConfirmTradeCommand(TradeKind Kind, uint PartnerId) : IServerCommand;
}
