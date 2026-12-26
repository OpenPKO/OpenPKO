namespace OpenPKO.Client.Messages.SeaTrade.Commands
{
    public class SellCargoItemCommand : IServerCommand
    {
        public SellCargoItemCommand(uint npcId, uint shipId, int cargoSlot, int count)
        {
            NpcId = npcId;
            ShipId = shipId;
            CargoSlot = cargoSlot;
            Count = count;
        }

        public uint NpcId { get; }

        public uint ShipId { get; }

        public int CargoSlot { get; }

        public int Count { get; }
    }
}
