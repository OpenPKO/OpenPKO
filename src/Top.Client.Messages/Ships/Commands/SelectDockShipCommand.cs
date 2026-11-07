using Top.Client.Messages.Ships.Data;

namespace Top.Client.Messages.Ships.Commands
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
