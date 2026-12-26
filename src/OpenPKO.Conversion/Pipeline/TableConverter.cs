using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using OpenPKO.Contracts.Tables;
using OpenPKO.Conversion.Pipeline.Tables;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline
{
    /// <summary>
    /// What converting one table came to.
    /// </summary>
    public class TableResult(string name, ConversionOutcome outcome) : UnitResult(0, name, outcome)
    {
        public override IEnumerable<ModelArtifact> Artifacts => [];
    }

    /// <summary>
    /// Converts table units.
    /// </summary>
    public class TableConverter(ConversionSettings settings, ClientTables tables)
    {
        private readonly TableFormat _format = new TableFormat();

        private readonly IReadOnlyList<ITableUnit> _units = CreateUnits(settings, tables);

        public TableResult Convert(ITableUnit unit)
        {
            var entries = unit.Entries();

            if (entries == null)
            {
                Log.Error($"no source table for '{unit.Name}'");

                return new TableResult(unit.Name, ConversionOutcome.Failed);
            }

            var path = settings.Output.At(unit.Path);

            if (!settings.Overwrite && File.Exists(path))
            {
                return new TableResult(unit.Name, ConversionOutcome.Skipped);
            }

            Log.Info($"converting table '{unit.Name}'");

            Directory.CreateDirectory(Path.GetDirectoryName(path));

            using var stream = File.Create(path);

            _format.Write(stream, entries);

            return new TableResult(unit.Name, ConversionOutcome.Converted);
        }

        public IEnumerable<TableResult> ConvertAll(IProgress<ConversionProgress> progress = null,
            CancellationToken cancellation = default)
        {
            return Batch.Run(_units,
                unit => $"table {unit.Name}",
                Convert,
                unit => new TableResult(unit.Name, ConversionOutcome.Failed),
                progress, cancellation);
        }

        private static IReadOnlyList<ITableUnit> CreateUnits(ConversionSettings settings, ClientTables tables)
        {
            var projectiles = new ProjectileTableUnit(tables, settings.Source);
            var icons = new IconWriter(settings);
            var sounds = new SoundFileLookup(tables, settings.Source);

            return
            [
                new SceneObjectTableUnit(tables, settings.Source),
                new TerrainTableUnit(tables),
                new MapTableUnit(tables),
                new AreaTableUnit(tables, sounds),
                new NpcTableUnit(tables),
                new SpawnAreaTableUnit(tables),
                new MonsterListTableUnit(tables),
                new QuestTableUnit(tables),
                new TipTableUnit(tables),
                new NameFilterTableUnit(tables),
                new SceneEventTableUnit(tables, sounds),
                new CharacterTableUnit(tables, sounds),
                new JobTableUnit(),
                new ItemTableUnit(tables, icons, settings.Source),
                new ItemTypeTableUnit(),
                new ItemPrefixTableUnit(tables),
                new GemTableUnit(tables),
                new RigTableUnit(tables),
                new ShipTableUnit(tables),
                new ShipPartTableUnit(tables),
                new EffectTableUnit(tables, settings.Source),
                new RefineEffectTableUnit(tables, settings),
                projectiles,
                new ProjectileGroupTableUnit(tables, projectiles),
                new SkillTableUnit(tables, icons, sounds),
                new SkillStateTableUnit(tables, icons),
                new FairySkillTableUnit(tables)
            ];
        }
    }
}
