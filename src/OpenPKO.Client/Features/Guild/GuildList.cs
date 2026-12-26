using System.Collections.Generic;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Features.Guild;

public class GuildList
{
    private readonly List<GuildListRow> _pendingGuilds = [];

    private List<GuildListRow> _guilds = [];

    public IReadOnlyList<GuildListRow> Guilds => _guilds;

    public bool ReceivePage(GuildListPageReceivedEvent listed)
    {
        _pendingGuilds.AddRange(listed.Guilds);

        if (!listed.IsLastPage)
        {
            return false;
        }

        _guilds = [.. _pendingGuilds];
        _pendingGuilds.Clear();

        return true;
    }
}
