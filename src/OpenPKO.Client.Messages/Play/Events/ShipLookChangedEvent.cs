using System;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Events
{
    public class ShipLookChangedEvent : IServerEvent
    {
        public ShipLookChangedEvent(uint worldId, ShipLook look)
        {
            WorldId = worldId;
            Look = look ?? throw new ArgumentNullException(nameof(look));
        }

        public uint WorldId { get; }

        public ShipLook Look { get; }
    }
}
