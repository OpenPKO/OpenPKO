using System.Numerics;
using NUnit.Framework;
using Top.Client.Features.NpcDialogs;
using Top.Client.Features.Quests;
using Top.Client.Messages.Quests.Data;
using Top.Contracts.Tables.World;

namespace Top.Client.Tests.Features.NpcDialogs;

public class LinkPlaceLookupTests
{
    private const string Ascaron = "Ascaron";

    private static readonly LinkPlaceLookup Places = new(
        new MapTable([
            new MapEntry { Id = 1, Name = "garner", DisplayName = "Ascaron" },
            new MapEntry { Id = 2, Name = "magicsea", DisplayName = "Magical Ocean" }
        ]),
        new NpcTable([
            new NpcEntry { Id = 1, Name = "Senna", MapName = "Ascaron" },
            new NpcEntry { Id = 2, Name = "Granny Dong", MapName = "Magical Ocean" }
        ]),
        new AreaTable([]));

    [Test]
    public void A_quest_place_link_on_the_current_map_gives_a_point_and_a_link_to_another_map_gives_none()
    {
        LoggedQuest[] quests =
        [
            Quest(1, "Go to <jAscaron(1497, 1707)>, then to <jMagical Ocean(1350, 550)>."),
            new LoggedQuest(2, QuestLogState.InProgress),
            Quest(3, "See <jSenna(2223, 2785)> and <jGranny Dong(795,363)>. Talk to <bSenna>.")
        ];

        Assert.That(Places.ListQuestPoints(quests, Ascaron, _ => 0),
            Is.EqualTo(new[] { new Vector2(1497f, 1707f), new Vector2(2223f, 2785f) }));
    }

    [Test]
    public void A_place_link_in_a_text_objective_gives_a_point_once()
    {
        LoggedQuest[] quests =
        [
            Quest(1, "See <jSenna(2223, 2785)>.",
                new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Look for <jSenna(2223, 2785)>"),
                new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Buy wine at <jArgent Bar(2222, 2989)>"))
        ];

        Assert.That(Places.ListQuestPoints(quests, Ascaron, _ => 0),
            Is.EqualTo(new[] { new Vector2(2223f, 2785f), new Vector2(2222f, 2989f) }));
    }

    private static LoggedQuest Quest(int questId, string text, params QuestObjective[] objectives)
    {
        return new LoggedQuest(questId, QuestLogState.InProgress, "Quest",
            new QuestDetails(objectives, QuestRewardMode.All, [], text));
    }
}
