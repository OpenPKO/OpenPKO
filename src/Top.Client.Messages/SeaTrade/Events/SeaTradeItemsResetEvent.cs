using System;
using Top.Client.Messages.SeaTrade.Data;

namespace Top.Client.Messages.SeaTrade.Events
{
    public class SeaTradeItemsResetEvent : IServerEvent
    {
        public SeaTradeItemsResetEvent(uint npcId, SeaTradeItems items)
        {
            NpcId = npcId;
            Items = items ?? throw new ArgumentNullException(nameof(items));
        }

        public uint NpcId { get; }

        public SeaTradeItems Items { get; }
    }
}
