using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Boats
{
    public class BoatLaunchRequest
    {
        public BoatLaunchRequest(uint npcId, byte boatIndex)
        {
            NpcId = npcId;
            BoatIndex = boatIndex;
        }

        public uint NpcId { get; }

        public byte BoatIndex { get; }

        public static BoatLaunchRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();

            return new BoatLaunchRequest(npcId, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteByte(BoatIndex);
        }
    }
}
