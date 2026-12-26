using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionLogClear
    {
        public MissionLogClear(ushort id)
        {
            Id = id;
        }

        public ushort Id { get; }

        public static MissionLogClear Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new MissionLogClear(packet.ReadUShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(Id);
        }
    }
}
