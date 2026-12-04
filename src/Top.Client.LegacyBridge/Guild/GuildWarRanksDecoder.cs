using System;
using System.Linq;
using Top.Client.Messages;
using Top.Client.Messages.Guild.Data;
using Top.Client.Messages.Guild.Events;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class GuildWarRanksDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var list = GuildChallengeList.Read(packet);

            return new GuildWarRanksReceivedEvent(list.IsLeader, list.Entries
                .Select((entry, index) => entry.Rank == GuildChallengeEntry.EmptyRank
                    ? GuildWarRank.Empty(index + 1)
                    : new GuildWarRank(index + 1, true, entry.IsClosed, entry.HolderGuildName,
                        entry.ChallengerGuildName, entry.Bid))
                .ToList());
        }
    }
}
