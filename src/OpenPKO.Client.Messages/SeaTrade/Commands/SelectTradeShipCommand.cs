namespace OpenPKO.Client.Messages.SeaTrade.Commands
{
    public class SelectTradeShipCommand : IServerCommand
    {
        public SelectTradeShipCommand(uint npcId, int shipIndex)
        {
            NpcId = npcId;
            ShipIndex = shipIndex;
        }

        public uint NpcId { get; }

        public int ShipIndex { get; }
    }
}
