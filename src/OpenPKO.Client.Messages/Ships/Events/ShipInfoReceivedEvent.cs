using System;
using OpenPKO.Client.Messages.Ships.Data;

namespace OpenPKO.Client.Messages.Ships.Events
{
    public class ShipInfoReceivedEvent : IServerEvent
    {
        public ShipInfoReceivedEvent(ShipInfo info)
        {
            Info = info ?? throw new ArgumentNullException(nameof(info));
        }

        public ShipInfo Info { get; }
    }
}
