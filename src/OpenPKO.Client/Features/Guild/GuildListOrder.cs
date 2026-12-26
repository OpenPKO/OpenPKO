using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Guild.Data;

namespace OpenPKO.Client.Features.Guild;

public record GuildListOrder(GuildListColumn Column, bool IsDescending)
{
    public static readonly GuildListOrder Opening = new GuildListOrder(GuildListColumn.MemberCount, true);

    private static readonly StringComparer NameComparer = StringComparer.OrdinalIgnoreCase;

    public GuildListOrder Toggle(GuildListColumn column)
    {
        return column == Column
            ? this with { IsDescending = !IsDescending }
            : new GuildListOrder(column, column == GuildListColumn.MemberCount);
    }

    public IReadOnlyList<GuildListRow> Sort(IEnumerable<GuildListRow> guilds)
    {
        var sorted = Column switch
        {
            GuildListColumn.LeaderName => OrderBy(guilds, guild => guild.LeaderName, NameComparer),
            GuildListColumn.MemberCount => OrderBy(guilds, guild => guild.MemberCount, Comparer<int>.Default),
            _ => OrderBy(guilds, guild => guild.GuildName, NameComparer)
        };

        return sorted.ThenBy(guild => guild.GuildName, NameComparer).ToList();
    }

    private IOrderedEnumerable<GuildListRow> OrderBy<TKey>(IEnumerable<GuildListRow> guilds,
        Func<GuildListRow, TKey> key, IComparer<TKey> comparer)
    {
        return IsDescending ? guilds.OrderByDescending(key, comparer) : guilds.OrderBy(key, comparer);
    }
}
