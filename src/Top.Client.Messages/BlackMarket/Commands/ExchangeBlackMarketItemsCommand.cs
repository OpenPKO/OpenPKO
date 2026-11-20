using System;
using Top.Client.Messages.BlackMarket.Data;

namespace Top.Client.Messages.BlackMarket.Commands
{
    public class ExchangeBlackMarketItemsCommand : IServerCommand
    {
        public ExchangeBlackMarketItemsCommand(uint npcId, BlackMarketExchange exchange, int index)
        {
            NpcId = npcId;
            Exchange = exchange ?? throw new ArgumentNullException(nameof(exchange));
            Index = index;
        }

        public uint NpcId { get; }

        public BlackMarketExchange Exchange { get; }

        public int Index { get; }
    }
}
