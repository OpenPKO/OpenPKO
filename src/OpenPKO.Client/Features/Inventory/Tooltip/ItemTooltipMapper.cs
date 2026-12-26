using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Inventory.Tooltip;

public class ItemTooltipMapper(
    ItemTable items,
    ItemTypeTable itemTypes,
    ItemPrefixTable prefixes,
    GemTable gems,
    FairySkillTable fairySkills,
    JobTable jobs,
    CharacterTable characters)
{
    private const int ApparelDurability = 500;

    private const double WornDurability = 0.3;

    private const int HitGearType = 23;

    private const int DodgeGearType = 24;

    private const int LastRankedType = 27;

    private const int WingType = 44;

    private const int GemType = 49;

    private const int RefiningGemType = 50;

    private const int NoBonusType = 75;

    private const int GemLadderSideCount = 2;

    private const int MaxGemLevel = 9;

    private const int FairySkillPairCount = 3;

    private const int FairySkillPairBase = 1_000;

    private const long SecondsPerDay = 86_400;

    private const float PercentPerFraction = 100f;

    private static readonly int[] WeaponTypes = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

    private static readonly int[] DefenceTypes = [11, 22, 27];

    private static readonly int[] JewelleryTypes = [25, 26, 81, 82, 83];

    private static readonly int[] ArmourTypes = [20, 23, 24, 84, 88];

    private static readonly int[] FairyTypes = [59, 67];

    private static readonly int[] ToolTypes = [18, 19, 29];

    private static readonly int[] UnrankedGearTypes = [18, 19, 21];

    private static readonly CharacterStat[] StatOrder =
    [
        CharacterStat.Strength, CharacterStat.Agility, CharacterStat.Accuracy, CharacterStat.Constitution,
        CharacterStat.Spirit, CharacterStat.Luck, CharacterStat.AttackSpeed, CharacterStat.AttackRange,
        CharacterStat.MinAttack, CharacterStat.MaxAttack, CharacterStat.Defense, CharacterStat.Hp,
        CharacterStat.Sp, CharacterStat.DodgeRate, CharacterStat.HitRate, CharacterStat.CriticalChance,
        CharacterStat.DropChanceBonus, CharacterStat.HpRecovery, CharacterStat.SpRecovery, CharacterStat.MoveSpeed,
        CharacterStat.GatheringSpeed, CharacterStat.PhysicalResist,
    ];

    private static readonly CharacterStat[] FractionStats = [CharacterStat.CriticalChance, CharacterStat.DropChanceBonus];

    private static readonly CharacterStat[] FairyStats =
    [
        CharacterStat.Strength, CharacterStat.Agility, CharacterStat.Accuracy, CharacterStat.Constitution,
        CharacterStat.Spirit,
    ];

    private static readonly Dictionary<CharacterStat, LocalizedText> StatNames = new()
    {
        [CharacterStat.Strength] = new("inventory.stat.strength"),
        [CharacterStat.Agility] = new("inventory.stat.agility"),
        [CharacterStat.Accuracy] = new("inventory.stat.accuracy"),
        [CharacterStat.Constitution] = new("inventory.stat.constitution"),
        [CharacterStat.Spirit] = new("inventory.stat.spirit"),
        [CharacterStat.Luck] = new("inventory.stat.luck"),
        [CharacterStat.AttackSpeed] = new("inventory.stat.attack-speed"),
        [CharacterStat.AttackRange] = new("inventory.stat.attack-range"),
        [CharacterStat.MinAttack] = new("inventory.stat.min-attack"),
        [CharacterStat.MaxAttack] = new("inventory.stat.max-attack"),
        [CharacterStat.Defense] = new("inventory.stat.defense"),
        [CharacterStat.Hp] = new("inventory.stat.max-hp"),
        [CharacterStat.Sp] = new("inventory.stat.max-sp"),
        [CharacterStat.DodgeRate] = new("inventory.stat.dodge-rate"),
        [CharacterStat.HitRate] = new("inventory.stat.hit-rate"),
        [CharacterStat.CriticalChance] = new("inventory.stat.critical-chance"),
        [CharacterStat.DropChanceBonus] = new("inventory.stat.drop-chance-bonus"),
        [CharacterStat.HpRecovery] = new("inventory.stat.hp-recovery"),
        [CharacterStat.SpRecovery] = new("inventory.stat.sp-recovery"),
        [CharacterStat.MoveSpeed] = new("inventory.stat.move-speed"),
        [CharacterStat.GatheringSpeed] = new("inventory.stat.gathering-speed"),
        [CharacterStat.PhysicalResist] = new("inventory.stat.physical-resist"),
    };

    private static readonly Dictionary<EquipmentSlot, LocalizedText> EquipmentSlotNames = new()
    {
        [EquipmentSlot.Head] = new("inventory.slot.head"),
        [EquipmentSlot.Face] = new("inventory.slot.face"),
        [EquipmentSlot.Body] = new("inventory.slot.body"),
        [EquipmentSlot.Gloves] = new("inventory.slot.gloves"),
        [EquipmentSlot.Shoes] = new("inventory.slot.shoes"),
        [EquipmentSlot.Necklace] = new("inventory.slot.necklace"),
        [EquipmentSlot.LeftHand] = new("inventory.slot.left-hand"),
        [EquipmentSlot.Ring1] = new("inventory.slot.ring-1"),
        [EquipmentSlot.Ring2] = new("inventory.slot.ring-2"),
        [EquipmentSlot.RightHand] = new("inventory.slot.right-hand"),
        [EquipmentSlot.Bracelet1] = new("inventory.slot.bracelet-1"),
        [EquipmentSlot.Bracelet2] = new("inventory.slot.bracelet-2"),
        [EquipmentSlot.Belt] = new("inventory.slot.belt"),
        [EquipmentSlot.Handguard] = new("inventory.slot.handguard"),
        [EquipmentSlot.Wings] = new("inventory.slot.wings"),
        [EquipmentSlot.Cloak] = new("inventory.slot.cloak"),
        [EquipmentSlot.Fairy] = new("inventory.slot.fairy"),
        [EquipmentSlot.RearFairy] = new("inventory.slot.rear-fairy"),
        [EquipmentSlot.Mount] = new("inventory.slot.mount"),
    };

    private static readonly Dictionary<EquipmentSlot, LocalizedText> ApparelSlotNames = new()
    {
        [EquipmentSlot.HeadApparel] = new("inventory.apparel-slot.head"),
        [EquipmentSlot.FaceApparel] = new("inventory.apparel-slot.face"),
        [EquipmentSlot.BodyApparel] = new("inventory.apparel-slot.body"),
        [EquipmentSlot.GlovesApparel] = new("inventory.apparel-slot.gloves"),
        [EquipmentSlot.ShoesApparel] = new("inventory.apparel-slot.shoes"),
        [EquipmentSlot.FairyApparel] = new("inventory.apparel-slot.fairy"),
        [EquipmentSlot.GlowApparel] = new("inventory.apparel-slot.glow"),
        [EquipmentSlot.DaggerApparel] = new("inventory.apparel-slot.dagger"),
        [EquipmentSlot.GunApparel] = new("inventory.apparel-slot.gun"),
        [EquipmentSlot.SwordApparel] = new("inventory.apparel-slot.sword"),
        [EquipmentSlot.GreatswordApparel] = new("inventory.apparel-slot.greatsword"),
        [EquipmentSlot.StaffApparel] = new("inventory.apparel-slot.staff"),
        [EquipmentSlot.BowApparel] = new("inventory.apparel-slot.bow"),
        [EquipmentSlot.OffHandSwordApparel] = new("inventory.apparel-slot.off-hand-sword"),
        [EquipmentSlot.ShieldApparel] = new("inventory.apparel-slot.shield"),
    };

    public ItemDescription Map(ItemEntry item, BagItem instance, ItemPlace place, CharacterState wearer,
        DateTimeOffset now)
    {
        var isFairy = FairyTypes.Contains(item.TypeId);
        var forge = isFairy ? new ItemForge([], 0) : ReadForge(instance.ForgeParameter);
        var stats = new ItemStats(item, instance);
        var rows = new List<ItemRow>();
        var level = (int?)null;
        var itemTypeNames = (IReadOnlyList<string>)[];
        var gemLevels = (IReadOnlyList<ItemGemLevel>)[];
        var text = item.Description is { Length: > 0 } description ? description : null;
        var isApparel = IsApparel(instance);

        if (isApparel)
        {
            text = null;

            AddBodyRequirement(rows, item, wearer);
        }
        else if (IsGear(item.TypeId))
        {
            level = ItemLevelOf(instance) is > 0 and var itemLevel ? itemLevel : null;
            text = null;

            AddGearStats(rows, item, instance, stats);
            AddRequirements(rows, item, instance, wearer);
        }
        else if (isFairy)
        {
            level = (int)FairyStats.Sum(stat => instance.InstanceStats.GetValueOrDefault(stat)) is > 0 and var fairyLevel
                ? fairyLevel
                : null;

            var isGrowthFull = instance.MaxEnergy > 0 && instance.Energy >= instance.MaxEnergy;

            rows.Add(new ItemRow(new LocalizedText("inventory.row.stamina"), OutOf(instance.Durability,
                instance.MaxDurability), ItemRowKind.Stamina));
            rows.Add(new ItemRow(new LocalizedText("inventory.row.growth"), OutOf(instance.Energy, instance.MaxEnergy),
                isGrowthFull ? ItemRowKind.FullGrowth : ItemRowKind.Growth));
        }
        else if (item.TypeId is GemType or RefiningGemType)
        {
            var gem = FindGem(item.Id);

            level = instance.MaxEnergy;
            itemTypeNames = NameItemTypes(gem);

            if (gem?.Bonus is { Count: > 0 })
            {
                gemLevels = ListGemLevels(gem, instance.MaxEnergy);
                level = null;
                text = null;
            }
        }
        else if (ToolTypes.Contains(item.TypeId))
        {
            AddLevelRequirement(rows, item.RequiredLevel, wearer);
        }
        else if (item.TypeId == Blueprint.TypeId && instance.InstanceStats.Count > 0)
        {
            var blueprint = Blueprint.Read(instance);

            level = blueprint.Level > 0 ? blueprint.Level : null;
            text = null;

            AddBlueprintRows(rows, blueprint);
        }

        if (!isApparel && item.TypeId != NoBonusType
                       && item.TypeId is not (GemType or RefiningGemType or Blueprint.TypeId))
        {
            AddBonuses(rows, stats);
        }

        if (isFairy)
        {
            AddFairySkills(rows, instance.ForgeParameter);
        }

        var apparelSlotLine = ApparelSlotLineOf(item);

        return new ItemDescription(
            Name: isApparel ? item.Name : NameOf(item, instance, forge),
            Rarity: RarityOf(item, instance),
            IsQuestItem: item.IsQuestItem,
            GemColor: GemColorOf(item),
            Level: level,
            ApparelSlotLine: apparelSlotLine,
            TypeLine: apparelSlotLine == null ? TypeNameOf(item) : null,
            Text: text,
            ItemTypes: itemTypeNames,
            GemLevels: gemLevels,
            Rows: rows,
            Sockets: forge.Sockets,
            Restrictions: RestrictionsOf(item, instance),
            Stack: item.MaxStackSize > 1 ? OutOf(instance.Count, item.MaxStackSize) : null,
            TradeValue: item.Price != 0
                ? place is ItemPlace.Equipment or ItemPlace.NpcShop ? item.Price : item.Price / 2
                : null,
            IsLocked: instance.IsLocked,
            Expiry: ExpiryOf(instance.Expiration, now));
    }

    public ItemDescription Map(ItemEntry item, CharacterState wearer, DateTimeOffset now)
    {
        return Map(item, CreateBagItem(item, 1), ItemPlace.Bag, wearer, now) with { Rarity = null, Stack = null };
    }

    public static BagItem CreateBagItem(ItemEntry item, int count)
    {
        var durability = (int)(item.Durability?.Max ?? 0f);
        var energy = (int)(item.Energy?.Max ?? 0f);

        return new BagItem(item.Id, item.RequiredLevel, count, durability, durability, energy, energy, 0,
            IsValid: true, IsTradable: true, IsLocked: false, 0, 0, 0, new Dictionary<CharacterStat, float>());
    }

    public static LocalizedText SlotNameOf(EquipmentSlot slot)
    {
        return ApparelSlotNames.TryGetValue(slot, out var apparelName)
            ? apparelName
            : EquipmentSlotNames.GetValueOrDefault(slot, new LocalizedText("inventory.slot.unknown"));
    }

    public static int? RarityOf(ItemEntry item, BagItem instance)
    {
        return IsRanked(item.TypeId) && !IsApparel(instance) ? RankEnergyOf(instance) / 100 % 10 : null;
    }

    public static ItemRestrictions RestrictionsOf(ItemEntry item, BagItem instance)
    {
        var restrictions = ItemRestrictions.None;

        if (!instance.IsTradable || !item.CanTrade)
        {
            restrictions |= ItemRestrictions.Trade;
        }

        if (!instance.IsTradable || !item.CanThrow || instance.IsLocked)
        {
            restrictions |= ItemRestrictions.Throw;
        }

        if (!item.CanDelete || instance.IsLocked)
        {
            restrictions |= ItemRestrictions.Delete;
        }

        return restrictions;
    }

    public Color? GemColorOf(ItemEntry item)
    {
        return item.TypeId == GemType && FindGem(item.Id) is { } gem ? ColorOf(gem) : null;
    }

    private static bool IsApparel(BagItem instance)
    {
        return instance.MaxDurability == ApparelDurability && instance.MaxEnergy == 0;
    }

    private static bool IsGear(int type)
    {
        return WeaponTypes.Contains(type) || DefenceTypes.Contains(type) || JewelleryTypes.Contains(type)
               || ArmourTypes.Contains(type);
    }

    private static bool IsRanked(int type)
    {
        return (type <= LastRankedType || type == WingType) && !UnrankedGearTypes.Contains(type);
    }

    public static int ItemLevelOf(BagItem instance)
    {
        return unchecked((sbyte)(instance.InstanceParameter & 0xFF));
    }

    private static int RankEnergyOf(BagItem instance)
    {
        return Math.Max(instance.MaxEnergy, 0) / 10;
    }

    private static void AddGearStats(List<ItemRow> rows, ItemEntry item, BagItem instance, ItemStats stats)
    {
        if (WeaponTypes.Contains(item.TypeId))
        {
            var attack = string.Create(CultureInfo.InvariantCulture,
                $"{stats.Take(CharacterStat.MinAttack)} – {stats.Take(CharacterStat.MaxAttack)}");

            rows.Add(new ItemRow(new LocalizedText("inventory.row.attack"), attack, ItemRowKind.Stat));
        }
        else if (DefenceTypes.Contains(item.TypeId) || ArmourTypes.Contains(item.TypeId))
        {
            AddStat(rows, StatNames[CharacterStat.Defense], stats.Take(CharacterStat.Defense));
        }

        if (!JewelleryTypes.Contains(item.TypeId))
        {
            var isWorn = instance.MaxDurability > 0
                         && (double)instance.Durability / instance.MaxDurability < WornDurability;

            rows.Add(new ItemRow(new LocalizedText("inventory.row.durability"), OutOf(instance.Durability,
                instance.MaxDurability), isWorn ? ItemRowKind.WornStat : ItemRowKind.Stat));
        }

        if (DefenceTypes.Contains(item.TypeId))
        {
            AddStat(rows, StatNames[CharacterStat.PhysicalResist], stats.Take(CharacterStat.PhysicalResist));
        }
        else if (item.TypeId == HitGearType)
        {
            AddStat(rows, StatNames[CharacterStat.HitRate], stats.Take(CharacterStat.HitRate));
        }
        else if (item.TypeId == DodgeGearType)
        {
            AddStat(rows, StatNames[CharacterStat.DodgeRate], stats.Take(CharacterStat.DodgeRate));
        }

        if (ItemLevelOf(instance) is > 0 and var itemLevel)
        {
            rows.Add(new ItemRow(new LocalizedText("inventory.row.effectiveness"), $"{itemLevel}%", ItemRowKind.Stat));
        }
    }

    private static void AddStat(List<ItemRow> rows, LocalizedText label, float value)
    {
        if (value != 0)
        {
            rows.Add(new ItemRow(label, value.ToString(CultureInfo.InvariantCulture), ItemRowKind.Stat));
        }
    }

    private void AddRequirements(List<ItemRow> rows, ItemEntry item, BagItem instance, CharacterState wearer)
    {
        AddLevelRequirement(rows, instance.NeedLevel != 0 ? instance.NeedLevel : item.RequiredLevel, wearer);
        AddBodyRequirement(rows, item, wearer);

        if (item.RequiredJobIds.Length > 0)
        {
            rows.Add(new ItemRow(new LocalizedText("inventory.row.class"),
                string.Join(", ", item.RequiredJobIds.Select(jobs.NameOf)),
                RequirementKind(item.RequiredJobIds.Contains(wearer.Job))));
        }
    }

    private void AddBodyRequirement(List<ItemRow> rows, ItemEntry item, CharacterState wearer)
    {
        if (item.RequiredCharacterIds.Length > 0)
        {
            rows.Add(new ItemRow(new LocalizedText("inventory.row.character"),
                string.Join(", ", item.RequiredCharacterIds.Select(CharacterNameOf)),
                RequirementKind(item.RequiredCharacterIds.Contains(wearer.TypeId))));
        }
    }

    private static void AddLevelRequirement(List<ItemRow> rows, int level, CharacterState wearer)
    {
        if (level != 0)
        {
            rows.Add(new ItemRow(new LocalizedText("inventory.row.requires-level"), level.ToString(CultureInfo.InvariantCulture),
                RequirementKind(wearer.Level >= level)));
        }
    }

    private static ItemRowKind RequirementKind(bool isMet)
    {
        return isMet ? ItemRowKind.Requirement : ItemRowKind.UnmetRequirement;
    }

    private string CharacterNameOf(int characterType)
    {
        return characters.TryGetById(characterType, out var entry) ? entry.Name : string.Empty;
    }

    private static void AddBonuses(List<ItemRow> rows, ItemStats stats)
    {
        foreach (var stat in StatOrder)
        {
            if (stats.PercentOf(stat) is not 0f and var percent)
            {
                rows.Add(new ItemRow(StatNames[stat], PercentText(percent), ItemRowKind.Bonus));
            }
        }

        foreach (var stat in StatOrder)
        {
            if (stats.Take(stat) is not 0f and var value)
            {
                rows.Add(new ItemRow(StatNames[stat], FlatBonusText(stat, value), ItemRowKind.Bonus));
            }
        }
    }

    private void AddBlueprintRows(List<ItemRow> rows, Blueprint blueprint)
    {
        if (blueprint.ProductId is { } productId && items.TryGetById(productId, out var product))
        {
            rows.Add(new ItemRow(new LocalizedText("inventory.row.product"), product.Name, ItemRowKind.Stat));
        }

        rows.Add(new ItemRow(new LocalizedText("inventory.row.quality"), Number(blueprint.Quality), ItemRowKind.Stat));

        foreach (var material in blueprint.Materials)
        {
            if (material != null && items.TryGetById(material.ItemId, out var entry))
            {
                rows.Add(new ItemRow(new LocalizedText("inventory.row.blueprint-material",
                        new Dictionary<string, object> { ["name"] = entry.Name }),
                    string.Create(CultureInfo.InvariantCulture, $"× {material.Count}"), ItemRowKind.Requirement));
            }
        }

        rows.Add(new ItemRow(new LocalizedText("inventory.row.uses-left"), Number(blueprint.UsesLeft),
            ItemRowKind.Stat));
        rows.Add(new ItemRow(new LocalizedText("inventory.row.base-success"),
            string.Create(CultureInfo.InvariantCulture, $"{blueprint.BaseSuccessPercent}%"), ItemRowKind.Stat));
        rows.Add(new ItemRow(new LocalizedText("inventory.row.fairy-coins"), Number(blueprint.FairyCoins),
            ItemRowKind.Stat));
    }

    private static string Number(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private void AddFairySkills(List<ItemRow> rows, int fairySkillNumber)
    {
        foreach (var pair in ReadFairySkillPairs(fairySkillNumber))
        {
            if (fairySkills.TryGetByTypeAndLevel(pair.TypeId, pair.Level, out var skill))
            {
                rows.Add(new ItemRow(new LocalizedText("inventory.row.fairy-skill"), skill.Name, ItemRowKind.Stat));
            }
        }
    }

    private static IEnumerable<FairySkillPair> ReadFairySkillPairs(int fairySkillNumber)
    {
        var value = unchecked((uint)fairySkillNumber);

        for (var pair = 0; pair < FairySkillPairCount; pair++)
        {
            var digits = value / (uint)Math.Pow(FairySkillPairBase, FairySkillPairCount - 1 - pair) % FairySkillPairBase;
            var typeId = (int)(digits / 10);

            if (typeId != 0)
            {
                yield return new FairySkillPair(typeId, (int)(digits % 10));
            }
        }
    }

    private static string FlatBonusText(CharacterStat stat, float value)
    {
        return FractionStats.Contains(stat)
            ? PercentText(value)
            : value.ToString("+0.##;-0.##", CultureInfo.InvariantCulture);
    }

    private static string PercentText(float percent)
    {
        return (percent * PercentPerFraction).ToString("+0.#;-0.#", CultureInfo.InvariantCulture) + "%";
    }

    private static string OutOf(int count, int limit)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{count} / {limit}");
    }

    private string NameOf(ItemEntry item, BagItem instance, ItemForge forge)
    {
        var name = item.Name;

        if (IsRanked(item.TypeId) && prefixes.TryGetById(RankEnergyOf(instance) % 100, out var prefix))
        {
            name = $"{prefix.Name} {name}";
        }

        return forge.Level > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{name} +{forge.Level}")
            : name;
    }

    public static Color ColorOf(GemEntry gem)
    {
        return Color.Color8(gem.Color.R, gem.Color.G, gem.Color.B);
    }

    private static LocalizedText? ApparelSlotLineOf(ItemEntry item)
    {
        return item.EquipSlots is { Length: > 0 } slots
               && slots.All(slot => ApparelSlotNames.ContainsKey((EquipmentSlot)slot))
            ? SlotNameOf((EquipmentSlot)slots[0])
            : null;
    }

    private string? TypeNameOf(ItemEntry item)
    {
        return itemTypes.TryGetById(item.TypeId, out var type) ? type.Name : null;
    }

    private static ItemExpiry? ExpiryOf(int expiration, DateTimeOffset now)
    {
        if (expiration == 0)
        {
            return null;
        }

        var remaining = expiration - now.ToUnixTimeSeconds();

        if (remaining <= 0)
        {
            return new ItemExpiry(new LocalizedText("inventory.tooltip.expired"), ItemExpiryStage.Expired);
        }

        var days = remaining / SecondsPerDay;
        var clock = TimeSpan.FromSeconds(remaining % SecondsPerDay)
            .ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);

        return days >= 1
            ? new ItemExpiry(new LocalizedText("inventory.tooltip.remaining-days",
                new Dictionary<string, object> { ["days"] = days, ["clock"] = clock }), ItemExpiryStage.Running)
            : new ItemExpiry(new LocalizedText("inventory.tooltip.remaining-clock",
                new Dictionary<string, object> { ["clock"] = clock }), ItemExpiryStage.LastDay);
    }

    private ItemForge ReadForge(int forgeParameter)
    {
        if (forgeParameter == 0)
        {
            return new ItemForge([], 0);
        }

        var forge = ItemGemSockets.Read(forgeParameter);
        var gemSlots = new List<ItemSocket>();
        var level = 0;

        foreach (var inserted in forge.Gems)
        {
            if (inserted == null || !gems.TryGetById(inserted.GemId, out var gem))
            {
                continue;
            }

            level += inserted.Level;
            gemSlots.Add(new ItemSocket(
                new LocalizedText("inventory.tooltip.socket-gem",
                    new Dictionary<string, object> { ["level"] = inserted.Level, ["name"] = gem.Name }),
                ColorOf(gem), ListGemBonuses(gem, inserted.Level)));
        }

        var sockets = Enumerable.Range(0, forge.OpenCount)
            .Select(socket => socket < gemSlots.Count ? gemSlots[socket] : null)
            .ToArray();

        return new ItemForge(sockets, level);
    }

    private IReadOnlyList<string> NameItemTypes(GemEntry? gem)
    {
        return (gem?.ItemTypeIds ?? [])
            .Select(type => itemTypes.TryGetById(type, out var itemType) ? itemType.Name : null)
            .OfType<string>()
            .ToArray();
    }

    private static ItemGemLevel[] ListGemLevels(GemEntry gem, int gemLevel)
    {
        var first = Math.Max(1, Math.Min(gemLevel - GemLadderSideCount, MaxGemLevel - GemLadderSideCount * 2));
        var last = Math.Min(MaxGemLevel, first + GemLadderSideCount * 2);

        return Enumerable.Range(first, Math.Max(last - first + 1, 0))
            .Select(ladderLevel =>
                new ItemGemLevel(ladderLevel, ListGemBonuses(gem, ladderLevel), ladderLevel == gemLevel))
            .ToArray();
    }

    private static ItemRow[] ListGemBonuses(GemEntry gem, int gemLevel)
    {
        var isAttackOneLine = gem.Bonus.TryGetValue(CharacterStat.MinAttack, out var minAttack)
                              && gem.Bonus.TryGetValue(CharacterStat.MaxAttack, out var maxAttack)
                              && minAttack.Percent == maxAttack.Percent && minAttack.Min == maxAttack.Min
                              && minAttack.Max == maxAttack.Max;

        return StatOrder
            .Where(stat => gem.Bonus.ContainsKey(stat) && !(isAttackOneLine && stat == CharacterStat.MaxAttack))
            .Select(stat => new ItemRow(
                isAttackOneLine && stat == CharacterStat.MinAttack
                    ? new LocalizedText("inventory.row.attack")
                    : StatNames[stat],
                FlatBonusText(stat, gem.Bonus[stat].Min * gemLevel), ItemRowKind.Bonus))
            .ToArray();
    }

    private GemEntry? FindGem(int itemId)
    {
        return gems.FirstOrDefault(gem => gem.ItemId == itemId);
    }

    private record ItemForge(IReadOnlyList<ItemSocket?> Sockets, int Level);

    private record FairySkillPair(int TypeId, int Level);

    private class ItemStats(ItemEntry item, BagItem instance)
    {
        private readonly HashSet<CharacterStat> _taken = [];

        public float PercentOf(CharacterStat stat)
        {
            return item.Stats.TryGetValue(stat, out var bonus) ? bonus.Percent : 0f;
        }

        public float Take(CharacterStat stat)
        {
            if (!_taken.Add(stat))
            {
                return 0;
            }

            if (instance.InstanceStats.TryGetValue(stat, out var value))
            {
                return value;
            }

            return item.Stats.TryGetValue(stat, out var bonus) ? bonus.Min : 0f;
        }
    }
}
