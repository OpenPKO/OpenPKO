using System;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildApplicants
    {
        public GuildApplicants(int guildId, string guildName, string motto, string leaderName, short memberCount,
            short memberMax, long experience, int disbandTime, int level, IReadOnlyList<GuildApplicantInfo> applicants)
        {
            GuildId = guildId;
            GuildName = guildName ?? throw new ArgumentNullException(nameof(guildName));
            Motto = motto ?? throw new ArgumentNullException(nameof(motto));
            LeaderName = leaderName ?? throw new ArgumentNullException(nameof(leaderName));
            MemberCount = memberCount;
            MemberMax = memberMax;
            Experience = experience;
            DisbandTime = disbandTime;
            Level = level;
            Applicants = applicants ?? throw new ArgumentNullException(nameof(applicants));
        }

        public int GuildId { get; }

        public string GuildName { get; }

        public string Motto { get; }

        public string LeaderName { get; }

        public short MemberCount { get; }

        public short MemberMax { get; }

        public long Experience { get; }

        public int DisbandTime { get; }

        public int Level { get; }

        public IReadOnlyList<GuildApplicantInfo> Applicants { get; }

        public static GuildApplicants Read(PacketReader packet)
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
            var memberMax = packet.ReadShort();
            var experience = packet.ReadLong();
            var disbandTime = packet.ReadInt();
            var level = packet.ReadInt();
            var applicants = new List<GuildApplicantInfo>();

            while (packet.Remaining > sizeof(int))
            {
                applicants.Add(GuildApplicantInfo.Read(packet));
            }

            var count = packet.ReadInt();

            if (count != applicants.Count)
            {
                throw new InvalidDataException(
                    $"A guild applicant list counts {count} applicants and has {applicants.Count}.");
            }

            return new GuildApplicants(guildId, guildName, motto, leaderName, memberCount, memberMax, experience,
                disbandTime, level, applicants);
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
            packet.WriteShort(MemberMax);
            packet.WriteLong(Experience);
            packet.WriteInt(DisbandTime);
            packet.WriteInt(Level);

            foreach (var applicant in Applicants)
            {
                applicant.Write(packet);
            }

            packet.WriteInt(Applicants.Count);
        }
    }
}
