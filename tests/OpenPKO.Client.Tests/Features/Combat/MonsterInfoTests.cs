using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Combat;

public class MonsterInfoTests
{
    private static readonly ItemTable Items = new(Enumerable.Range(1, 20).Select(id => new ItemEntry { Id = id }));

    private static readonly CharacterEntry Yeti = new()
    {
        Id = 98, Name = "Yeti", Level = 31, Experience = 746,
        Stats = new CharacterStats
        {
            Hp = 1260, MinAttack = 128, MaxAttack = 193, HitRate = 101, DodgeRate = 101, Defense = 92,
            PhysicalResist = 13, AttackSpeed = 50f, MoveSpeed = 2.5f, AttackRange = 4f, CriticalChance = 0.1f,
        },
        Ai = new CharacterAi { Type = AiType.Aggressive },
    };

    [Test]
    public void The_stats_are_in_the_order_of_the_original_with_the_values_in_their_units()
    {
        var stats = Create().Stats;

        Assert.That(stats.Select(row => row.Label.Key), Is.EqualTo(new[]
        {
            "monster-info.experience", "monster-info.max-hp", "monster-info.attack", "monster-info.hit-rate",
            "monster-info.dodge", "monster-info.defense", "monster-info.physical-resist",
            "monster-info.attack-speed", "monster-info.move-speed",
        }));
        Assert.That(ValueOf(stats[1]), Is.EqualTo(1260));
        Assert.That(stats[2].Value.Key, Is.EqualTo("monster-info.range"));
        Assert.That(stats[2].Value.Arguments!["min"], Is.EqualTo(128));
        Assert.That(stats[2].Value.Arguments!["max"], Is.EqualTo(193));
        Assert.That(stats[7].Value.Key, Is.EqualTo("monster-info.seconds"));
        Assert.That(ValueOf(stats[7]), Is.EqualTo(2f));
        Assert.That(stats[8].Value.Key, Is.EqualTo("monster-info.meters-per-second"));
        Assert.That(ValueOf(stats[8]), Is.EqualTo(2.5f));
    }

    [Test]
    public void A_monster_with_no_attack_speed_shows_no_attack_time()
    {
        var monster = new CharacterEntry { Level = 1, Stats = new CharacterStats { AttackSpeed = 0f } };

        Assert.That(Create(monster).Stats[7].Value.Key, Is.EqualTo("monster-info.none"));
    }

    [Test]
    public void The_behaviour_rows_give_the_attack_range_in_meters_and_the_critical_rate_in_percent()
    {
        var behaviour = Create().Behaviour;

        Assert.That(behaviour[1].Value.Key, Is.EqualTo("monster-info.meters"));
        Assert.That(ValueOf(behaviour[1]), Is.EqualTo(4f));
        Assert.That(behaviour[2].Value.Key, Is.EqualTo("monster-info.percent"));
        Assert.That((float)ValueOf(behaviour[2]), Is.EqualTo(10f).Within(1e-4f));
    }

    [TestCase(AiType.None, "monster-info.no")]
    [TestCase(AiType.Passive, "monster-info.no")]
    [TestCase(AiType.Defensive, "monster-info.no")]
    [TestCase(AiType.Aggressive, "monster-info.yes")]
    [TestCase(AiType.AggressiveFleeing, "monster-info.yes")]
    [TestCase(AiType.PhantomBaron, "monster-info.yes")]
    public void A_monster_attacks_on_sight_when_its_ai_seeks_targets(AiType type, string key)
    {
        var monster = new CharacterEntry { Level = 1, Ai = new CharacterAi { Type = type } };

        Assert.That(Create(monster).Behaviour[0].Value.Key, Is.EqualTo(key));
    }

    [TestCase(32, 1f, 746)]
    [TestCase(35, 1f, 746)]
    [TestCase(36, 1f, 532)]
    [TestCase(60, 1f, 74)]
    [TestCase(22, 1f, 746)]
    [TestCase(21, 1f, 248)]
    [TestCase(1, 1f, 186)]
    [TestCase(32, 2.5f, 1865)]
    public void The_experience_follows_the_level_difference_rule_then_the_experience_rate(int playerLevel,
        float experienceRate, double experience)
    {
        var info = Create() with { PlayerLevel = playerLevel, ExperienceRate = experienceRate };

        Assert.That(ValueOf(info.Stats[0]), Is.EqualTo(experience));
    }

    [Test]
    public void The_experience_is_at_least_one_before_the_experience_rate()
    {
        var monster = new CharacterEntry { Level = 1, Experience = 3 };

        Assert.That(ValueOf((Create(monster) with { PlayerLevel = 99, ExperienceRate = 2f }).Stats[0]),
            Is.EqualTo(2d));
    }

    [Test]
    public void The_loot_chance_is_the_table_chance_times_the_drop_rate_and_stops_at_one()
    {
        var monster = new CharacterEntry
        {
            Loot = [new LootItem { ItemId = 1, Chance = 0.1f }, new LootItem { ItemId = 2, Chance = 0.6f }],
        };

        var loot = (Create(monster) with { DropRate = 2.5f }).Loot;

        Assert.That(loot.Select(item => item.Chance), Is.EqualTo(new[] { 1f, 0.25f }));
    }

    [Test]
    public void The_loot_holds_the_known_items_with_the_highest_chance_first_and_at_most_fifteen()
    {
        var monster = new CharacterEntry
        {
            Loot = Enumerable.Range(1, 20)
                .Select(id => new LootItem { ItemId = id, Chance = id / 100f })
                .Append(new LootItem { ItemId = 99, Chance = 1f })
                .ToArray(),
        };

        var loot = Create(monster).Loot;

        Assert.That(loot.Select(item => item.Item.Id), Is.EqualTo(Enumerable.Range(6, 15).Reverse()));
    }

    [Test]
    public void The_quest_loot_does_not_use_the_drop_rate()
    {
        var monster = new CharacterEntry { QuestLoot = [new LootItem { ItemId = 3, Chance = 0.2f }] };

        var questLoot = (Create(monster) with { DropRate = 2f }).QuestLoot;

        Assert.That(questLoot.Single().Chance, Is.EqualTo(0.2f));
    }

    private static MonsterInfo Create(CharacterEntry? monster = null)
    {
        var entry = monster ?? Yeti;

        return new MonsterInfo(entry, Items, entry.Level, 1f, 1f);
    }

    private static object ValueOf(MonsterInfoRow row)
    {
        return row.Value.Arguments!.Values.Single();
    }
}
