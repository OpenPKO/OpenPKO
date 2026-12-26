using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Combat;

public record MonsterInfo(
    CharacterEntry Monster,
    ItemTable Items,
    int PlayerLevel,
    float DropRate,
    float ExperienceRate)
{
    public const int LootLimit = 15;

    private const int HighLevelDifference = 4;

    private const int LowLevelDifference = -10;

    private const int LowLevelOffset = 10;

    private const double HighLevelStep = 0.4;

    private const double LowLevelStep = 0.1;

    private const double HighLevelDivisorLimit = 10;

    private const double LowLevelDivisorLimit = 4;

    private const float AttackTimeScale = 100f;

    private const float PercentPerFraction = 100f;

    public IReadOnlyList<MonsterInfoRow> Stats =>
    [
        Row("monster-info.experience", Number(CalculateExperience())),
        Row("monster-info.max-hp", Number(Monster.Stats.Hp)),
        Row("monster-info.attack", new LocalizedText("monster-info.range", new Dictionary<string, object>
        {
            ["min"] = Monster.Stats.MinAttack, ["max"] = Monster.Stats.MaxAttack,
        })),
        Row("monster-info.hit-rate", Number(Monster.Stats.HitRate)),
        Row("monster-info.dodge", Number(Monster.Stats.DodgeRate)),
        Row("monster-info.defense", Number(Monster.Stats.Defense)),
        Row("monster-info.physical-resist", Number(Monster.Stats.PhysicalResist)),
        Row("monster-info.attack-speed", Monster.Stats.AttackSpeed > 0f
            ? Value("monster-info.seconds", "seconds", AttackTimeScale / Monster.Stats.AttackSpeed)
            : new LocalizedText("monster-info.none")),
        Row("monster-info.move-speed", Value("monster-info.meters-per-second", "speed", Monster.Stats.MoveSpeed)),
    ];

    public IReadOnlyList<MonsterInfoRow> Behaviour =>
    [
        Row("monster-info.attacks-on-sight",
            new LocalizedText(Monster.Ai.Type > AiType.Defensive ? "monster-info.yes" : "monster-info.no")),
        Row("monster-info.attack-range", Value("monster-info.meters", "distance", Monster.Stats.AttackRange)),
        Row("monster-info.critical-rate",
            Value("monster-info.percent", "percent", Monster.Stats.CriticalChance * PercentPerFraction)),
    ];

    public IReadOnlyList<MonsterLoot> Loot => ListLoot(Monster.Loot, DropRate);

    // TODO: the server drops quest loot through its own Lua script; check whether the drop rate applies to it.
    public IReadOnlyList<MonsterLoot> QuestLoot => ListLoot(Monster.QuestLoot, 1f);

    private double CalculateExperience()
    {
        var levelDifference = PlayerLevel - Monster.Level;
        var divisor = levelDifference switch
        {
            >= HighLevelDifference => Math.Min(HighLevelDivisorLimit,
                1 + (HighLevelStep * Math.Abs(levelDifference - HighLevelDifference))),
            <= LowLevelDifference => Math.Min(LowLevelDivisorLimit,
                1 + (LowLevelStep * Math.Abs(levelDifference - LowLevelOffset))),
            _ => 1
        };

        return Math.Floor(Math.Max(1, Monster.Experience / divisor)) * ExperienceRate;
    }

    private IReadOnlyList<MonsterLoot> ListLoot(IEnumerable<LootItem> loot, float dropRate)
    {
        return loot
            .Select(lootItem => Items.TryGetById(lootItem.ItemId, out var item)
                ? new MonsterLoot(item, Math.Min(1f, lootItem.Chance * dropRate))
                : null)
            .OfType<MonsterLoot>()
            .OrderByDescending(lootItem => lootItem.Chance)
            .Take(LootLimit)
            .ToList();
    }

    private static MonsterInfoRow Row(string labelKey, LocalizedText value)
    {
        return new MonsterInfoRow(new LocalizedText(labelKey), value);
    }

    private static LocalizedText Number(object value)
    {
        return Value("monster-info.number", "value", value);
    }

    private static LocalizedText Value(string key, string name, object value)
    {
        return new LocalizedText(key, new Dictionary<string, object> { [name] = value });
    }
}
