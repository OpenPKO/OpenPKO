using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Characters
{
    public class SideInfo
    {
        public SideInfo(uint worldId, byte side)
        {
            WorldId = worldId;
            Side = side;
        }

        public uint WorldId { get; }

        public byte Side { get; }

        public static SideInfo Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();

            return new SideInfo(worldId, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteByte(Side);
        }
    }
}
