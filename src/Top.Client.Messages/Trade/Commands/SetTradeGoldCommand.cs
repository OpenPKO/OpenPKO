using Top.Client.Messages.Trade.Data;

namespace Top.Client.Messages.Trade.Commands
{
    public record SetTradeGoldCommand(TradeKind Kind, uint PartnerId, long Gold) : IServerCommand;
}
