using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Talk
{
    public class CloseTalk
    {
        public CloseTalk(uint npcId)
        {
            NpcId = npcId;
        }

        public uint NpcId { get; }

        public static CloseTalk Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new CloseTalk(packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
        }
    }
}
