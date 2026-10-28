using System;
using Top.Client.Messages.Boats.Data;

namespace Top.Client.Messages.Boats.Events
{
    public class BoatInfoReceivedEvent : IServerEvent
    {
        public BoatInfoReceivedEvent(BoatInfo info)
        {
            Info = info ?? throw new ArgumentNullException(nameof(info));
        }

        public BoatInfo Info { get; }
    }
}
