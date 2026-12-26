using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class ItemUseNotice
    {
        public ItemUseNotice(uint worldId, short itemId)
        {
            WorldId = worldId;
            ItemId = itemId;
        }

        public uint WorldId { get; }

        public short ItemId { get; }

        public static ItemUseNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();

            return new ItemUseNotice(worldId, packet.ReadShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteShort(ItemId);
        }
    }
}
