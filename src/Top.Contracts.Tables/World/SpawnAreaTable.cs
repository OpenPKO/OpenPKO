using System.Collections.Generic;

namespace Top.Contracts.Tables.World
{
    public class SpawnAreaTable : Table<SpawnAreaEntry>
    {
        public const string Path = "tables/spawn-areas.json";

        public SpawnAreaTable(IEnumerable<SpawnAreaEntry> entries) : base(entries)
        {
        }
    }
}
