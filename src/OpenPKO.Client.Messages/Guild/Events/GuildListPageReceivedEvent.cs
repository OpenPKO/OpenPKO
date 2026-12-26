using System.Collections.Generic;
using Top.Client.Messages.Guild.Data;

namespace Top.Client.Messages.Guild.Events
{
    public record GuildListPageReceivedEvent(IReadOnlyList<GuildListRow> Guilds, bool IsLastPage) : IServerEvent;
}
