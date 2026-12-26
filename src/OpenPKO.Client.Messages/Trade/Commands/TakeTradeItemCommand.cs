using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Messages.Trade.Commands
{
    public record TakeTradeItemCommand(TradeKind Kind, uint PartnerId, int TradeSlot, int BagSlot) : IServerCommand;
}
