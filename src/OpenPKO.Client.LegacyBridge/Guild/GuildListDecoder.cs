using System;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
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
