using Top.Client.Messages.Trade.Data;

namespace Top.Client.Messages.Trade.Commands
{
    public record ConfirmTradeCommand(TradeKind Kind, uint PartnerId) : IServerCommand;
}
