using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionLogInfo
    {
        public MissionLogInfo(ushort id, string name, MissionContent content)
        {
            Id = id;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public ushort Id { get; }

        public string Name { get; }

        public MissionContent Content { get; }

        public static MissionLogInfo Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var id = packet.ReadUShort();
            var name = packet.ReadString();

            return new MissionLogInfo(id, name, MissionContent.Read(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(Id);
            packet.WriteString(Name);
            Content.Write(packet);
        }
    }
}
