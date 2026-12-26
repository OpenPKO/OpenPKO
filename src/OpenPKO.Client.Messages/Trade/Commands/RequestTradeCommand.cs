using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Messages.Trade.Commands
{
    public record RequestTradeCommand(TradeKind Kind, uint TargetId) : IServerCommand;
}
