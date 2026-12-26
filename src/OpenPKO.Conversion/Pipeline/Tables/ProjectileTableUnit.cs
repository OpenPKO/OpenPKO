using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    public class ProjectileTableUnit : ITableUnit
    {
        public const int FirstGroupSkyEffect = 2000;

        private readonly ClientTables _tables;

        private readonly SourcePaths _source;

        private const string ModelEffectExtension = ".eff";

        private const string ParticleEffectExtension = ".par";

        private const string NoResult = "0";

        private const int NumericNameLength = 8;

        private const int NoDummy = -1;

        public const int FirstProjectileSkyEffect = 1000;

        private const int SkyEffectRangeLength = 1000;

        private const ProjectileMotion LastMotion = ProjectileMotion.Distance;

        private readonly Lazy<List<ProjectileEntry>> _entries;

        private HashSet<string> _effectFiles;

        public ProjectileTableUnit(ClientTables tables, SourcePaths source)
        {
            _tables = tables;
            _source = source;
            _entries = new Lazy<List<ProjectileEntry>>(ReadEntries);
        }

        public string Name => "projectiles";

        public string Path => ProjectileTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return _entries.Value;
        }

        public bool Emits(int projectileId)
        {
            return _entries.Value?.Any(entry => entry.Id == projectileId) == true;
        }

        public static void CheckSkills(IEnumerable<SkillInfoRecord> skills, int firstSkyEffect,
            IEnumerable<TableEntry> entries, string kind)
        {
            var ids = entries.Select(entry => entry.Id).ToHashSet();

            foreach (var skill in skills ?? [])
            {
                var id = skill.SkyEffect - firstSkyEffect;

                if (id is >= 0 and < SkyEffectRangeLength && !ids.Contains(id))
                {
                    Log.Warning($"skillinfo {skill.Id}: {kind} {id} is not in the {kind} table");
                }
            }
        }

        private List<ProjectileEntry> ReadEntries()
        {
            var entries = _tables.Projectiles?.Select(Entry).Where(entry => entry != null).ToList();

            if (entries != null)
            {
                CheckSkills(_tables.Skills, FirstProjectileSkyEffect, entries, "projectile");
            }

            return entries;
        }

        private ProjectileEntry Entry(MagicSingleInfoRecord row)
        {
            var context = $"magicsingleinfo {row.Id}";

            if (row.MotionType < 0 || row.MotionType > (int)LastMotion)
            {
                Log.Warning($"{context}: motion type {row.MotionType} is not a motion of the original, skipped");

                return null;
            }

            if (row.Models.Length == 0)
            {
                Log.Warning($"{context}: names no model effect, skipped");

                return null;
            }

            if (row.DummyIndices.Any(dummy => dummy != NoDummy))
            {
                Log.Warning($"{context}: binds a particle effect to a model effect dummy, which is not supported, "
                            + "skipped");

                return null;
            }

            var modelEffects = row.Models.Select(name => FindModelEffect(name, context)).ToArray();
            var particleEffects = row.Particles.Select(name => FindParticleEffect(name, context)).ToArray();
            var result = row.ResultParticle == NoResult ? null : FindParticleEffect(row.ResultParticle, context);

            if (modelEffects.Contains(null) || particleEffects.Contains(null)
                                            || (row.ResultParticle != NoResult && result == null))
            {
                return null;
            }

            return new ProjectileEntry
            {
                Id = row.Id,
                ModelEffects = modelEffects,
                Speed = row.Velocity,
                ParticleEffects = particleEffects,
                Motion = (ProjectileMotion)row.MotionType,
                LightId = row.LightId,
                ResultParticleEffect = result,
            };
        }

        private string FindModelEffect(string fileName, string context)
        {
            if (fileName.EndsWith(ModelEffectExtension, StringComparison.OrdinalIgnoreCase) && IsEffectFile(fileName))
            {
                return System.IO.Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
            }

            Log.Warning($"{context}: '{fileName}' names no model effect, skipped");

            return null;
        }

        private string FindParticleEffect(string name, string context)
        {
            var fileName = (name.All(char.IsAsciiDigit) ? name.PadLeft(NumericNameLength, '0') : name)
                           + ParticleEffectExtension;

            if (IsEffectFile(fileName))
            {
                return System.IO.Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
            }

            Log.Warning($"{context}: '{name}' names no particle effect, skipped");

            return null;
        }

        private bool IsEffectFile(string fileName)
        {
            _effectFiles ??= Directory.Exists(_source.Effects)
                ? new HashSet<string>(Directory.GetFiles(_source.Effects).Select(System.IO.Path.GetFileName),
                    StringComparer.OrdinalIgnoreCase)
                : [];

            return _effectFiles.Contains(fileName);
        }
    }
}
