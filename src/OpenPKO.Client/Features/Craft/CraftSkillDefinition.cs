using System.Collections.Generic;
using OpenPKO.Client.Messages.Craft.Data;

namespace OpenPKO.Client.Features.Craft;

public record CraftSkillDefinition(
    CraftSkill Skill,
    string TextKeyPart,
    IReadOnlyList<CraftSlotKind> SlotKinds,
    int? BlueprintItemId,
    int ToolItemId,
    bool HasRepeatCount,
    string GameScenePath)
{
    private static readonly IReadOnlyList<CraftSlotKind> BlueprintSlotKinds =
    [
        CraftSlotKind.Fairy, CraftSlotKind.Blueprint, CraftSlotKind.Tool, CraftSlotKind.Material,
        CraftSlotKind.Material, CraftSlotKind.Material,
    ];

    private static readonly IReadOnlyDictionary<CraftSkill, CraftSkillDefinition> Definitions =
        new Dictionary<CraftSkill, CraftSkillDefinition>
        {
            [CraftSkill.Manufacturing] = new(CraftSkill.Manufacturing, "manufacturing", BlueprintSlotKinds, 2_300,
                1_068, true, "res://Features/Craft/ManufacturingGame.tscn"),
            [CraftSkill.Cooking] = new(CraftSkill.Cooking, "cooking", BlueprintSlotKinds, 2_302, 1_067, false,
                "res://Features/Craft/CookingGame.tscn"),
            [CraftSkill.Crafting] = new(CraftSkill.Crafting, "crafting", BlueprintSlotKinds, 2_301, 1_069, false,
                "res://Features/Craft/CraftingGame.tscn"),
            [CraftSkill.Analyze] = new(CraftSkill.Analyze, "analyze",
                [CraftSlotKind.Fairy, CraftSlotKind.Tool, CraftSlotKind.Equipment, CraftSlotKind.Catalyst], null,
                1_070, false, "res://Features/Craft/AnalyzeGame.tscn"),
        };

    public CraftAnswerKind AnswerKind => CraftRequestLayout.Of(Skill).AnswerKind;

    public bool HasProduct => BlueprintItemId != null;

    public bool HasStop => AnswerKind != CraftAnswerKind.Bet;

    public static CraftSkillDefinition? Find(CraftSkill skill)
    {
        return Definitions.GetValueOrDefault(skill);
    }
}
