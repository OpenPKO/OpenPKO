using Top.Client.Messages.Trade.Data;

namespace Top.Client.Messages.Trade.Commands
{
    public record TakeTradeItemCommand(TradeKind Kind, uint PartnerId, int TradeSlot, int BagSlot) : IServerCommand;
}
