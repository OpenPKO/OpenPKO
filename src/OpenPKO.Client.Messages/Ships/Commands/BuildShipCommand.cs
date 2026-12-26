using System;

namespace OpenPKO.Client.Messages.Ships.Commands
{
    public class BuildShipCommand : IServerCommand
    {
        public BuildShipCommand(string name, int bowIndex, int engineIndex, int cannonIndex, int componentIndex)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            BowIndex = bowIndex;
            EngineIndex = engineIndex;
            CannonIndex = cannonIndex;
            ComponentIndex = componentIndex;
        }

        public string Name { get; }

        public int BowIndex { get; }

        public int EngineIndex { get; }

        public int CannonIndex { get; }

        public int ComponentIndex { get; }
    }
}
