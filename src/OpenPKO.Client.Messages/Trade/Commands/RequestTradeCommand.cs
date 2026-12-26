using Top.Client.Messages.Trade.Data;

namespace Top.Client.Messages.Trade.Commands
{
    public record RequestTradeCommand(TradeKind Kind, uint TargetId) : IServerCommand;
}
