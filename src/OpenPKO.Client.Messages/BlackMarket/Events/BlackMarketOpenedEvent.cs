using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.BlackMarket.Data;

namespace OpenPKO.Client.Messages.BlackMarket.Events
{
    public class BlackMarketOpenedEvent : IServerEvent
    {
        public BlackMarketOpenedEvent(uint npcId, IReadOnlyList<BlackMarketExchange> exchanges)
        {
            NpcId = npcId;
            Exchanges = exchanges ?? throw new ArgumentNullException(nameof(exchanges));
        }

        public uint NpcId { get; }

        public IReadOnlyList<BlackMarketExchange> Exchanges { get; }
    }
}
