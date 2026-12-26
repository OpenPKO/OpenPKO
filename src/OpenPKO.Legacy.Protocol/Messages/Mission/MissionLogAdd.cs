using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionLogAdd
    {
        public MissionLogAdd(ushort id, byte state)
        {
            Id = id;
            State = state;
        }

        public ushort Id { get; }

        public byte State { get; }

        public static MissionLogAdd Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var id = packet.ReadUShort();

            return new MissionLogAdd(id, packet.ReadByte());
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
