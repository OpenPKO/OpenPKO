using System.Collections.Generic;
using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Messages.Guild.Events
{
    public record GuildDetailsReceivedEvent(GuildSummary Guild, IReadOnlyList<GuildApplicant> Applicants)
        : IServerEvent;
}
