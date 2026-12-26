using System;
using System.Linq;
using Top.Client.Messages;
using Top.Client.Messages.Guild.Data;
using Top.Client.Messages.Guild.Events;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class GuildApplicantsDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var list = GuildApplicants.Read(packet);
            var guild = new GuildSummary(list.GuildId, list.GuildName, list.Motto, list.LeaderName, list.MemberMax,
                list.Experience, list.Level);

            return new GuildDetailsReceivedEvent(guild, list.Applicants
                .Select(applicant => new GuildApplicant(applicant.CharacterId, applicant.Name, applicant.Job,
                    applicant.Level))
                .ToList());
        }
    }
}
