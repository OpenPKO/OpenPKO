using System.Collections.Generic;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Messages.Inventory.Data
{
    public record BagItem(
        int ItemId,
        int NeedLevel,
        int Count,
        int Durability,
        int MaxDurability,
        int Energy,
        int MaxEnergy,
        int ForgeLevel,
        bool IsValid,
        bool IsTradable,
        bool IsLocked,
        int Expiration,
        int ForgeParameter,
        int InstanceParameter,
        IReadOnlyDictionary<CharacterStat, float> InstanceStats,
        int RawDurability = 0,
        int RawMaxDurability = 0);
}
