using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using OpenPKO.Logging;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Pipeline
{
    /// <summary>
    /// An iteminfo unit. The item's identity plus the module each player
    /// model wears or holds it as, and the model it shows on the ground.
    /// </summary>
    public class ItemResult : UnitResult
    {
        public ItemResult(int id, string name, ConversionOutcome outcome, bool wearable,
            IReadOnlyList<string> modules, IReadOnlyList<ModelArtifact> moduleArtifacts,
            ModelArtifact groundModelArtifact = null)
            : base(id, name, outcome)
        {
            Wearable = wearable;
            Modules = modules;
            ModuleArtifacts = moduleArtifacts;
            GroundModelArtifact = groundModelArtifact;
        }

        /// <summary>
        /// Whether the item is worn as a skinned body part rather than held.
        /// </summary>
        public bool Wearable { get; }

        public IReadOnlyList<string> Modules { get; }

        public IReadOnlyList<ModelArtifact> ModuleArtifacts { get; }

        public ModelArtifact GroundModelArtifact { get; }

        public override IEnumerable<ModelArtifact> Artifacts =>
            ModuleArtifacts.Append(GroundModelArtifact).Where(artifact => artifact != null);
    }

    /// <summary>
    /// Converts iteminfo units. An item names up to one module per player
    /// model, wearables live under the client's character models and held
    /// items under its item models, with a fallback to the other folder. A
    /// full item run also converts the ground model of each item.
    /// It also converts the system item
    /// models that the original client loads by file name, with no lit subset.
    /// </summary>
    public class ItemConverter
    {
        public const int Models = 4;

        public static readonly IReadOnlyList<string> HeadMarkModels =
            ["sighyellow.lgo", "sighgreen.lgo", "sighgray.lgo", "gm.lgo", "hd.lgo"];

        public static readonly IReadOnlyList<string> StallModels = ["baitan1.lgo", "baitan2.lgo", "baitan3.lgo"];

        public static readonly IReadOnlyList<string> SystemModels =
            ["target.lgo", "targeta.lgo", "rot.lgo", .. HeadMarkModels, .. StallModels];

        private readonly ConversionSettings _settings;
        private readonly ClientTables _tables;
        private readonly ModelConverter _models;

        public ItemConverter(ConversionSettings settings, ClientTables tables, ModelConverter models)
        {
            _settings = settings;
            _tables = tables;
            _models = models;
        }

        public ItemResult Convert(int id)
        {
            if (_tables.Items == null || !_tables.Items.TryGetById(id, out var item))
            {
                Log.Error($"no iteminfo row {id}");

                return new ItemResult(id, null, ConversionOutcome.Failed, false,
                    new string[Models], new ModelArtifact[Models]);
            }

            return ConvertModules(item);
        }

        public IEnumerable<ItemResult> ConvertAll(IProgress<ConversionProgress> progress = null,
            CancellationToken cancellation = default)
        {
            var rows = _tables.Items?.ToList() ?? new List<ItemInfoRecord>();

            var items = Batch.Run(rows,
                item => $"item {item.Id}",
                item => ConvertModules(item),
                item => new ItemResult(item.Id, item.Name, ConversionOutcome.Failed,
                    ItemModules.IsWearable(item.Type), new string[Models], new ModelArtifact[Models]),
                progress, cancellation);
            var systemModels = Batch.Run(SystemModels,
                fileName => $"system item model {fileName}",
                ConvertSystemModel,
                fileName => new ItemResult(0, fileName, ConversionOutcome.Failed, false, [], []),
                progress, cancellation);

            return items.Concat(systemModels);
        }

        private ItemResult ConvertSystemModel(string fileName)
        {
            var artifact = _models.Convert(_settings.Source.Model(ContentKind.Item, fileName), hasLitSubset: false,
                isUnlit: HeadMarkModels.Contains(fileName));

            return new ItemResult(0, fileName, artifact?.Outcome ?? ConversionOutcome.Failed, false, [],
                artifact == null ? [] : [artifact]);
        }

        public ItemResult ConvertModules(ItemInfoRecord item, int? model = null)
        {
            Log.Info($"converting item {item.Id} '{item.Name}'");

            var wearable = ItemModules.IsWearable(item.Type);
            var modules = new string[Models];
            var artifacts = new ModelArtifact[Models];
            var groundArtifact = model == null ? ConvertGroundModel(item) : null;

            for (var i = 0; i < Models; i++)
            {
                if (ItemModules.TryGetModule(item, i, out var module))
                {
                    modules[i] = module;
                }
            }

            if (modules.All(module => module == null))
            {
                Log.Warning($"item {item.Id} '{item.Name}' has no models for any model");

                return new ItemResult(item.Id, item.Name, groundArtifact?.Outcome ?? ConversionOutcome.Skipped,
                    wearable, modules, artifacts, groundArtifact);
            }

            if (model != null && ModuleFor(modules, model.Value) == null)
            {
                Log.Warning($"item {item.Id} '{item.Name}' has no model for model {model.Value}");

                return new ItemResult(item.Id, item.Name, ConversionOutcome.Failed, wearable, modules, artifacts);
            }

            for (var i = 0; i < Models; i++)
            {
                if (modules[i] == null || (model != null && model.Value != i))
                {
                    continue;
                }

                artifacts[i] = ConvertModule(item, wearable, modules[i]);
            }

            return new ItemResult(item.Id, item.Name, Outcome([.. artifacts, groundArtifact]), wearable, modules,
                artifacts, groundArtifact);
        }

        private ModelArtifact ConvertGroundModel(ItemInfoRecord item)
        {
            if (!ItemModules.TryGetGroundModule(item, out var module))
            {
                return null;
            }

            var path = _settings.Source.Model(ContentKind.Item, module + ".lgo");

            return File.Exists(path) ? _models.Convert(path) : null;
        }

        private static string ModuleFor(IReadOnlyList<string> modules, int model)
        {
            return model >= 0 && model < modules.Count ? modules[model] : null;
        }

        private ModelArtifact ConvertModule(ItemInfoRecord item, bool wearable, string module)
        {
            var source = FindSource(item, wearable, module);

            if (source != null)
            {
                return _models.Convert(source);
            }

            Log.Warning($"item {item.Id} '{item.Name}': no source file for module {module}");

            return null;
        }

        private string FindSource(ItemInfoRecord item, bool wearable, string module)
        {
            var preferred = wearable ? "character" : "item";
            var other = wearable ? "item" : "character";
            var path = _settings.Source.Model(preferred, module + ".lgo");

            if (File.Exists(path))
            {
                return path;
            }

            path = _settings.Source.Model(other, module + ".lgo");

            if (!File.Exists(path))
            {
                return null;
            }

            Log.Warning($"item {item.Id} '{item.Name}' (type {item.Type}): module " +
                        $"{module} found under model/{other} instead of model/{preferred}");

            return path;
        }

        private static ConversionOutcome Outcome(IReadOnlyList<ModelArtifact> artifacts)
        {
            if (artifacts.Any(artifact => artifact?.Outcome == ConversionOutcome.Converted))
            {
                return ConversionOutcome.Converted;
            }

            return artifacts.Any(artifact => artifact != null)
                ? ConversionOutcome.Skipped
                : ConversionOutcome.Failed;
        }
    }
}
