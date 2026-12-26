using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class KitbagCapacitySync
    {
        public KitbagCapacitySync(uint worldId, short capacity)
        {
            WorldId = worldId;
            Capacity = capacity;
        }

        public uint WorldId { get; }

        public short Capacity { get; }

        public static KitbagCapacitySync Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new KitbagCapacitySync(packet.ReadUInt(), packet.ReadShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteShort(Capacity);
        }
    }
}
