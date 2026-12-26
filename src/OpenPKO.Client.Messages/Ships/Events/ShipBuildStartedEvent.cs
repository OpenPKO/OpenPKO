using System;
using Top.Client.Messages.Ships.Data;

namespace Top.Client.Messages.Ships.Events
{
    public class ShipBuildStartedEvent : IServerEvent
    {
        public ShipBuildStartedEvent(ShipBuild build)
        {
            Build = build ?? throw new ArgumentNullException(nameof(build));
        }

        public ShipBuild Build { get; }
    }
}
