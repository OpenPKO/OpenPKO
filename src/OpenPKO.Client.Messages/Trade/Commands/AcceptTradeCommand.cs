using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Messages.Trade.Commands
{
    public record AcceptTradeCommand(TradeKind Kind, uint RequesterId) : IServerCommand;
}
