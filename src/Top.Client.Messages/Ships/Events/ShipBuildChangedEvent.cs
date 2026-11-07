using System;
using Top.Client.Messages.Ships.Data;

namespace Top.Client.Messages.Ships.Events
{
    public class ShipBuildChangedEvent : IServerEvent
    {
        public ShipBuildChangedEvent(ShipBuild build)
        {
            Build = build ?? throw new ArgumentNullException(nameof(build));
        }

        public ShipBuild Build { get; }
    }
}
