using OpenPKO.Client.Messages.SeaTrade.Data;

namespace OpenPKO.Client.Messages.SeaTrade.Events
{
    public class SeaTradeItemChangedEvent : IServerEvent
    {
        public SeaTradeItemChangedEvent(uint npcId, SeaTradeList list, int index, int itemId, int stock, int price)
        {
            NpcId = npcId;
            List = list;
            Index = index;
            ItemId = itemId;
            Stock = stock;
            Price = price;
        }

        public uint NpcId { get; }

        public SeaTradeList List { get; }

        public int Index { get; }

        public int ItemId { get; }

        public int Stock { get; }

        public int Price { get; }
    }
}
