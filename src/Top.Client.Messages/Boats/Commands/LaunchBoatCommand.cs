namespace Top.Client.Messages.Boats.Commands
{
    public class LaunchBoatCommand : IServerCommand
    {
        public LaunchBoatCommand(uint npcId, int boatIndex)
        {
            NpcId = npcId;
            BoatIndex = boatIndex;
        }

        public uint NpcId { get; }

        public int BoatIndex { get; }
    }
}
