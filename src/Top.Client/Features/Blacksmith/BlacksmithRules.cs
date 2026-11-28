using System;
using System.Collections.Generic;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.Blacksmith;

public record BlacksmithRules(IReadOnlySet<int> EquipmentTypeIds, int SocketLimit, int EffectivenessLimit)
{
    public const int FirstSocketPliersId = 1020;

    public const int SecondSocketPliersId = 6870;

    public const int ThirdSocketPliersId = 6871;

    public const int AttributeGemTypeId = 49;

    public const int RefiningGemTypeId = 50;

    private const int StabilizerTypeId = 51;

    private const int CatalystTypeId = 52;

    private const int CompositionScrollTypeId = 47;

    private const int StrengtheningScrollTypeId = 62;

    private const int StrengtheningCrystalTypeId = 63;

    private const int UpgradeStoneTypeId = 41;

    public static readonly BlacksmithRules Default = new(
        new HashSet<int> { 1, 2, 3, 4, 7, 9, 11, 20, 22, 23, 24, 25, 26, 27, 81, 82, 83, 88 }, 3, 10);

    private static readonly int[] PliersIds = [FirstSocketPliersId, SecondSocketPliersId, ThirdSocketPliersId];

    public static int? FindPliersSocket(int itemId)
    {
        var index = Array.IndexOf(PliersIds, itemId);

        return index >= 0 ? index + 1 : null;
    }

    public bool Accepts(BlacksmithSlotKind slot, ItemEntry item)
    {
        return slot switch
        {
            BlacksmithSlotKind.Equipment => EquipmentTypeIds.Contains(item.TypeId),
            BlacksmithSlotKind.AttributeGem => item.TypeId == AttributeGemTypeId,
            BlacksmithSlotKind.RefiningGem => item.TypeId == RefiningGemTypeId,
            BlacksmithSlotKind.Stabilizer => item.TypeId == StabilizerTypeId,
            BlacksmithSlotKind.Catalyst => item.TypeId == CatalystTypeId,
            BlacksmithSlotKind.CompositionScroll => item.TypeId == CompositionScrollTypeId,
            BlacksmithSlotKind.Gem => item.TypeId is AttributeGemTypeId or RefiningGemTypeId,
            BlacksmithSlotKind.StrengtheningScroll => item.TypeId == StrengtheningScrollTypeId,
            BlacksmithSlotKind.StrengtheningCrystal => item.TypeId == StrengtheningCrystalTypeId,
            BlacksmithSlotKind.UpgradeStone => item.TypeId == UpgradeStoneTypeId,
            BlacksmithSlotKind.Pliers => FindPliersSocket(item.Id) != null,
            _ => false,
        };
    }
}
