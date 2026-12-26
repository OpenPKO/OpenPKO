using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    public class ProjectileGroupTableUnit(ClientTables tables, ProjectileTableUnit projectiles) : ITableUnit
    {
        private const ProjectileEmission LastEmission = ProjectileEmission.Sequence;

        public string Name => "projectile-groups";

        public string Path => ProjectileGroupTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            var entries = tables.ProjectileGroups?.Select(Entry).Where(entry => entry != null).ToList();

            if (entries != null)
            {
                ProjectileTableUnit.CheckSkills(tables.Skills, ProjectileTableUnit.FirstGroupSkyEffect, entries,
                    "projectile group");
            }

            return entries;
        }

        private ProjectileGroupEntry Entry(MagicGroupInfoRecord row)
        {
            var context = $"magicgroupinfo {row.Id}";

            if (row.EmissionType < 0 || row.EmissionType > (int)LastEmission)
            {
                Log.Warning($"{context}: emission type {row.EmissionType} is not an emission of the original, skipped");

                return null;
            }

            var missing = row.EffectIds.Where(id => !projectiles.Emits(id)).ToArray();

            if (missing.Length > 0)
            {
                Log.Warning($"{context}: projectiles {string.Join(", ", missing)} are not in the projectile table, "
                            + "skipped");

                return null;
            }

            return new ProjectileGroupEntry
            {
                Id = row.Id,
                Members = row.EffectIds
                    .Select((id, index) => new ProjectileGroupMember
                    {
                        ProjectileId = id, Count = row.Counts.ElementAtOrDefault(index),
                    })
                    .ToArray(),
                Emission = (ProjectileEmission)row.EmissionType,
            };
        }
    }
}
