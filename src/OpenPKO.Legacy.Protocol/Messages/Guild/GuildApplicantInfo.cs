using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildApplicantInfo
    {
        public GuildApplicantInfo(uint characterId, string name, string job, short level)
        {
            CharacterId = characterId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Job = job ?? throw new ArgumentNullException(nameof(job));
            Level = level;
        }

        public uint CharacterId { get; }

        public string Name { get; }

        public string Job { get; }

        public short Level { get; }

        public static GuildApplicantInfo Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var characterId = packet.ReadUInt();
            var name = packet.ReadString();
            var job = packet.ReadString();

            return new GuildApplicantInfo(characterId, name, job, packet.ReadShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(CharacterId);
            packet.WriteString(Name);
            packet.WriteString(Job);
            packet.WriteShort(Level);
        }
    }
}
