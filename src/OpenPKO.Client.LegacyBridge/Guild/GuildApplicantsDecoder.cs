using System;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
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
