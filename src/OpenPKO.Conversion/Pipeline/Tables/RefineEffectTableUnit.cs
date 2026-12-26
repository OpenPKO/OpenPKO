using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Conversion.Textures;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps every itemrefineinfo row to the refine effects of its item: for each refine type, character and refine
    /// level, the effect id, the item dummy and the scale. The original reads the effects of a character from the
    /// first slots of the itemrefineeffectinfo row, up to the count of slots that name an effect for it, and plays the
    /// effect id × 10 + level. A slot in that range that names no effect, a refine effect row that does not exist and
    /// an effect id that sceneffectinfo does not carry are logged and do not emit. The light id of the row names an
    /// item.lit entry, and the refine level names its light, whose texture is converted next to the item textures.
    /// </summary>
    public class RefineEffectTableUnit(ClientTables tables, ConversionSettings settings) : ITableUnit
    {
        private const int CharacterCount = 4;

        private const int NoLight = 0;

        private const int ScrollAnimationType = 5;

        private const int AdditiveTransparencyType = 1;

        private const int LevelCount = 4;

        private const int EffectIdsPerLevel = 10;

        private readonly HashSet<string> _warnings = [];

        private readonly Dictionary<string, string> _textures = [];

        public string Name => "refine-effects";

        public string Path => RefineEffectTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            foreach (var refineEffect in tables.RefineEffects ?? Enumerable.Empty<ItemRefineEffectInfoRecord>())
            {
                CheckEffectIds(refineEffect);
            }

            return tables.Refines?.Select(row => new RefineEffectEntry
                {
                    Id = row.Id, Effects = SelectEffects(row), Lights = SelectLights(row),
                })
                .ToList();
        }

        private RefineLight[] SelectLights(ItemRefineInfoRecord row)
        {
            var lights = new List<RefineLight>();

            for (var type = 0; type < row.EffectIds.Length; type++)
            {
                if (tables.RefineEffects == null
                    || !tables.RefineEffects.TryGetById(row.EffectIds[type], out var refineEffect)
                    || refineEffect.LightId == NoLight)
                {
                    continue;
                }

                for (var level = 0; level < LevelCount; level++)
                {
                    if (SelectTexture(refineEffect, level) is { } texturePath)
                    {
                        lights.Add(new RefineLight { RefineType = type + 1, Level = level, TexturePath = texturePath });
                    }
                }
            }

            return lights.ToArray();
        }

        private string SelectTexture(ItemRefineEffectInfoRecord refineEffect, int level)
        {
            var lightId = refineEffect.LightId;

            if (tables.ItemLights is not { } itemLights || lightId >= itemLights.Items.Count
                || level >= itemLights.Items[lightId].Lights.Count)
            {
                Warn($"itemrefineeffectinfo {refineEffect.Id}: light {lightId} has no level {level} in item.lit, "
                     + "skipped");

                return null;
            }

            var light = itemLights.Items[lightId].Lights[level];

            if (light.AnimationType != ScrollAnimationType || light.TransparencyType != AdditiveTransparencyType
                || light.Opacity != 1f)
            {
                Warn($"item.lit {lightId}: light {level} has animation type {light.AnimationType}, transparency type "
                     + $"{light.TransparencyType} and opacity {light.Opacity}, which convert as the scroll, additive "
                     + "and opaque");
            }

            if (!_textures.TryGetValue(light.File, out var texturePath))
            {
                texturePath = ConvertTexture(light.File);
                _textures[light.File] = texturePath;
            }

            return texturePath;
        }

        private string ConvertTexture(string fileName)
        {
            var source = TextureConversion.FindSource(settings.Source.TextureDir(ContentKind.Item), fileName);

            if (source == null)
            {
                Log.Warning($"item.lit: no source file for light texture {fileName}, skipped");

                return null;
            }

            var contentPath = OutputPaths.TextureContentPath(ContentKind.Item, fileName);
            var path = settings.Output.At(contentPath);

            if (!settings.Overwrite && File.Exists(path))
            {
                return contentPath;
            }

            try
            {
                var png = TextureConversion.ToPng(File.ReadAllBytes(source));

                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                File.WriteAllBytes(path, png);
            }
            catch (InvalidDataException exception)
            {
                Log.Warning($"item.lit: light texture '{source}'", exception);

                return null;
            }

            return contentPath;
        }

        private void CheckEffectIds(ItemRefineEffectInfoRecord refineEffect)
        {
            foreach (var baseId in refineEffect.EffectIds.SelectMany(slot => slot).Where(id => id != 0).Distinct())
            {
                for (var level = 0; level < LevelCount; level++)
                {
                    IsKnown(refineEffect, baseId * EffectIdsPerLevel + level);
                }
            }
        }

        private RefineEffect[] SelectEffects(ItemRefineInfoRecord row)
        {
            var effects = new List<RefineEffect>();

            for (var type = 0; type < row.EffectIds.Length; type++)
            {
                var refineEffectId = row.EffectIds[type];

                if (refineEffectId == 0)
                {
                    continue;
                }

                if (tables.RefineEffects == null
                    || !tables.RefineEffects.TryGetById(refineEffectId, out var refineEffect))
                {
                    Log.Warning($"itemrefineinfo {row.Id}: refine type {type + 1} names refine effect "
                                + $"{refineEffectId}, which itemrefineeffectinfo does not carry, skipped");

                    continue;
                }

                for (var character = 0; character < CharacterCount; character++)
                {
                    for (var slot = 0; slot < refineEffect.CharacterEffectCounts[character]; slot++)
                    {
                        effects.AddRange(SelectLevels(row, type + 1, refineEffect, character, slot));
                    }
                }
            }

            return effects.ToArray();
        }

        private IEnumerable<RefineEffect> SelectLevels(ItemRefineInfoRecord row, int refineType,
            ItemRefineEffectInfoRecord refineEffect, int character, int slot)
        {
            var baseId = refineEffect.EffectIds[slot][character];

            if (baseId == 0)
            {
                Warn($"itemrefineeffectinfo {refineEffect.Id}: slot {slot + 1} names no effect for character "
                     + $"{character + 1}, skipped");

                yield break;
            }

            for (var level = 0; level < LevelCount; level++)
            {
                var effectId = baseId * EffectIdsPerLevel + level;

                if (!IsKnown(refineEffect, effectId))
                {
                    continue;
                }

                yield return new RefineEffect
                {
                    RefineType = refineType,
                    CharacterId = character + 1,
                    Level = level,
                    EffectId = effectId,
                    Dummy = refineEffect.EffectDummies[slot],
                    Scale = row.CharacterEffectScales[character],
                };
            }
        }

        private bool IsKnown(ItemRefineEffectInfoRecord refineEffect, int effectId)
        {
            if (tables.Effects == null || tables.Effects.TryGetById(effectId, out _))
            {
                return true;
            }

            Warn($"itemrefineeffectinfo {refineEffect.Id}: effect {effectId} is not in sceneffectinfo, skipped");

            return false;
        }

        private void Warn(string message)
        {
            if (_warnings.Add(message))
            {
                Log.Warning(message);
            }
        }
    }
}
