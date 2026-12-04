using System.Collections.Generic;
using Top.Client.Messages.Guild.Data;

namespace Top.Client.Messages.Guild.Events
{
    public record GuildMemberPageReceivedEvent(int PageIndex, GuildHeader? Header, IReadOnlyList<GuildMember> Members,
        bool IsLastPage) : IServerEvent;
}
