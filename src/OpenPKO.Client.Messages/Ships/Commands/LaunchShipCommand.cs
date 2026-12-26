namespace OpenPKO.Client.Messages.Ships.Commands
{
    public class LaunchShipCommand : IServerCommand
    {
        public LaunchShipCommand(uint npcId, int shipIndex)
        {
            NpcId = npcId;
            ShipIndex = shipIndex;
        }

        public uint NpcId { get; }

        public int ShipIndex { get; }
    }
}
