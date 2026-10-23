using System;

namespace Top.Client.Messages.Boats.Data
{
    public class DockBoat
    {
        public DockBoat(string name, DockBoatState? state)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            State = state;
        }

        public string Name { get; }

        public DockBoatState? State { get; }
    }
}
