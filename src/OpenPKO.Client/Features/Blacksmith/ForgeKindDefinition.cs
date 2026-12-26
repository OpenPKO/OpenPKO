using System.Collections.Generic;
using OpenPKO.Client.Messages.Forge.Data;

namespace OpenPKO.Client.Features.Blacksmith;

public record ForgeKindDefinition(
    string TextKeyPart,
    IReadOnlyList<BlacksmithSlotKind> SlotKinds,
    IReadOnlyList<int> MainSlotIndexes,
    bool PlaysResultEffect)
{
    private static readonly IReadOnlyDictionary<ForgeKind, ForgeKindDefinition> Definitions =
        new Dictionary<ForgeKind, ForgeKindDefinition>
        {
            [ForgeKind.Forge] = new("forge",
                [BlacksmithSlotKind.Equipment, BlacksmithSlotKind.AttributeGem, BlacksmithSlotKind.RefiningGem], [0],
                true),
            [ForgeKind.Socket] = new("socket",
                [BlacksmithSlotKind.Equipment, BlacksmithSlotKind.Stabilizer, BlacksmithSlotKind.Catalyst], [0], true),
            [ForgeKind.Combine] = new("combine",
                [BlacksmithSlotKind.CompositionScroll, BlacksmithSlotKind.Gem, BlacksmithSlotKind.Gem], [1, 2], true),
            [ForgeKind.Effectiveness] = new("effectiveness",
            [
                BlacksmithSlotKind.StrengtheningScroll, BlacksmithSlotKind.Equipment,
                BlacksmithSlotKind.StrengtheningCrystal,
            ], [1], true),
            [ForgeKind.EquipmentUpgrade] = new("equipment-upgrade",
                [BlacksmithSlotKind.Equipment, BlacksmithSlotKind.UpgradeStone], [0], false),
            [ForgeKind.GemExtraction] = new("gem-extraction",
                [BlacksmithSlotKind.Equipment, BlacksmithSlotKind.Pliers], [0], false),
        };

    public static ForgeKindDefinition Of(ForgeKind kind)
    {
        return Definitions[kind];
    }
}
