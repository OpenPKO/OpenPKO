using Top.Client.Messages.Trade.Data;

namespace Top.Client.Messages.Trade.Commands
{
    public record CancelTradeCommand(TradeKind Kind, uint PartnerId) : IServerCommand;
}
