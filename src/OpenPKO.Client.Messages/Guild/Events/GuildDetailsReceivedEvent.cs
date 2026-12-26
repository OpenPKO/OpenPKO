using System.Collections.Generic;
using Top.Client.Messages.Guild.Data;

namespace Top.Client.Messages.Guild.Events
{
    public record GuildDetailsReceivedEvent(GuildSummary Guild, IReadOnlyList<GuildApplicant> Applicants)
        : IServerEvent;
}
