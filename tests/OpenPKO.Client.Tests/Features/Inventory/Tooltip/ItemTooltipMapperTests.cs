using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Color = Godot.Color;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Tests.Features.Inventory.Tooltip;

public class ItemTooltipMapperTests
{
    private const int Lance = 1;

    private const int Phyllis = 3;

    private const int Swordsman = 1;

    private const int Hunter = 2;

    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);

    private static readonly ItemTooltipMapper Mapper = new(
        new ItemTable([
            new ItemEntry { Id = 1143, Name = "Ship Flamer Lv1", TypeId = 71 },
            new ItemEntry { Id = 4423, Name = "Pointed Goat Horn", TypeId = 41 },
            new ItemEntry { Id = 3999, Name = "Ash Wood Strip", TypeId = 41 },
            new ItemEntry { Id = 3116, Name = "Elven Fruit", TypeId = 31 },
        ]),
        new ItemTypeTable([
            new ItemTypeEntry { Id = 1, Name = "Sword" },
            new ItemTypeEntry { Id = 22, Name = "Body armor" },
            new ItemTypeEntry { Id = 23, Name = "Gloves" },
            new ItemTypeEntry { Id = 26, Name = "Ring" },
            new ItemTypeEntry { Id = 31, Name = "Consumable" },
            new ItemTypeEntry { Id = 49, Name = "Gem" },
            new ItemTypeEntry { Id = 69, Name = "Blueprint" },
        ]),
        new ItemPrefixTable([new ItemPrefixEntry { Id = 36, Name = "Uncommon" }]),
        new GemTable([
            new GemEntry
            {
                Id = 1, Name = "Fiery Gem", ItemId = 878, Color = new Rgb(0xF6, 0xD2, 0x43), ItemTypeIds = [1, 22, 58],
                Bonus = new Dictionary<CharacterStat, ItemStatBonus>
                {
                    [CharacterStat.MinAttack] = new() { Min = 4, Max = 4 },
                    [CharacterStat.MaxAttack] = new() { Min = 4, Max = 4 },
                },
            },
            new GemEntry { Id = 2, Name = "Key of Apollo", ItemId = 2911, Color = new Rgb(0xFF, 0xA5, 0x00) },
            new GemEntry
            {
                Id = 10, Name = "Gem of Striking", ItemId = 861, Color = new Rgb(0xEB, 0x4E, 0x68),
                Bonus = new Dictionary<CharacterStat, ItemStatBonus>
                {
                    [CharacterStat.Accuracy] = new() { Min = 5, Max = 5 },
                },
            },
            new GemEntry
            {
                Id = 90, Name = "Test Gem of Many Stats", ItemId = 9900, Color = new Rgb(0x71, 0x58, 0xE2),
                Bonus = new Dictionary<CharacterStat, ItemStatBonus>
                {
                    [CharacterStat.MinAttack] = new() { Min = 2, Max = 2 },
                    [CharacterStat.MaxAttack] = new() { Min = 2, Max = 3 },
                    [CharacterStat.CriticalChance] = new() { Min = 0.1f, Max = 0.1f },
                },
            },
        ]),
        new FairySkillTable([
            new FairySkillEntry { Id = 1, Name = "Novice Protection", TypeId = 1, Level = 1 },
            new FairySkillEntry { Id = 6, Name = "Expert Berserk", TypeId = 2, Level = 3 },
            new FairySkillEntry { Id = 14, Name = "Standard Meditation", TypeId = 5, Level = 2 },
            new FairySkillEntry { Id = 19, Name = "Novice Manufacturing", TypeId = 13, Level = 1 },
        ]),
        new JobTable([
            new JobEntry { Id = Swordsman, Name = "Swordsman" }, new JobEntry { Id = Hunter, Name = "Hunter" },
            new JobEntry { Id = 8, Name = "Champion" },
        ]),
        Characters("Lance", "Carsise", "Phyllis", "Ami"));

    private static readonly CharacterState Wearer = BuildWearer(Lance, level: 20, Swordsman);

    private static readonly ItemEntry Sword = new()
    {
        Id = 1, Name = "Short Sword", TypeId = 1, EquipSlots = [9, 6], CanTrade = true, CanThrow = true,
        CanDelete = true, MaxStackSize = 1, Price = 1015, RequiredLevel = 10, RequiredJobIds = [1, 8], RequiredCharacterIds = [1, 2],
        Stats = new Dictionary<CharacterStat, ItemStatBonus>
        {
            [CharacterStat.Strength] = new() { Min = 2, Max = 10 },
            [CharacterStat.AttackSpeed] = new() { Percent = 0.05f },
            [CharacterStat.Luck] = new() { Percent = 0.015f },
            [CharacterStat.MinAttack] = new() { Min = 30, Max = 58 },
            [CharacterStat.MaxAttack] = new() { Min = 38, Max = 70 },
        },
    };

    private static readonly ItemEntry Gloves = new()
    {
        Id = 2, Name = "Leather Gloves", TypeId = 23, EquipSlots = [3], CanTrade = true, CanThrow = true,
        CanDelete = true, MaxStackSize = 1,
        Stats = new Dictionary<CharacterStat, ItemStatBonus>
        {
            [CharacterStat.Defense] = new() { Min = 4, Max = 6 },
            [CharacterStat.HitRate] = new() { Min = 3, Max = 5 },
        },
    };

    private static readonly ItemEntry Ring = new()
    {
        Id = 3, Name = "Final Perseverance", TypeId = 26, EquipSlots = [7, 8], CanTrade = true, CanDelete = true,
        MaxStackSize = 1,
    };

    private static readonly ItemEntry Robe = new()
    {
        Id = 5343, Name = "Alluring Grand Robe", TypeId = 22, EquipSlots = [21], MaxStackSize = 1,
    };

    private static readonly ItemEntry Potion = new()
    {
        Id = 1847, Name = "Elven Fruit", TypeId = 31, CanTrade = true, CanThrow = true,
        CanDelete = true, MaxStackSize = 99, Price = 50, Description = "Restores 150 SP.",
    };

    private static readonly ItemEntry FieryGem = new()
    {
        Id = 878, Name = "Fiery Gem", TypeId = 49, MaxStackSize = 99, Description = "Socket into a weapon.",
    };

    private static readonly ItemEntry Pouch = new() { Id = 949, Name = "Herbal Pouch", TypeId = 42, MaxStackSize = 99 };

    private static readonly ItemEntry ManufacturingBlueprint = new()
    {
        Id = 2300, Name = "Manufacturing Blueprint", TypeId = 69, MaxStackSize = 1, CanTrade = true,
        Description = "Used for manufacturing.",
    };

    [TestCase(0, 0)]
    [TestCase(1_000, 1)]
    [TestCase(2_990, 2)]
    [TestCase(3_000, 3)]
    [TestCase(4_500, 4)]
    [TestCase(9_000, 9)]
    [TestCase(19_000, 9)]
    public void Gear_takes_its_rarity_from_the_hundreds_digit_of_its_energy_over_10(int maxEnergy, int rarity)
    {
        Assert.That(Map(Sword, BuildItem(Sword, maxEnergy: maxEnergy)).Rarity, Is.EqualTo(rarity));
    }

    [Test]
    public void The_last_two_digits_of_the_energy_over_10_name_the_prefix_of_gear()
    {
        var description = Map(Sword, BuildItem(Sword, maxEnergy: 3_360));

        Assert.That(description.Name, Is.EqualTo("Uncommon Short Sword"));
        Assert.That(description.Rarity, Is.EqualTo(3));
    }

    [Test]
    public void Gear_whose_prefix_digits_name_no_prefix_keeps_its_own_name()
    {
        Assert.That(Map(Sword, BuildItem(Sword, maxEnergy: 3_450)).Name, Is.EqualTo("Short Sword"));
    }

    [Test]
    public void An_item_that_is_not_gear_has_no_rarity_whatever_its_energy()
    {
        var description = Map(Potion, BuildItem(Potion, maxEnergy: 9_360));

        Assert.That(description.Name, Is.EqualTo("Elven Fruit"));
        Assert.That(description.Rarity, Is.Null);
    }

    [Test]
    public void An_item_of_the_quest_type_is_a_quest_item()
    {
        Assert.That(Map(Pouch, BuildItem(Pouch)).IsQuestItem, Is.True);
    }

    [Test]
    public void A_gem_is_named_in_its_own_color_and_its_ladder_shows_its_level()
    {
        var description = Map(FieryGem, BuildItem(FieryGem, maxEnergy: 3));

        Assert.That(description.GemColor, Is.EqualTo(new Color(0xF6D243FF)));
        Assert.That(description.Level, Is.Null, "the lit ladder row shows the level");
        Assert.That(description.Rows, Is.Empty, "the level ladder shows the gem bonus");
        Assert.That(description.Text, Is.Null, "the level ladder replaces the description");
    }

    [Test]
    public void A_gem_lists_its_bonus_at_its_own_level_and_the_two_levels_on_each_side()
    {
        Assert.That(Map(FieryGem, BuildItem(FieryGem, maxEnergy: 4)).GemLevels.Select(LadderLineOf), Is.EqualTo(new[]
        {
            new LadderLine(2, "inventory.row.attack +8", false), new LadderLine(3, "inventory.row.attack +12", false),
            new LadderLine(4, "inventory.row.attack +16", true), new LadderLine(5, "inventory.row.attack +20", false),
            new LadderLine(6, "inventory.row.attack +24", false),
        }), "an equal min and max attack bonus is one attack line");
    }

    [Test]
    public void A_gem_bonus_line_names_each_stat_with_its_localized_name()
    {
        var gemOfStriking = new ItemEntry { Id = 861, Name = "Gem of Striking", TypeId = 49 };
        var aura = new ItemEntry { Id = 9900, Name = "Test Gem of Many Stats", TypeId = 49 };

        Assert.That(BonusLinesOf(Map(gemOfStriking, BuildItem(gemOfStriking, maxEnergy: 1)).GemLevels[0].Bonuses),
            Is.EqualTo(new[] { new BonusLine("inventory.stat.accuracy", "+5") }));
        Assert.That(BonusLinesOf(Map(aura, BuildItem(aura, maxEnergy: 1)).GemLevels[1].Bonuses), Is.EqualTo(new[]
        {
            new BonusLine("inventory.stat.min-attack", "+4"), new BonusLine("inventory.stat.max-attack", "+4"),
            new BonusLine("inventory.stat.critical-chance", "+20%"),
        }), "a min and max attack bonus that differ stay two lines");
    }

    [TestCase(1, 1, 5)]
    [TestCase(2, 1, 5)]
    [TestCase(8, 5, 9)]
    [TestCase(9, 5, 9)]
    public void A_gem_near_the_first_or_the_top_level_still_lists_five_levels(int level, int first, int last)
    {
        var levels = Map(FieryGem, BuildItem(FieryGem, maxEnergy: level)).GemLevels;

        Assert.That(levels.Select(gemLevel => gemLevel.Level), Is.EqualTo(Enumerable.Range(first, last - first + 1)));
        Assert.That(levels.Single(gemLevel => gemLevel.IsCurrent).Level, Is.EqualTo(level));
    }

    [Test]
    public void A_gem_with_no_bonus_lists_no_levels_and_keeps_its_description()
    {
        var key = new ItemEntry { Id = 2911, Name = "Key of Apollo", TypeId = 49, Description = "Opens the black box." };

        var description = Map(key, BuildItem(key, maxEnergy: 1));

        Assert.That(description.GemLevels, Is.Empty);
        Assert.That(description.Level, Is.EqualTo(1), "the energy of a gem is its level");
        Assert.That(description.Text, Is.EqualTo("Opens the black box."));
    }

    [Test]
    public void A_gem_names_the_item_types_it_fits_and_leaves_out_a_type_with_no_name()
    {
        Assert.That(Map(FieryGem, BuildItem(FieryGem, maxEnergy: 1)).ItemTypes,
            Is.EqualTo(new[] { "Sword", "Body armor" }));
        Assert.That(Map(Sword, BuildItem(Sword)).ItemTypes, Is.Empty, "only a gem fits into an item");
    }

    [Test]
    public void A_fairy_shows_its_stamina_and_its_growth_and_its_level_is_the_sum_of_its_attributes()
    {
        var fairy = new ItemEntry { Id = 183, Name = "Fairy of Luck", TypeId = 59, EquipSlots = [16] };
        var stats = new Dictionary<CharacterStat, float>
        {
            [CharacterStat.Strength] = 3, [CharacterStat.Agility] = 1, [CharacterStat.Spirit] = 2,
        };
        var item = new BagItem(fairy.Id, 0, 1, 240, 500, 90, 240, 0, true, true, false, 0, 0, 0, stats);

        var description = Map(fairy, item);

        Assert.That(description.Level, Is.EqualTo(6));
        Assert.That(description.Rows.Take(2), Is.EqualTo(new[]
        {
            new ItemRow(new LocalizedText("inventory.row.stamina"), "240 / 500", ItemRowKind.Stamina),
            new ItemRow(new LocalizedText("inventory.row.growth"), "90 / 240", ItemRowKind.Growth),
        }));
    }

    [Test]
    public void A_fairy_shows_the_names_of_its_three_fairy_skills_after_its_bonus_rows()
    {
        var fairy = new ItemEntry { Id = 183, Name = "Fairy of Luck", TypeId = 59, EquipSlots = [16] };
        var stats = new Dictionary<CharacterStat, float> { [CharacterStat.Luck] = 4 };
        var item = new BagItem(fairy.Id, 0, 1, 240, 500, 90, 240, 0, true, true, false, 0, 23_131_052, 0, stats);

        var description = Map(fairy, item);

        Assert.That(description.Rows.Skip(2), Is.EqualTo(new[]
        {
            new ItemRow(new LocalizedText("inventory.stat.luck"), "+4", ItemRowKind.Bonus),
            new ItemRow(new LocalizedText("inventory.row.fairy-skill"), "Expert Berserk", ItemRowKind.Stat),
            new ItemRow(new LocalizedText("inventory.row.fairy-skill"), "Novice Manufacturing", ItemRowKind.Stat),
            new ItemRow(new LocalizedText("inventory.row.fairy-skill"), "Standard Meditation", ItemRowKind.Stat),
        }));
    }

    [TestCase(71_011, new[] { "Novice Protection" })]
    [TestCase(1_000_011, new[] { "Novice Protection" })]
    [TestCase(10_000_000, new string[0])]
    [TestCase(0, new string[0])]
    public void A_fairy_skill_pair_with_type_0_or_with_no_table_row_shows_no_name(int number, string[] names)
    {
        var fairy = new ItemEntry { Id = 183, Name = "Fairy of Luck", TypeId = 67, EquipSlots = [16] };
        var item = new BagItem(fairy.Id, 0, 1, 240, 500, 90, 240, 0, true, true, false, 0, number, 0,
            new Dictionary<CharacterStat, float>());

        Assert.That(Map(fairy, item).Rows.Where(row => row.Label.Key == "inventory.row.fairy-skill")
            .Select(row => row.Value), Is.EqualTo(names));
    }

    [Test]
    public void A_fairy_number_does_not_read_as_sockets_or_gems()
    {
        var fairy = new ItemEntry { Id = 183, Name = "Fairy of Luck", TypeId = 59, EquipSlots = [16] };
        var item = new BagItem(fairy.Id, 0, 1, 240, 500, 90, 240, 0, true, true, false, 0, 2_000_010_011, 0,
            new Dictionary<CharacterStat, float>());

        var description = Map(fairy, item);

        Assert.That(description.Sockets, Is.Empty);
        Assert.That(description.Name, Is.EqualTo("Fairy of Luck"));
    }

    [Test]
    public void A_fairy_with_full_growth_shows_it_as_full()
    {
        var fairy = new ItemEntry { Id = 183, Name = "Fairy of Luck", TypeId = 59, EquipSlots = [16] };
        var item = new BagItem(fairy.Id, 0, 1, 500, 500, 240, 240, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());

        Assert.That(Map(fairy, item).Rows[1], Is.EqualTo(new ItemRow(new LocalizedText("inventory.row.growth"), "240 / 240", ItemRowKind.FullGrowth)));
        Assert.That(Map(fairy, item).Level, Is.Null, "a fairy with no attributes shows no level");
    }

    [Test]
    public void The_type_line_names_the_item_type()
    {
        Assert.That(Map(Sword, BuildItem(Sword)).TypeLine, Is.EqualTo("Sword"));
        Assert.That(Map(Potion, BuildItem(Potion)).TypeLine, Is.EqualTo("Consumable"));
    }

    [Test]
    public void The_type_line_of_an_apparel_item_names_the_apparel_slot_it_takes()
    {
        Assert.That(Map(Robe, BuildItem(Robe)).ApparelSlotLine,
            Is.EqualTo(new LocalizedText("inventory.apparel-slot.body")));
    }

    [TestCase(EquipmentSlot.RightHand, "inventory.slot.right-hand")]
    [TestCase(EquipmentSlot.LeftHand, "inventory.slot.left-hand")]
    [TestCase(EquipmentSlot.Ring2, "inventory.slot.ring-2")]
    [TestCase(EquipmentSlot.Bracelet1, "inventory.slot.bracelet-1")]
    [TestCase(EquipmentSlot.RearFairy, "inventory.slot.rear-fairy")]
    [TestCase(EquipmentSlot.BodyApparel, "inventory.apparel-slot.body")]
    public void An_equipment_slot_has_a_name(EquipmentSlot slot, string key)
    {
        Assert.That(ItemTooltipMapper.SlotNameOf(slot), Is.EqualTo(new LocalizedText(key)));
    }

    [Test]
    public void Every_equipment_slot_has_a_name()
    {
        Assert.That(Enum.GetValues<EquipmentSlot>().Select(ItemTooltipMapper.SlotNameOf), Has.None.EqualTo(new LocalizedText("inventory.slot.unknown")));
    }

    [Test]
    public void Apparel_shows_no_stats_and_only_the_characters_that_can_wear_it()
    {
        var robe = new ItemEntry
        {
            Id = 5341, Name = "Robe of the Chilling Heart", TypeId = 22, EquipSlots = [21], RequiredCharacterIds = [1, 3],
            RequiredLevel = 40, RequiredJobIds = [8],
            Stats = new Dictionary<CharacterStat, ItemStatBonus> { [CharacterStat.Defense] = new() { Min = 9 } },
        };
        var worn = BuildItem(robe, durability: 500, maxDurability: 500, maxEnergy: 0, instanceParameter: 5);

        var description = Map(robe, worn);

        Assert.That(description.Rarity, Is.Null);
        Assert.That(description.Level, Is.Null);
        Assert.That(description.Rows, Is.EqualTo(new[]
        {
            new ItemRow(new LocalizedText("inventory.row.character"), "Lance, Phyllis", ItemRowKind.Requirement),
        }));
    }

    [Test]
    public void A_character_requirement_shows_the_names_of_the_character_table()
    {
        var mapper = new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
            new FairySkillTable([]), new JobTable([]), Characters("Captain Lance", "Carsise", "Lady Phyllis"));
        var robe = new ItemEntry { Id = 5341, TypeId = 22, EquipSlots = [21], RequiredCharacterIds = [1, 3] };

        var description = mapper.Map(robe, BuildItem(robe), ItemPlace.Bag, Wearer, Now);

        Assert.That(description.Rows.Single(row => row.Label.Key == "inventory.row.character").Value,
            Is.EqualTo("Captain Lance, Lady Phyllis"));
    }

    [Test]
    public void An_item_type_with_no_name_has_no_type_line()
    {
        Assert.That(Map(Pouch, BuildItem(Pouch)).TypeLine, Is.Null);
    }

    [Test]
    public void The_low_byte_of_the_instance_parameter_is_the_level_of_gear()
    {
        Assert.That(Map(Sword, BuildItem(Sword, instanceParameter: 0x1_0007)).Level, Is.EqualTo(7));
        Assert.That(Map(Sword, BuildItem(Sword)).Level, Is.Null, "level 0 shows no level");
    }

    [Test]
    public void A_weapon_lists_attack_durability_and_effectiveness_then_requirements_then_bonuses()
    {
        var sword = BuildItem(Sword, durability: 180, maxDurability: 200, instanceParameter: 7);

        Assert.That(Map(Sword, sword).Rows, Is.EqualTo(new[]
        {
            new ItemRow(new LocalizedText("inventory.row.attack"), "30 – 38", ItemRowKind.Stat),
            new ItemRow(new LocalizedText("inventory.row.durability"), "180 / 200", ItemRowKind.Stat),
            new ItemRow(new LocalizedText("inventory.row.effectiveness"), "7%", ItemRowKind.Stat),
            new ItemRow(new LocalizedText("inventory.row.requires-level"), "10", ItemRowKind.Requirement),
            new ItemRow(new LocalizedText("inventory.row.character"), "Lance, Carsise", ItemRowKind.Requirement),
            new ItemRow(new LocalizedText("inventory.row.class"), "Swordsman, Champion", ItemRowKind.Requirement),
            new ItemRow(new LocalizedText("inventory.stat.luck"), "+1.5%", ItemRowKind.Bonus),
            new ItemRow(new LocalizedText("inventory.stat.attack-speed"), "+5%", ItemRowKind.Bonus),
            new ItemRow(new LocalizedText("inventory.stat.strength"), "+2", ItemRowKind.Bonus),
        }));
    }

    [Test]
    public void An_instance_stat_replaces_the_table_value_of_that_stat()
    {
        var sword = BuildItem(Sword, stats: new Dictionary<CharacterStat, float>
        {
            [CharacterStat.MinAttack] = 44, [CharacterStat.MaxAttack] = 61, [CharacterStat.Strength] = 7,
            [CharacterStat.DodgeRate] = -2,
        });

        var rows = Map(Sword, sword).Rows;

        Assert.That(rows[0], Is.EqualTo(new ItemRow(new LocalizedText("inventory.row.attack"), "44 – 61", ItemRowKind.Stat)));
        Assert.That(rows.Where(row => row.Kind == ItemRowKind.Bonus).Select(row => (row.Label.Key, row.Value)), Is.EqualTo(
            new[] { ("inventory.stat.luck", "+1.5%"), ("inventory.stat.attack-speed", "+5%"), ("inventory.stat.strength", "+7"), ("inventory.stat.dodge-rate", "-2") }));
    }

    [Test]
    public void A_flat_stat_shows_in_metres_and_a_chance_in_percent()
    {
        var boots = new ItemEntry
        {
            Id = 4, Name = "Swift Boots", TypeId = 31,
            Stats = new Dictionary<CharacterStat, ItemStatBonus>
            {
                [CharacterStat.AttackRange] = new() { Min = 1.5f },
                [CharacterStat.CriticalChance] = new() { Min = 0.05f },
                [CharacterStat.DropChanceBonus] = new() { Min = 0.02f },
                [CharacterStat.MoveSpeed] = new() { Min = 0.4f, Percent = 0.05f },
            },
        };

        Assert.That(Map(boots, BuildItem(boots)).Rows.Select(row => row.Value), Is.EqualTo(new[]
        {
            "+5%", "+1.5", "+5%", "+2%", "+0.4",
        }), "range in metres, move speed in m/s, chances in percent");
    }

    [Test]
    public void Durability_below_30_percent_is_a_worn_stat()
    {
        var row = Map(Sword, BuildItem(Sword, durability: 59, maxDurability: 200)).Rows[1];

        Assert.That(row, Is.EqualTo(new ItemRow(new LocalizedText("inventory.row.durability"), "59 / 200", ItemRowKind.WornStat)));
    }

    [Test]
    public void Gloves_list_defense_durability_hit_rate_and_effectiveness()
    {
        var gloves = BuildItem(Gloves, durability: 100, maxDurability: 100, instanceParameter: 10);

        Assert.That(Map(Gloves, gloves).Rows.Select(row => (row.Label.Key, row.Value)), Is.EqualTo(new[]
        {
            ("inventory.stat.defense", "4"), ("inventory.row.durability", "100 / 100"), ("inventory.stat.hit-rate", "3"), ("inventory.row.effectiveness", "10%"),
        }));
    }

    [Test]
    public void Gear_of_item_level_0_shows_no_effectiveness()
    {
        var rows = Map(Gloves, BuildItem(Gloves, durability: 100, maxDurability: 100)).Rows;

        Assert.That(rows.Select(row => row.Label.Key), Has.None.EqualTo("inventory.row.effectiveness"));
    }

    [Test]
    public void Jewellery_shows_no_durability()
    {
        var rows = Map(Ring, BuildItem(Ring, durability: 100, maxDurability: 100)).Rows;

        Assert.That(rows.Select(row => row.Label.Key), Has.None.EqualTo("inventory.row.durability"));
    }

    [Test]
    public void A_requirement_the_wearer_does_not_meet_is_unmet()
    {
        var wearer = BuildWearer(Phyllis, level: 9, Hunter);

        var requirements = Map(Sword, BuildItem(Sword), wearer: wearer).Rows
            .Where(row => row.Kind is ItemRowKind.Requirement or ItemRowKind.UnmetRequirement);

        Assert.That(requirements.Select(row => (row.Label.Key, row.Kind)), Is.EqualTo(new[]
        {
            ("inventory.row.requires-level", ItemRowKind.UnmetRequirement), ("inventory.row.character", ItemRowKind.UnmetRequirement),
            ("inventory.row.class", ItemRowKind.UnmetRequirement),
        }));
    }

    [Test]
    public void An_item_any_character_and_any_job_can_use_lists_no_character_and_no_class()
    {
        var ring = new ItemEntry
        {
            Id = 4, Name = "Ruby Ring", TypeId = 26, EquipSlots = [7, 8], MaxStackSize = 1, RequiredLevel = 10,
        };

        var keys = Map(ring, BuildItem(ring)).Rows.Select(row => row.Label.Key);

        Assert.That(keys, Has.None.EqualTo("inventory.row.class").And.None.EqualTo("inventory.row.character"),
            "empty allowed lists mean any, so the tooltip shows no Newbie filler and no empty name");
    }

    [Test]
    public void The_level_an_item_instance_needs_replaces_the_level_of_the_table()
    {
        var level = Map(Sword, BuildItem(Sword, needLevel: 45)).Rows.Single(row => row.Label.Key == "inventory.row.requires-level");

        Assert.That(level, Is.EqualTo(new ItemRow(new LocalizedText("inventory.row.requires-level"), "45", ItemRowKind.UnmetRequirement)));
    }

    [Test]
    public void The_forge_parameter_lists_one_socket_per_hole_with_the_gems_in_them()
    {
        var sword = BuildItem(Sword, forgeParameter: 2_013_000_000);

        var description = Map(Sword, sword);

        Assert.That(description.Sockets, Has.Count.EqualTo(2));
        AssertSocket(description.Sockets[0], level: 3, name: "Fiery Gem", new Color(0xF6D243FF),
            [new BonusLine("inventory.row.attack", "+12")]);
        Assert.That(description.Sockets[1], Is.Null);
        Assert.That(description.Name, Is.EqualTo("Short Sword +3"), "the gem levels add up to the forge level");
    }

    [Test]
    public void A_forge_parameter_of_three_holes_reads_past_the_signed_range()
    {
        var sword = BuildItem(Sword, forgeParameter: unchecked((int)3_013_021_000u));

        var description = Map(Sword, sword);

        Assert.That(description.Sockets, Has.Count.EqualTo(3));
        AssertSocket(description.Sockets[0], level: 3, name: "Fiery Gem", new Color(0xF6D243FF),
            [new BonusLine("inventory.row.attack", "+12")]);
        AssertSocket(description.Sockets[1], level: 1, name: "Key of Apollo", new Color(0xFFA500FF), []);
        Assert.That(description.Sockets[2], Is.Null);
        Assert.That(description.Name, Is.EqualTo("Short Sword +4"));
    }

    [Test]
    public void An_item_with_no_forge_parameter_has_no_sockets()
    {
        Assert.That(Map(Sword, BuildItem(Sword)).Sockets, Is.Empty);
    }

    [Test]
    public void An_item_restricts_only_the_actions_it_does_not_allow()
    {
        Assert.That(Map(Sword, BuildItem(Sword)).Restrictions, Is.EqualTo(ItemRestrictions.None));
        Assert.That(Map(Pouch, BuildItem(Pouch)).Restrictions,
            Is.EqualTo(ItemRestrictions.Trade | ItemRestrictions.Throw | ItemRestrictions.Delete));
    }

    [Test]
    public void An_untradable_instance_can_not_be_traded_or_thrown()
    {
        Assert.That(Map(Sword, BuildItem(Sword, isTradable: false)).Restrictions,
            Is.EqualTo(ItemRestrictions.Trade | ItemRestrictions.Throw));
    }

    [Test]
    public void A_locked_item_says_so_and_can_not_be_thrown_or_deleted()
    {
        var description = Map(Sword, BuildItem(Sword, isLocked: true));

        Assert.That(description.IsLocked, Is.True);
        Assert.That(description.Restrictions, Is.EqualTo(ItemRestrictions.Throw | ItemRestrictions.Delete));
    }

    [Test]
    public void An_item_in_a_bag_trades_for_half_its_price_and_a_worn_item_for_all_of_it()
    {
        Assert.That(Map(Sword, BuildItem(Sword)).TradeValue, Is.EqualTo(507));
        Assert.That(Map(Sword, BuildItem(Sword), ItemPlace.TemporaryBag).TradeValue, Is.EqualTo(507));
        Assert.That(Map(Sword, BuildItem(Sword), ItemPlace.Equipment).TradeValue, Is.EqualTo(1015));
        Assert.That(Map(Pouch, BuildItem(Pouch)).TradeValue, Is.Null, "an item with no price has no value");
    }

    [Test]
    public void Shop_items_of_an_npc_trade_for_their_full_price()
    {
        Assert.That(Map(Sword, BuildItem(Sword), ItemPlace.NpcShop).TradeValue, Is.EqualTo(1015));
    }

    [Test]
    public void A_stackable_item_shows_its_count_out_of_its_stack_limit()
    {
        Assert.That(Map(Potion, BuildItem(Potion, count: 12)).Stack, Is.EqualTo("12 / 99"));
        Assert.That(Map(Sword, BuildItem(Sword)).Stack, Is.Null);
    }

    [Test]
    public void An_item_entry_with_no_bag_item_shows_no_stack_and_no_rarity_and_trades_for_half_its_price()
    {
        var potion = Mapper.Map(Potion, Wearer, Now);
        var sword = Mapper.Map(Sword, Wearer, Now);

        Assert.That(potion.Stack, Is.Null);
        Assert.That(potion.TradeValue, Is.EqualTo(25));
        Assert.That(potion.Text, Is.EqualTo("Restores 150 SP."));
        Assert.That(sword.Rarity, Is.Null);
        Assert.That(sword.Name, Is.EqualTo("Short Sword"));
    }

    [Test]
    public void An_item_that_is_not_gear_shows_its_description_and_gear_does_not()
    {
        Assert.That(Map(Potion, BuildItem(Potion)).Text, Is.EqualTo("Restores 150 SP."));
        Assert.That(Map(Sword, BuildItem(Sword)).Text, Is.Null);
    }

    [Test]
    public void A_timed_item_counts_down_in_days_until_its_last_day()
    {
        var expiration = (int)Now.AddDays(2).AddHours(3).AddMinutes(4).AddSeconds(5).ToUnixTimeSeconds();

        var expiry = Map(Potion, BuildItem(Potion, expiration: expiration)).Expiry!;

        Assert.That(expiry.Text.Key, Is.EqualTo("inventory.tooltip.remaining-days"));
        Assert.That(expiry.Text.Arguments, Is.EqualTo(new Dictionary<string, object>
        {
            ["days"] = 2L, ["clock"] = "03:04:05",
        }));
        Assert.That(expiry.Stage, Is.EqualTo(ItemExpiryStage.Running));
    }

    [Test]
    public void A_timed_item_on_its_last_day_counts_down_in_hours()
    {
        var expiration = (int)Now.AddHours(3).AddMinutes(4).AddSeconds(5).ToUnixTimeSeconds();

        var expiry = Map(Potion, BuildItem(Potion, expiration: expiration)).Expiry!;

        Assert.That(expiry.Text.Key, Is.EqualTo("inventory.tooltip.remaining-clock"));
        Assert.That(expiry.Text.Arguments, Is.EqualTo(new Dictionary<string, object> { ["clock"] = "03:04:05" }));
        Assert.That(expiry.Stage, Is.EqualTo(ItemExpiryStage.LastDay));
    }

    [Test]
    public void A_timed_item_past_its_expiration_is_expired()
    {
        var expiration = (int)Now.ToUnixTimeSeconds();

        Assert.That(Map(Potion, BuildItem(Potion, expiration: expiration)).Expiry,
            Is.EqualTo(new ItemExpiry(new LocalizedText("inventory.tooltip.expired"), ItemExpiryStage.Expired)));
        Assert.That(Map(Potion, BuildItem(Potion)).Expiry, Is.Null, "expiration 0 is no expiration");
    }

    [Test]
    public void A_blueprint_shows_its_level_product_quality_materials_uses_success_and_fairy_coins()
    {
        var description = Map(ManufacturingBlueprint, BuildBlueprint());

        Assert.That(description.Level, Is.EqualTo(1));
        Assert.That(description.TypeLine, Is.EqualTo("Blueprint"));
        Assert.That(description.Text, Is.Null);
        Assert.That(description.Rows.Select(BlueprintLineOf), Is.EqualTo(new[]
        {
            new BlueprintLine("inventory.row.product", null, "Ship Flamer Lv1", ItemRowKind.Stat),
            new BlueprintLine("inventory.row.quality", null, "1", ItemRowKind.Stat),
            new BlueprintLine("inventory.row.blueprint-material", "Pointed Goat Horn", "× 5", ItemRowKind.Requirement),
            new BlueprintLine("inventory.row.blueprint-material", "Ash Wood Strip", "× 3", ItemRowKind.Requirement),
            new BlueprintLine("inventory.row.blueprint-material", "Elven Fruit", "× 1", ItemRowKind.Requirement),
            new BlueprintLine("inventory.row.uses-left", null, "6", ItemRowKind.Stat),
            new BlueprintLine("inventory.row.base-success", null, "90%", ItemRowKind.Stat),
            new BlueprintLine("inventory.row.fairy-coins", null, "1", ItemRowKind.Stat),
        }));
    }

    [Test]
    public void A_blueprint_with_no_product_and_a_material_that_the_item_table_does_not_have_skips_those_rows()
    {
        var description = Map(ManufacturingBlueprint, BuildBlueprint(productId: 0, thirdMaterialId: 9_999));

        Assert.That(description.Rows.Select(row => row.Label.Key), Has.No.Member("inventory.row.product"));
        Assert.That(description.Rows.Count(row => row.Label.Key == "inventory.row.blueprint-material"),
            Is.EqualTo(2));
    }

    [Test]
    public void A_blueprint_with_no_instance_attributes_shows_no_recipe_rows()
    {
        var description = Mapper.Map(ManufacturingBlueprint, Wearer, Now);

        Assert.That(description.Rows, Is.Empty);
        Assert.That(description.Level, Is.Null);
    }

    [Test]
    public void A_blueprint_with_a_negative_forge_value_reads_it_as_unsigned()
    {
        var description = Map(ManufacturingBlueprint,
            BuildBlueprint(forgeParameter: unchecked((int)3_050_030_010u)));

        Assert.That(description.Rows.Where(row => row.Kind == ItemRowKind.Requirement).Select(row => row.Value),
            Is.EqualTo(new[] { "× 5", "× 3", "× 1" }));
    }

    private static void AssertSocket(ItemSocket? socket, int level, string name, Color color, BonusLine[] bonuses)
    {
        Assert.That(socket, Is.Not.Null);
        Assert.That(socket!.Name.Key, Is.EqualTo("inventory.tooltip.socket-gem"));
        Assert.That(socket.Name.Arguments, Is.EqualTo(new Dictionary<string, object>
        {
            ["level"] = level, ["name"] = name,
        }));
        Assert.That(socket.Color, Is.EqualTo(color));
        Assert.That(BonusLinesOf(socket.Bonuses), Is.EqualTo(bonuses));
    }

    private static BonusLine[] BonusLinesOf(IReadOnlyList<ItemRow> bonuses)
    {
        return bonuses.Select(bonus => new BonusLine(bonus.Label.Key, bonus.Value)).ToArray();
    }

    private static LadderLine LadderLineOf(ItemGemLevel gemLevel)
    {
        return new LadderLine(gemLevel.Level,
            string.Join(", ", gemLevel.Bonuses.Select(bonus => $"{bonus.Label.Key} {bonus.Value}")), gemLevel.IsCurrent);
    }

    private static BlueprintLine BlueprintLineOf(ItemRow row)
    {
        return new BlueprintLine(row.Label.Key, row.Label.Arguments?.Values.Single(), row.Value, row.Kind);
    }

    private record BonusLine(string StatKey, string Value);

    private record BlueprintLine(string Key, object? Argument, string Value, ItemRowKind Kind);

    private record LadderLine(int Level, string Bonus, bool IsCurrent);

    private static ItemDescription Map(ItemEntry item, BagItem instance, ItemPlace place = ItemPlace.Bag,
        CharacterState? wearer = null)
    {
        return Mapper.Map(item, instance, place, wearer ?? Wearer, Now);
    }

    private static BagItem BuildItem(ItemEntry item, int count = 1, int needLevel = 0, int durability = 0,
        int maxDurability = 0, int maxEnergy = 0, bool isTradable = true, bool isLocked = false, int expiration = 0,
        int forgeParameter = 0, int instanceParameter = 0, Dictionary<CharacterStat, float>? stats = null)
    {
        return new BagItem(item.Id, needLevel, count, durability, maxDurability, 0, maxEnergy, 0, true, isTradable,
            isLocked, expiration, forgeParameter, instanceParameter, stats ?? new Dictionary<CharacterStat, float>());
    }

    private static BagItem BuildBlueprint(int productId = 1143, int thirdMaterialId = 3116,
        int forgeParameter = 50_030_010)
    {
        return new BagItem(ManufacturingBlueprint.Id, 0, 1, 0, 0, 9, 101, 0, true, true, false, 0, forgeParameter, 0,
            new Dictionary<CharacterStat, float>
            {
                [CharacterStat.Strength] = 4423, [CharacterStat.Constitution] = 3999,
                [CharacterStat.Accuracy] = thirdMaterialId, [CharacterStat.Agility] = productId,
                [CharacterStat.Spirit] = 6,
            }, RawDurability: 1, RawMaxDurability: 1);
    }

    private static CharacterState BuildWearer(int typeId, int level, int job)
    {
        return new CharacterState(1, CharacterControlType.Player, typeId, "Wearer", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, level, 100, 100, 20, 20, job, 0, 0, 5, 0, 0f, null, null, 1, "Wearer");
    }

    private static CharacterTable Characters(params string[] names)
    {
        return new CharacterTable(names.Select((name, index) => new CharacterEntry { Id = index + 1, Name = name }));
    }
}
