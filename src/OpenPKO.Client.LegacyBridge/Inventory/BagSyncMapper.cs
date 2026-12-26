using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Contracts;
using OpenPKO.Legacy.Protocol.Messages.Characters;

namespace OpenPKO.Client.LegacyBridge.Inventory
{
    public static class BagSyncMapper
    {
        private const int EndurePerDurability = 50;

        private const float CentimetersPerMeter = 100f;

        private const float PercentPerFraction = 100f;

        private static readonly CharacterStat[] CentimeterStats = { CharacterStat.AttackRange, CharacterStat.MoveSpeed };

        private static readonly CharacterStat[] PercentStats =
        {
            CharacterStat.CriticalChance,
            CharacterStat.DropChanceBonus,
        };

        private static readonly CharacterStat[] StatsByAttribute =
        {
            CharacterStat.Strength,
            CharacterStat.Agility,
            CharacterStat.Accuracy,
            CharacterStat.Constitution,
            CharacterStat.Spirit,
            CharacterStat.Luck,
            CharacterStat.AttackSpeed,
            CharacterStat.AttackRange,
            CharacterStat.MinAttack,
            CharacterStat.MaxAttack,
            CharacterStat.Defense,
            CharacterStat.Hp,
            CharacterStat.Sp,
            CharacterStat.DodgeRate,
            CharacterStat.HitRate,
            CharacterStat.CriticalChance,
            CharacterStat.DropChanceBonus,
            CharacterStat.HpRecovery,
            CharacterStat.SpRecovery,
            CharacterStat.MoveSpeed,
            CharacterStat.GatheringSpeed,
            CharacterStat.PhysicalResist,
        };

        public static BagSync ToBagSync(KitbagSync kitbag)
        {
            if (kitbag == null)
            {
                throw new ArgumentNullException(nameof(kitbag));
            }

            return new BagSync(
                kitbag.IsInit ? kitbag.Capacity : (int?)null,
                kitbag.Slots.Select(slot => new BagSlot(slot.GridId, ToBagItem(slot.Content))).ToArray())
            {
                Type = (BagSyncType)kitbag.Type,
            };
        }

        internal static BagItem? ToBagItem(ItemGrid grid)
        {
            if (grid.IsEmpty)
            {
                return null;
            }

            return new BagItem(
                ItemId: grid.Id,
                NeedLevel: grid.NeedLevel,
                Count: grid.Count,
                Durability: grid.Endure[0] / EndurePerDurability,
                MaxDurability: grid.Endure[1] / EndurePerDurability,
                Energy: grid.Energy[0],
                MaxEnergy: grid.Energy[1],
                ForgeLevel: grid.ForgeLevel,
                IsValid: grid.IsValid,
                IsTradable: grid.IsTradable,
                IsLocked: grid.DbId != 0,
                Expiration: grid.Expiration,
                ForgeParameter: grid.Forge ?? 0,
                InstanceParameter: grid.InstanceId ?? 0,
                InstanceStats: ToInstanceStats(grid.InstanceAttributes),
                RawDurability: grid.Endure[0],
                RawMaxDurability: grid.Endure[1]);
        }

        private static IReadOnlyDictionary<CharacterStat, float> ToInstanceStats(
            IReadOnlyList<ItemInstanceAttribute>? attributes)
        {
            var stats = new Dictionary<CharacterStat, float>();

            foreach (var attribute in attributes ?? Array.Empty<ItemInstanceAttribute>())
            {
                var index = attribute.Id - ItemInstanceAttribute.Strength;

                if (index >= 0 && index < StatsByAttribute.Length)
                {
                    stats[StatsByAttribute[index]] = ToStatValue(StatsByAttribute[index], attribute.Value);
                }
            }

            return stats;
        }

        private static float ToStatValue(CharacterStat stat, int value)
        {
            if (CentimeterStats.Contains(stat))
            {
                return value / CentimetersPerMeter;
            }

            return PercentStats.Contains(stat) ? value / PercentPerFraction : value;
        }
    }
}
