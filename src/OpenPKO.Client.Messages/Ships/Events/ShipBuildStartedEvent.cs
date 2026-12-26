using System;
using OpenPKO.Client.Messages.Ships.Data;

namespace OpenPKO.Client.Messages.Ships.Events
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
