using System.Collections.Generic;
using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Messages.Guild.Events
{
    public record GuildListPageReceivedEvent(IReadOnlyList<GuildListRow> Guilds, bool IsLastPage) : IServerEvent;
}
