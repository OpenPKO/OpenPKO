using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Ships.Data;

namespace OpenPKO.Client.Messages.Ships.Events
{
    public class DockListShownEvent : IServerEvent
    {
        public DockListShownEvent(uint npcId, DockListType listType, IReadOnlyList<DockShip> ships)
        {
            NpcId = npcId;
            ListType = listType;
            Ships = ships ?? throw new ArgumentNullException(nameof(ships));
        }

        public uint NpcId { get; }

        public DockListType ListType { get; }

        public IReadOnlyList<DockShip> Ships { get; }
    }
}
