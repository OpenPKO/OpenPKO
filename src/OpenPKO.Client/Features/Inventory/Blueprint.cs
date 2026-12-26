using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Features.Inventory;

public record Blueprint(
    int Level,
    int? ProductId,
    int Quality,
    IReadOnlyList<BlueprintMaterial?> Materials,
    int UsesLeft,
    int BaseSuccessPercent,
    int FairyCoins)
{
    public const int TypeId = 69;

    public const int MaterialCount = 3;

    private const int QualityBase = 100;

    private const int SuccessPercentPerEnergy = 10;

    private const uint MaterialDigitsBase = 1_000;

    private const uint CountDivisor = 10;

    private static readonly CharacterStat[] MaterialStats =
        [CharacterStat.Strength, CharacterStat.Constitution, CharacterStat.Accuracy];

    public static Blueprint Read(BagItem instance)
    {
        var forge = unchecked((uint)instance.ForgeParameter);
        var materials = new BlueprintMaterial?[MaterialCount];

        for (var material = 0; material < MaterialCount; material++)
        {
            var itemId = (int)instance.InstanceStats.GetValueOrDefault(MaterialStats[material]);
            var digits = forge / (uint)Math.Pow(MaterialDigitsBase, MaterialCount - 1 - material) % MaterialDigitsBase;

            materials[material] = itemId != 0 ? new BlueprintMaterial(itemId, (int)(digits / CountDivisor)) : null;
        }

        var productId = (int)instance.InstanceStats.GetValueOrDefault(CharacterStat.Agility);
        var level = instance.RawDurability;
        var fairyCoins = instance.RawMaxDurability;

        return new Blueprint(level, productId != 0 ? productId : null, instance.MaxEnergy - QualityBase, materials,
            (int)instance.InstanceStats.GetValueOrDefault(CharacterStat.Spirit),
            instance.Energy * SuccessPercentPerEnergy, fairyCoins);
    }
}
