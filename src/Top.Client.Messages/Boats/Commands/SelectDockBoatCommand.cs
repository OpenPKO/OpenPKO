using Top.Client.Messages.Boats.Data;

namespace Top.Client.Messages.Boats.Commands
{
    public class SelectDockBoatCommand : IServerCommand
    {
        public SelectDockBoatCommand(uint npcId, DockListType listType, int boatIndex)
        {
            NpcId = npcId;
            ListType = listType;
            BoatIndex = boatIndex;
        }

        public uint NpcId { get; }

        public DockListType ListType { get; }

        public int BoatIndex { get; }
    }
}
