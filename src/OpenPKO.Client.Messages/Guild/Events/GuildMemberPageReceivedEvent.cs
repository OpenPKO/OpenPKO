using System.Collections.Generic;
using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Messages.Guild.Events
{
    public record GuildMemberPageReceivedEvent(int PageIndex, GuildHeader? Header, IReadOnlyList<GuildMember> Members,
        bool IsLastPage) : IServerEvent;
}
