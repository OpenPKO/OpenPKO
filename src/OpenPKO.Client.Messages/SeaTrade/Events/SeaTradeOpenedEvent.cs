using System;
using OpenPKO.Client.Messages.SeaTrade.Data;

namespace OpenPKO.Client.Messages.SeaTrade.Events
{
    public class SeaTradeOpenedEvent : IServerEvent
    {
        public SeaTradeOpenedEvent(uint npcId, uint shipId, SeaTradeItems items)
        {
            NpcId = npcId;
            ShipId = shipId;
            Items = items ?? throw new ArgumentNullException(nameof(items));
        }

        public uint NpcId { get; }

        public uint ShipId { get; }

        public SeaTradeItems Items { get; }
    }
}
