using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildListEntry
    {
        public GuildListEntry(int guildId, string guildName, string motto, string leaderName, short memberCount,
            long experience)
        {
            GuildId = guildId;
            GuildName = guildName ?? throw new ArgumentNullException(nameof(guildName));
            Motto = motto ?? throw new ArgumentNullException(nameof(motto));
            LeaderName = leaderName ?? throw new ArgumentNullException(nameof(leaderName));
            MemberCount = memberCount;
            Experience = experience;
        }

        public int GuildId { get; }

        public string GuildName { get; }

        public string Motto { get; }

        public string LeaderName { get; }

        public short MemberCount { get; }

        public long Experience { get; }

        public static GuildListEntry Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var guildId = packet.ReadInt();
            var guildName = packet.ReadString();
            var motto = packet.ReadString();
            var leaderName = packet.ReadString();
            var memberCount = packet.ReadShort();

            return new GuildListEntry(guildId, guildName, motto, leaderName, memberCount, packet.ReadLong());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteInt(GuildId);
            packet.WriteString(GuildName);
            packet.WriteString(Motto);
            packet.WriteString(LeaderName);
            packet.WriteShort(MemberCount);
            packet.WriteLong(Experience);
        }
    }
}
