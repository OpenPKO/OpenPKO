using System;
using Top.Client.Messages.Ships.Data;

namespace Top.Client.Messages.Ships.Events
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
