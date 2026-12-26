using System.Collections.Generic;

namespace OpenPKO.Contracts.Tables.Effects
{
    public class ProjectileGroupTable : Table<ProjectileGroupEntry>
    {
        public const string Path = "tables/projectile-groups.json";

        public ProjectileGroupTable(IEnumerable<ProjectileGroupEntry> entries) : base(entries)
        {
        }
    }
}
