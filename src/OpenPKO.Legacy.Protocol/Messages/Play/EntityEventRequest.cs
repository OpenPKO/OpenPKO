using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class EntityEventRequest
    {
        public EntityEventRequest(uint entityId)
        {
            EntityId = entityId;
        }

        public uint EntityId { get; }

        public static EntityEventRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new EntityEventRequest(packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(EntityId);
        }
    }
}
