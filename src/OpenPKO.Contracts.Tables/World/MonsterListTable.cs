using System.Collections.Generic;

namespace Top.Contracts.Tables.World
{
    public class MonsterListTable : Table<MonsterListEntry>
    {
        public const string Path = "tables/monster-list.json";

        public MonsterListTable(IEnumerable<MonsterListEntry> entries) : base(entries)
        {
        }
    }
}
