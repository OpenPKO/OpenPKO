using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Client.Features.Guild;

public record GuildRowOrder(GuildSortColumn Column, bool IsDescending)
{
    public static readonly GuildRowOrder Fixed = new GuildRowOrder(GuildSortColumn.None, false);

    private static readonly StringComparer NameComparer = StringComparer.OrdinalIgnoreCase;

    public GuildRowOrder Toggle(GuildSortColumn column)
    {
        return column == Column
            ? this with { IsDescending = !IsDescending }
            : new GuildRowOrder(column, column == GuildSortColumn.Level);
    }

    public IReadOnlyList<GuildRow> Sort(IEnumerable<GuildRow> rows)
    {
        return Column switch
        {
            GuildSortColumn.Name => OrderBy(rows, row => row.Name, NameComparer).ToList(),
            GuildSortColumn.Job => OrderBy(rows, row => row.Job, NameComparer).ThenBy(row => row.Name, NameComparer)
                .ToList(),
            GuildSortColumn.Level => OrderBy(rows, row => row.Level, Comparer<int>.Default)
                .ThenBy(row => row.Name, NameComparer).ToList(),
            _ => rows.OrderByDescending(row => row.IsLeader)
                .ThenByDescending(row => row.IsOnline)
                .ThenByDescending(row => row.Level)
                .ThenBy(row => row.Name, NameComparer)
                .ToList()
        };
    }

    private IOrderedEnumerable<GuildRow> OrderBy<TKey>(IEnumerable<GuildRow> rows, Func<GuildRow, TKey> key,
        IComparer<TKey> comparer)
    {
        return IsDescending ? rows.OrderByDescending(key, comparer) : rows.OrderBy(key, comparer);
    }
}
