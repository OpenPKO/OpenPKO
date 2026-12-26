using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Quests;

public record ObjectiveLine(LocalizedText? Name, string Markup, int CurrentCount, int Count)
{
    public bool IsCounted => Name != null;

    public bool IsDone => IsCounted && CurrentCount >= Count;

    public static IReadOnlyList<ObjectiveLine> Map(IReadOnlyList<QuestObjective> objectives, ItemTable items,
        CharacterTable characters)
    {
        return objectives.Select(objective => objective.Kind switch
        {
            QuestObjectiveKind.Item => Counted(objective, items.TryGetById(objective.TargetId, out var item)
                ? new LocalizedText("quest.objective.item", Named(item.Name))
                : new LocalizedText("quest.objective.unknown-item", Numbered(objective.TargetId))),
            QuestObjectiveKind.Kill => Counted(objective,
                characters.TryGetById(objective.TargetId, out var character)
                    ? new LocalizedText("quest.objective.kill", Named(character.Name))
                    : new LocalizedText("quest.objective.unknown-kill", Numbered(objective.TargetId))),
            _ => new ObjectiveLine(null, objective.Text, 0, 0)
        }).ToList();
    }

    private static ObjectiveLine Counted(QuestObjective objective, LocalizedText name)
    {
        return new ObjectiveLine(name, string.Empty, objective.CurrentCount, objective.Count);
    }

    private static Dictionary<string, object> Named(string name)
    {
        return new Dictionary<string, object> { ["name"] = name };
    }

    private static Dictionary<string, object> Numbered(int id)
    {
        return new Dictionary<string, object> { ["id"] = id };
    }
}
