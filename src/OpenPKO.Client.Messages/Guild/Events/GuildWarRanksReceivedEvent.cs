using System.Collections.Generic;
using Top.Client.Messages.Guild.Data;

namespace Top.Client.Messages.Guild.Events
{
    public record GuildWarRanksReceivedEvent(bool IsLeader, IReadOnlyList<GuildWarRank> Ranks) : IServerEvent;
}
