using System.Collections.Generic;

namespace Top.Contracts.Tables.Effects
{
    public class ProjectileTable : Table<ProjectileEntry>
    {
        public const string Path = "tables/projectiles.json";

        public ProjectileTable(IEnumerable<ProjectileEntry> entries) : base(entries)
        {
        }
    }
}
