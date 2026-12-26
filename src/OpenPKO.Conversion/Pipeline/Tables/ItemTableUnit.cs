using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Maps every iteminfo row to an item entry: the name and the icon, the
    /// item type, which selects the stance of a held item, the equip slots
    /// an item can take and the model each player rig shows it as. The rig of a
    /// body type is the rig of the main characters on that model.
    /// Worn items are skinned body parts on the slots 0 to 4, or apparel on
    /// the slots 19 to 23 shown over them; held items ride the rig dummy
    /// named by their hand slot. Any other item has no model paths. Every
    /// item can also have a ground model, from module column 0.
    /// Every item also carries each field that the original client or server
    /// reads, in metres, seconds and fractions. The -1 that means "any" and
    /// the -2 that pads the legacy lists are left out. The energy column is
    /// split by item type: a fixed rarity on ranked types, start values on
    /// other types. Values that no code reads are dropped, and values the
    /// data gets wrong are reported. A mount item carries its mount character
    /// and the seat of its mountinfo row, found by the item id.
    /// </summary>
    public class ItemTableUnit(ClientTables tables, IconWriter icons, SourcePaths source) : ITableUnit
    {
        private const int BodySlotCount = 5;
        private const int ApparelSlotOffset = 19;
        private const int LeftHandSlot = 6;
        private const int RightHandSlot = 9;
        private const int DaggerApparelSlot = 26;
        private const int ShieldApparelSlot = 33;
        private const string NoUse = "0";
        private const string NoIcon = "0";
        private const int AnyId = -1;
        private const int Padding = -2;
        private const int NoDummy = -1;
        private const float DurabilityPerPoint = 50f;
        private const float CoefficientsPerFraction = 1000f;
        private const float LegacyUnitsPerUnit = 100f;
        private const int EnergyPerRarity = 1000;
        private const int RarityRollScale = 1000;
        private const int ApparelDurability = 25000;
        private const int WingDurability = 5000;
        private const int UsesOffHandEfficiency = 1;
        private const int ScaledCloakCharacterId = 1;
        private const int LastRankedType = 27;
        private const int WingType = 44;
        private const int SkillItemType = 71;
        private const int UnreadEffectType = 77;
        private const int CloakType = 88;
        private const int MountType = 90;
        private static readonly int[] UnrankedGearTypes = [18, 19, 21];
        private static readonly int[] RankedAccessoryTypes = [81, 82, 83];
        private static readonly int[] UnreadValueTypes = [UnreadEffectType, 80, MountType];
        private static readonly Float3 ScaledCloak = new Float3(1f, 0.4f, 1f);

        private static readonly CharacterStat[] LegacyUnitStats =
        [
            CharacterStat.MoveSpeed, CharacterStat.AttackRange, CharacterStat.CriticalChance,
            CharacterStat.DropChanceBonus,
        ];

        public string Name => "items";

        public string Path => ItemTable.Path;

        public IEnumerable<TableEntry> Entries()
        {
            var playerRigIds = tables.SelectPlayerRigIds();
            var playerCharacterIds = (tables.Characters ?? Enumerable.Empty<CharacterInfoRecord>())
                .Where(row => row is
                    { ModalType: CharacterModalType.MainCharacter, ControlType: CharacterControlType.Player })
                .Select(row => row.Id)
                .ToArray();
            var mounts = (tables.Mounts ?? Enumerable.Empty<MountInfoRecord>())
                .GroupBy(row => row.ItemId)
                .ToDictionary(rows => rows.Key, rows => rows.First());

            return tables.Items?.Select(item => Entry(item, playerRigIds, playerCharacterIds, mounts));
        }

        private ItemEntry Entry(ItemInfoRecord item, Dictionary<int, int> playerRigIds,
            int[] playerCharacterIds, Dictionary<int, MountInfoRecord> mounts)
        {
            var slots = WithoutPadding(item.EquipSlots);
            var type = (int)item.Type;
            var isApparel = ValueAt(item.Endure, 1) == ApparelDurability && ValueAt(item.Energy, 1) == 0;

            return new ItemEntry
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                IconPath = string.IsNullOrEmpty(item.Icon) || item.Icon == NoIcon
                    ? null
                    : icons.Write(item.Icon + ".png", $"item {item.Id} '{item.Name}'"),
                TypeId = type,
                ModelPaths = SelectModelPaths(item, slots, playerRigIds),
                GroundModelPath = SelectGroundModelPath(item),
                Price = item.Price,
                MaxStackSize = item.PileMax,
                CanTrade = item.Tradeable,
                CanPickUp = item.Pickable,
                CanThrow = item.Discardable,
                CanDelete = item.Deletable,
                IsCargo = item.PickTo != ItemPickTo.Kitbag,
                Randomized = item.Instanced,
                IsApparel = isApparel,
                Rarity = SelectRarity(item),
                RequiredLevel = item.NeedLevel,
                RequiredJobIds = SelectRealIds(item.Jobs),
                RequiredCharacterIds = SelectRealIds(item.Body),
                EquipSlots = SelectRealIds(slots),
                OccupiedSlots = SelectRealIds(item.NeedSlots),
                UsesOffHandEfficiency = SelectUsesOffHandEfficiency(item),
                Stats = SelectStats(item),
                Durability = isApparel ? null : SelectDurability(item),
                Energy = IsRanked(type) || UnreadValueTypes.Contains(type) ? null : SelectRange(item.Energy, 1f),
                MaxSockets = item.Holes,
                Forge = new ItemForge { MaxLevel = item.ForgeLevel, SafeLevel = item.ForgeSteady },
                Use = SelectUse(item),
                Effects = SelectEffects(item, playerCharacterIds),
                Mount = type == MountType ? SelectMount(item, mounts) : null,
            };
        }

        private static ItemMount SelectMount(ItemInfoRecord item, Dictionary<int, MountInfoRecord> mounts)
        {
            var characterId = ValueAt(item.ItemEffect, 0);

            if (characterId == 0)
            {
                return null;
            }

            if (!mounts.TryGetValue(item.Id, out var seat))
            {
                Log.Warning($"item {item.Id} '{item.Name}': no mountinfo row seats a rider on character " +
                            $"{characterId}, the item shows no mount");

                return null;
            }

            return new ItemMount
            {
                CharacterId = characterId,
                BoneId = seat.BoneId,
                RiderHeights = seat.Heights.Select(height => height / LegacyUnitsPerUnit).ToArray(),
                Offset = new Float2(seat.OffsetX / LegacyUnitsPerUnit, seat.OffsetY / LegacyUnitsPerUnit),
                RiderActionIds = seat.PoseIds,
            };
        }

        private static bool IsRanked(int type)
        {
            return (type is >= 1 and <= LastRankedType && !UnrankedGearTypes.Contains(type))
                   || type == WingType || RankedAccessoryTypes.Contains(type);
        }

        private static int? SelectRarity(ItemInfoRecord item)
        {
            if (!IsRanked((int)item.Type))
            {
                return null;
            }

            var minimum = ValueAt(item.Energy, 0);
            var maximum = ValueAt(item.Energy, 1);

            if (minimum == maximum && minimum != 0)
            {
                return minimum / EnergyPerRarity;
            }

            if (minimum != maximum && maximum != RarityRollScale)
            {
                Log.Warning($"item {item.Id} '{item.Name}': energy {minimum},{maximum} is no rarity and no " +
                            "rarity roll, the item has no rarity");
            }

            return null;
        }

        private static bool SelectUsesOffHandEfficiency(ItemInfoRecord item)
        {
            if (item.LeftHandValue is not (0 or UsesOffHandEfficiency))
            {
                Log.Warning($"item {item.Id} '{item.Name}': left hand value {item.LeftHandValue} is not 0 or 1, " +
                            "the item does not use the off-hand efficiency");
            }

            return item.LeftHandValue == UsesOffHandEfficiency;
        }

        private static ItemRange SelectDurability(ItemInfoRecord item)
        {
            var type = (int)item.Type;

            if (UnreadValueTypes.Contains(type) || (type == WingType && ValueAt(item.Endure, 1) == WingDurability))
            {
                return null;
            }

            return SelectRange(item.Endure, DurabilityPerPoint);
        }

        private static ItemRange SelectRange(int[] values, float valuesPerUnit)
        {
            var minimum = ValueAt(values, 0);
            var maximum = ValueAt(values, 1);

            return minimum == 0 && maximum == 0
                ? null
                : new ItemRange { Min = minimum / valuesPerUnit, Max = maximum / valuesPerUnit };
        }

        private static ItemUse SelectUse(ItemInfoRecord item)
        {
            if (string.IsNullOrEmpty(item.AttrEffect) || item.AttrEffect == NoUse)
            {
                return null;
            }

            return (int)item.Type == SkillItemType && int.TryParse(item.AttrEffect, out var skillId)
                ? new ItemUse { SkillId = skillId }
                : new ItemUse { Script = item.AttrEffect, Cooldown = item.Cooldown };
        }

        private static ItemEffect[] SelectEffects(ItemInfoRecord item, int[] playerCharacterIds)
        {
            var type = (int)item.Type;
            var effects = new List<ItemEffect>();

            if (type == UnreadEffectType)
            {
                return [];
            }

            var equippedId = ValueAt(item.ItemEffect, 0);
            var equippedDummy = DummyAt(item.ItemEffect);

            if (type == CloakType && equippedId != 0)
            {
                effects.AddRange(playerCharacterIds.Select(characterId => new ItemEffect
                {
                    Trigger = ItemEffectTrigger.Equipped,
                    EffectId = equippedId + characterId - 1,
                    Dummy = equippedDummy,
                    CharacterIds = [characterId],
                    Scale = characterId == ScaledCloakCharacterId ? ScaledCloak : null,
                }));
            }
            else if (type != MountType && equippedId != 0)
            {
                effects.Add(new ItemEffect
                {
                    Trigger = ItemEffectTrigger.Equipped, EffectId = equippedId, Dummy = equippedDummy,
                });
            }

            if (ValueAt(item.AreaEffect, 0) is not 0 and var groundId)
            {
                effects.Add(new ItemEffect { Trigger = ItemEffectTrigger.Ground, EffectId = groundId });
            }

            if (ValueAt(item.UseItemEffect, 0) is not 0 and var usedId)
            {
                effects.Add(new ItemEffect
                {
                    Trigger = ItemEffectTrigger.Used, EffectId = usedId, Dummy = DummyAt(item.UseItemEffect),
                    StaysInPlace = StaysInPlace(usedId),
                });
            }

            return effects.ToArray();
        }

        private static bool StaysInPlace(int usedEffectId)
        {
            return usedEffectId is (>= 361 and <= 369) or (>= 564 and < 600) or (>= 3354 and <= 3359);
        }

        private static int? DummyAt(int[] effect)
        {
            return ValueAt(effect, 1) is not NoDummy and var dummy ? dummy : null;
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

                if (coefficient == 0 && minimum == 0 && maximum == 0)
                {
                    continue;
                }

                if (minimum > maximum)
                {
                    Log.Warning($"item {item.Id} '{item.Name}': {stat} minimum {minimum} is above its maximum " +
                                $"{maximum}");
                }

                var valuesPerUnit = LegacyUnitStats.Contains(stat) ? LegacyUnitsPerUnit : 1f;

                stats[stat] = new ItemStatBonus
                {
                    Percent = coefficient / CoefficientsPerFraction,
                    Min = minimum / valuesPerUnit,
                    Max = maximum / valuesPerUnit,
                };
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

        private string SelectGroundModelPath(ItemInfoRecord item)
        {
            if (!ItemModules.TryGetGroundModule(item, out var module))
            {
                WarnOfPickableItem(item, "has no ground model");

                return null;
            }

            if (!File.Exists(source.Model(ContentKind.Item, module + ".lgo")))
            {
                WarnOfPickableItem(item, $"has no ground model file {module}.lgo");

                return null;
            }

            return OutputPaths.ModelContentPath(ContentKind.Item, module);
        }

        private static void WarnOfPickableItem(ItemInfoRecord item, string problem)
        {
            if (item.Pickable)
            {
                Log.Warning($"item {item.Id} '{item.Name}' {problem}, it does not show on the ground");
            }
        }

        private static bool IsBodySlot(int slot)
        {
            return (slot >= 0 && slot < BodySlotCount)
                   || (slot >= ApparelSlotOffset && slot < ApparelSlotOffset + BodySlotCount);
        }

        private static bool IsHandSlot(int slot)
        {
            return slot is LeftHandSlot or RightHandSlot or >= DaggerApparelSlot and <= ShieldApparelSlot;
        }
    }
}
