using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Messages.Trade.Commands
{
    public record PutTradeItemCommand(TradeKind Kind, uint PartnerId, int TradeSlot, int BagSlot, int Count)
        : IServerCommand;
}
