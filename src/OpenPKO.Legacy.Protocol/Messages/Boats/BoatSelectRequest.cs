using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Boats
{
    public class BoatSelectRequest
    {
        public BoatSelectRequest(uint npcId, byte listType, byte boatIndex)
        {
            NpcId = npcId;
            ListType = listType;
            BoatIndex = boatIndex;
        }

        public uint NpcId { get; }

        public byte ListType { get; }

        public byte BoatIndex { get; }

        public static BoatSelectRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var listType = packet.ReadByte();

            return new BoatSelectRequest(npcId, listType, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteByte(ListType);
            packet.WriteByte(BoatIndex);
        }
    }
}
