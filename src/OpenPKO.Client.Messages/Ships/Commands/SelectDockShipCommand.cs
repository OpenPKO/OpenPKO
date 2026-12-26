using OpenPKO.Client.Messages.Ships.Data;

namespace OpenPKO.Client.Messages.Ships.Commands
{
    public class SelectDockShipCommand : IServerCommand
    {
        public SelectDockShipCommand(uint npcId, DockListType listType, int shipIndex)
        {
            NpcId = npcId;
            ListType = listType;
            ShipIndex = shipIndex;
        }

        public uint NpcId { get; }

        public DockListType ListType { get; }

        public int ShipIndex { get; }
    }
}
