using System;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Mission
{
    public class NpcStateChange
    {
        public NpcStateChange(uint npcId, byte npcState)
        {
            NpcId = npcId;
            NpcState = npcState;
        }

        public uint NpcId { get; }

        public byte NpcState { get; }

        public static NpcStateChange Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();

            return new NpcStateChange(npcId, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteByte(NpcState);
        }
    }
}
