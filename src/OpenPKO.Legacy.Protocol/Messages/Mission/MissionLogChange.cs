using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionLogChange
    {
        private const int LogIndexForm = sizeof(byte) + sizeof(ushort) + sizeof(byte);

        public MissionLogChange(ushort id, byte state)
        {
            Id = id;
            State = state;
        }

        public ushort Id { get; }

        public byte State { get; }

        public static MissionLogChange Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (packet.Remaining == LogIndexForm)
            {
                packet.Skip(sizeof(byte));
            }

            var id = packet.ReadUShort();

            return new MissionLogChange(id, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(Id);
            packet.WriteByte(State);
        }
    }
}
