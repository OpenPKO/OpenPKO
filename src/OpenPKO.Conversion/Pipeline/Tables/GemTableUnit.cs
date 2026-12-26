using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps stoneinfo rows to gems: the name, the gem item, the color its
    /// name and socket show in, the refine glow class, the item types it can
    /// be socketed into, and the stat bonus per gem level that its hint
    /// function in scripts.lua gives. The hint text is a label such as
    /// "Gem Bonus Attack +"; the label names the stats. A gem whose hint
    /// function is missing, is not a level formula or has an unknown label
    /// is reported and has no bonus.
    /// </summary>
    public class GemTableUnit(ClientTables tables) : ITableUnit
    {
        private const string RepeatedLead = "Gem Bonus ";

        private const float PercentPerFraction = 100f;

        private static readonly Dictionary<string, CharacterStat[]> LabelStats = new()
        {
            ["Attack"] = [CharacterStat.MinAttack, CharacterStat.MaxAttack],
            ["Hit Rate"] = [CharacterStat.HitRate],
            ["Defense"] = [CharacterStat.Defense],
            ["Max HP"] = [CharacterStat.Hp],
            ["Max SP"] = [CharacterStat.Sp],
            ["Dodge"] = [CharacterStat.DodgeRate],
            ["Resist"] = [CharacterStat.PhysicalResist],
            ["Critical hit-rate"] = [CharacterStat.CriticalChance],
            ["Strength"] = [CharacterStat.Strength],
            ["Agility"] = [CharacterStat.Agility],
            ["Accuracy"] = [CharacterStat.Accuracy],
            ["Added Accuracy"] = [CharacterStat.Accuracy],
            ["Constitution"] = [CharacterStat.Constitution],
            ["Spirit"] = [CharacterStat.Spirit],
        };

        public string Name => "gems";

        public string Path => GemTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            return tables.Stones?.Select(Entry);
        }

        private GemEntry Entry(StoneInfoRecord stone)
        {
            return new GemEntry
            {
                Id = stone.Id,
                Name = stone.Name,
                ItemId = stone.ItemId,
                Color = new Rgb((byte)(stone.ItemRgb >> 16), (byte)(stone.ItemRgb >> 8), (byte)stone.ItemRgb),
                GlowClass = stone.Type,
                ItemTypeIds = stone.EquipPositions?.Where(type => type > 0).ToArray() ?? [],
                Bonus = SelectBonus(stone),
            };
        }

        private Dictionary<CharacterStat, ItemStatBonus> SelectBonus(StoneInfoRecord stone)
        {
            if (tables.GemHints == null || !tables.GemHints.Hints.TryGetValue(stone.HintFunction ?? string.Empty, out var hint))
            {
                Log.Warning($"gem {stone.Id} '{stone.Name}': hint '{stone.HintFunction}' is not a level formula, "
                            + "the gem has no bonus");

                return [];
            }

            var label = (hint.Text.StartsWith(RepeatedLead, StringComparison.Ordinal)
                ? hint.Text.Substring(RepeatedLead.Length)
                : hint.Text).TrimEnd(' ', '+');

            if (!LabelStats.TryGetValue(label, out var stats))
            {
                Log.Warning($"gem {stone.Id} '{stone.Name}': hint label '{label}' names no stat, the gem has no bonus");

                return [];
            }

            return stats.ToDictionary(stat => stat, stat =>
            {
                var perLevel = stat == CharacterStat.CriticalChance
                    ? hint.Factor / PercentPerFraction
                    : hint.Factor;

                return new ItemStatBonus { Min = perLevel, Max = perLevel };
            });
        }
    }
}
