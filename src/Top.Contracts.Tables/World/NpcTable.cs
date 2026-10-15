using System.Collections.Generic;

namespace Top.Contracts.Tables.World
{
    public class NpcTable : Table<NpcEntry>
    {
        public const string Path = "tables/npcs.json";

        public NpcTable(IEnumerable<NpcEntry> entries) : base(entries)
        {
        }
    }
}
