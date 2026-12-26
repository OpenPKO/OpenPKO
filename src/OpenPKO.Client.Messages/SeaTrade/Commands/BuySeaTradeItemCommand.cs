namespace OpenPKO.Client.Messages.SeaTrade.Commands
{
    public class BuySeaTradeItemCommand : IServerCommand
    {
        public BuySeaTradeItemCommand(uint npcId, uint shipId, int index, int cargoSlot, int count)
        {
            NpcId = npcId;
            ShipId = shipId;
            Index = index;
            CargoSlot = cargoSlot;
            Count = count;
        }

        public uint NpcId { get; }

        public uint ShipId { get; }

        public int Index { get; }

        public int CargoSlot { get; }

        public int Count { get; }
    }
}
