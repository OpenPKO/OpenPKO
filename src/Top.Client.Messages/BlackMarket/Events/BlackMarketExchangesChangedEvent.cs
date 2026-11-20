using System;
using System.Collections.Generic;
using Top.Client.Messages.BlackMarket.Data;

namespace Top.Client.Messages.BlackMarket.Events
{
    public class BlackMarketExchangesChangedEvent : IServerEvent
    {
        public BlackMarketExchangesChangedEvent(uint npcId, IReadOnlyList<BlackMarketExchange> exchanges)
        {
            NpcId = npcId;
            Exchanges = exchanges ?? throw new ArgumentNullException(nameof(exchanges));
        }

        public uint NpcId { get; }

        public IReadOnlyList<BlackMarketExchange> Exchanges { get; }
    }
}
