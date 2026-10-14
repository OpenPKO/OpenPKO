using System.Collections.Generic;
using System.Linq;
using Top.Contracts;
using Top.Contracts.Tables;
using Top.Contracts.Tables.Items;
using Top.Legacy.Tables.Custom;
using Top.Legacy.Tables.Records;
using Top.Logging;

namespace Top.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps every iteminfo row to an item entry: the name and the icon, the
    /// item type, which selects the stance of a held item, the equip slots
    /// an item can take and the model each player rig shows it as. The rig of a
    /// body type is the rig of the main characters on that model.
    /// Worn items are skinned body parts on the slots 0 to 4, or apparel on
    /// the slots 19 to 23 shown over them; held items ride the rig dummy
    /// named by their hand slot. Any other item has no model paths.
    /// Every item also carries what the inventory shows and checks: trade and
    /// drop rules, stack size, price, requirements (the characters and the
    /// jobs that can use it, none when any can), stat bonuses, durability in
    /// points, energy, sockets, forge levels, use script, description and
    /// cooldown. The -2 that pads the legacy lists is left out.
    /// Boat part types keep only their identity, so a boat part in a bag still
    /// shows its name and icon until a boat feature maps the rest.
    /// </summary>
    public class ItemTableUnit(ClientTables tables) : ITableUnit
    {
        private const int BodySlotCount = 5;
        private const int ApparelSlotOffset = 19;
        private const int LeftHandSlot = 6;
        private const int RightHandSlot = 9;
        private const string NoUseScript = "0";
        private const int AnyId = -1;
        private const int Padding = -2;
        private const int DurabilityPerPoint = 50;
        private const float CoefficientsPerPercent = 10f;

        public string Name => "items";

        public string Path => ItemTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            var playerRigIds = tables.SelectPlayerRigIds();

            return tables.Items?.Select(item => Entry(item, playerRigIds));
        }

        private static ItemEntry Entry(ItemInfoRecord item, Dictionary<int, int> playerRigIds)
        {
            var slots = WithoutPadding(item.EquipSlots);
            var entry = new ItemEntry
            {
                Id = item.Id,
                Name = item.Name,
                IconPath = ItemIconWriter.ContentPath(item),
                TypeId = (int)item.Type,
                EquipSlots = slots,
                ModelPaths = SelectModelPaths(item, slots, playerRigIds),
            };

            if (IsBoatPart(item.Type))
            {
                return entry;
            }

            entry.Tradeable = item.Tradeable;
            entry.Pickable = item.Pickable;
            entry.Discardable = item.Discardable;
            entry.Deletable = item.Deletable;
            entry.MaxStackSize = item.PileMax;
            entry.Price = item.Price;
            entry.RequiredLevel = item.NeedLevel;
            entry.AllowedJobIds = SelectRealIds(item.Jobs);
            entry.AllowedCharacterIds = SelectRealIds(item.Body);
            entry.OccupiedSlots = SelectRealIds(item.NeedSlots);
            entry.Stats = SelectStats(item);
            entry.Durability = new ItemRange
            {
                Value = ValueAt(item.Endure, 0) / DurabilityPerPoint,
                MaxValue = ValueAt(item.Endure, 1) / DurabilityPerPoint,
            };
            entry.Energy = new ItemRange { Value = ValueAt(item.Energy, 0), MaxValue = ValueAt(item.Energy, 1) };
            entry.MaxSockets = item.Holes;
            entry.Forge = new ItemForge { MaxLevel = item.ForgeLevel, SafeLevel = item.ForgeSteady };
            entry.UseScript = string.IsNullOrEmpty(item.AttrEffect) || item.AttrEffect == NoUseScript
                ? null
                : item.AttrEffect;
            entry.Description = item.Description;
            entry.Cooldown = item.Cooldown;

            return entry;
        }

        private static bool IsBoatPart(ItemType type)
        {
            return type is ItemType.Boat or ItemType.Hull or ItemType.Embolon or ItemType.Mobility
                or ItemType.Artillery or ItemType.Airscrew or ItemType.BoatSign;
        }

        private static Dictionary<CharacterStat, ItemStatBonus> SelectStats(ItemInfoRecord item)
        {
            var bonuses = new (CharacterStat Stat, int Coefficient, int[] Values)[]
            {
                (CharacterStat.Strength, item.StrengthCoef, item.StrengthValue),
                (CharacterStat.Agility, item.AgilityCoef, item.AgilityValue),
                (CharacterStat.Accuracy, item.AccuracyCoef, item.AccuracyValue),
                (CharacterStat.Constitution, item.ConstitutionCoef, item.ConstitutionValue),
                (CharacterStat.Spirit, item.SpiritCoef, item.SpiritValue),
                (CharacterStat.Luck, item.LuckCoef, item.LuckValue),
                (CharacterStat.AttackSpeed, item.AttackSpeedCoef, item.AttackSpeedValue),
                (CharacterStat.AttackRange, item.AttackDistanceCoef, item.AttackRangeValue),
                (CharacterStat.MinAttack, item.MinAttackCoef, item.MinAttackValue),
                (CharacterStat.MaxAttack, item.MaxAttackCoef, item.MaxAttackValue),
                (CharacterStat.Defense, item.DefenseCoef, item.DefenseValue),
                (CharacterStat.Hp, item.MaxHpCoef, item.MaxHpValue),
                (CharacterStat.Sp, item.MaxSpCoef, item.MaxSpValue),
                (CharacterStat.DodgeRate, item.DodgeCoef, item.DodgeValue),
                (CharacterStat.HitRate, item.HitCoef, item.HitValue),
                (CharacterStat.CriticalChance, item.CriticalCoef, item.CriticalValue),
                (CharacterStat.DropChanceBonus, item.MagicFindCoef, item.MagicFindValue),
                (CharacterStat.HpRecovery, item.HpRecoveryCoef, item.HpRecoveryValue),
                (CharacterStat.SpRecovery, item.SpRecoveryCoef, item.SpRecoveryValue),
                (CharacterStat.MoveSpeed, item.MoveSpeedCoef, item.MoveSpeedValue),
                (CharacterStat.GatheringSpeed, item.CollectCoef, item.CollectValue),
                (CharacterStat.PhysicalResist, 0, item.PhysicalResist),
            };
            var stats = new Dictionary<CharacterStat, ItemStatBonus>();

            foreach (var (stat, coefficient, values) in bonuses)
            {
                var minimum = ValueAt(values, 0);
                var maximum = ValueAt(values, 1);

                if (coefficient != 0 || minimum != 0 || maximum != 0)
                {
                    stats[stat] = new ItemStatBonus
                    {
                        Percent = coefficient / CoefficientsPerPercent, Min = minimum, Max = maximum,
                    };
                }
            }

            return stats;
        }

        private static int ValueAt(int[] values, int index)
        {
            return values != null && values.Length > index ? values[index] : 0;
        }

        private static int[] WithoutPadding(int[] values)
        {
            return (values ?? []).Where(value => value != Padding).ToArray();
        }

        private static int[] SelectRealIds(int[] values)
        {
            var ids = WithoutPadding(values);

            return ids is [AnyId] ? [] : ids;
        }

        private static Dictionary<int, string> SelectModelPaths(ItemInfoRecord item, int[] slots,
            Dictionary<int, int> playerRigIds)
        {
            var worn = ItemModules.IsWearable(item.Type);

            if (!worn && !slots.Any(IsHandSlot))
            {
                return [];
            }

            var modelPaths = new Dictionary<int, string>();

            for (var bodyType = 0; bodyType < ItemConverter.Models; bodyType++)
            {
                if (playerRigIds.TryGetValue(bodyType, out var rigId)
                    && ItemModules.TryGetModule(item, bodyType, out var module))
                {
                    modelPaths[rigId] = OutputPaths.ModelContentPath(worn ? ContentKind.Character : ContentKind.Item,
                        module);
                }
            }

            if (modelPaths.Count == 0)
            {
                return [];
            }

            if (worn && !slots.Any(IsBodySlot))
            {
                Log.Warning($"item {item.Id} '{item.Name}': a worn item with no body slot, the item has no model");

                return [];
            }

            return modelPaths;
        }

        private static bool IsBodySlot(int slot)
        {
            return (slot >= 0 && slot < BodySlotCount)
                   || (slot >= ApparelSlotOffset && slot < ApparelSlotOffset + BodySlotCount);
        }

        private static bool IsHandSlot(int slot)
        {
            return slot is LeftHandSlot or RightHandSlot;
        }
    }
}
