using System;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Mission
{
    public class MissionLogClearRequest
    {
        public MissionLogClearRequest(ushort id)
        {
            Id = id;
        }

        public ushort Id { get; }

        public static MissionLogClearRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new MissionLogClearRequest(packet.ReadUShort());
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
