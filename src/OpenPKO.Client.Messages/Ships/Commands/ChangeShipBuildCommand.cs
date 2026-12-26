namespace OpenPKO.Client.Messages.Ships.Commands
{
    public class ChangeShipBuildCommand : IServerCommand
    {
        public ChangeShipBuildCommand(int bowIndex, int engineIndex, int cannonIndex, int componentIndex)
        {
            BowIndex = bowIndex;
            EngineIndex = engineIndex;
            CannonIndex = cannonIndex;
            ComponentIndex = componentIndex;
        }

        public int BowIndex { get; }

        public int EngineIndex { get; }

        public int CannonIndex { get; }

        public int ComponentIndex { get; }
    }
}
