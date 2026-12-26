using System;

namespace OpenPKO.Client.Messages.Ships.Data
{
    public class DockShip
    {
        public DockShip(string name, DockShipState? state)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            State = state;
        }

        public string Name { get; }

        public DockShipState? State { get; }
    }
}
