using Top.Client.Messages.Trade.Data;

namespace Top.Client.Messages.Trade.Commands
{
    public record AcceptTradeCommand(TradeKind Kind, uint RequesterId) : IServerCommand;
}
