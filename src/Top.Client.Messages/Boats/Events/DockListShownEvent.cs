using System;
using System.Collections.Generic;
using Top.Client.Messages.Boats.Data;

namespace Top.Client.Messages.Boats.Events
{
    public class DockListShownEvent : IServerEvent
    {
        public DockListShownEvent(uint npcId, DockListType listType, IReadOnlyList<DockBoat> boats)
        {
            NpcId = npcId;
            ListType = listType;
            Boats = boats ?? throw new ArgumentNullException(nameof(boats));
        }

        public uint NpcId { get; }

        public DockListType ListType { get; }

        public IReadOnlyList<DockBoat> Boats { get; }
    }
}
