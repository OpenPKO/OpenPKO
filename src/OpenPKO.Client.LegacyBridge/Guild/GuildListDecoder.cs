using System;
using System.Linq;
using Top.Client.Messages;
using Top.Client.Messages.Guild.Data;
using Top.Client.Messages.Guild.Events;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class GuildListDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var page = GuildListPage.Read(packet);

            return new GuildListPageReceivedEvent(page.Entries
                .Select(entry => new GuildListRow(entry.GuildId, entry.GuildName, entry.Motto, entry.LeaderName,
                    entry.MemberCount))
                .ToList(), page.IsLastPage);
        }
    }
}
