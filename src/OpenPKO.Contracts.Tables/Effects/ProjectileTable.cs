using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Effects
{
    public class ProjectileTable : Table<ProjectileEntry>
    {
        public const string Path = "tables/projectiles.json";

        public ProjectileTable(IEnumerable<ProjectileEntry> entries) : base(entries)
        {
        }
    }
}
