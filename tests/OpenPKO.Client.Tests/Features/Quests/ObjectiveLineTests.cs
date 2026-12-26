using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Quests;

public class ObjectiveLineTests
{
    private static readonly ItemTable Items = new([new ItemEntry { Id = 4405, Name = "Shriveled Leaf" }]);

    private static readonly CharacterTable Characters = new([new CharacterEntry { Id = 103, Name = "Greedy Shroom" }]);

    [Test]
    public void An_item_objective_names_the_item_and_keeps_its_counts()
    {
        var line = Describe(new QuestObjective(QuestObjectiveKind.Item, 4405, 10, 3, string.Empty));

        Assert.That(line.Name!.Key, Is.EqualTo("quest.objective.item"));
        Assert.That(line.Name.Arguments!["name"], Is.EqualTo("Shriveled Leaf"));
        Assert.That(line.CurrentCount, Is.EqualTo(3));
        Assert.That(line.Count, Is.EqualTo(10));
        Assert.That(line.IsCounted, Is.True);
        Assert.That(line.IsDone, Is.False);
    }

    [Test]
    public void A_kill_objective_names_the_character()
    {
        var line = Describe(new QuestObjective(QuestObjectiveKind.Kill, 103, 5, 5, string.Empty));

        Assert.That(line.Name!.Key, Is.EqualTo("quest.objective.kill"));
        Assert.That(line.Name.Arguments!["name"], Is.EqualTo("Greedy Shroom"));
        Assert.That(line.IsDone, Is.True);
    }

    [Test]
    public void An_objective_whose_target_is_not_in_the_table_names_the_id()
    {
        var item = Describe(new QuestObjective(QuestObjectiveKind.Item, 9, 1, 0, string.Empty));
        var kill = Describe(new QuestObjective(QuestObjectiveKind.Kill, 9, 1, 0, string.Empty));

        Assert.That(item.Name!.Key, Is.EqualTo("quest.objective.unknown-item"));
        Assert.That(kill.Name!.Key, Is.EqualTo("quest.objective.unknown-kill"));
        Assert.That(kill.Name.Arguments!["id"], Is.EqualTo(9));
    }

    [Test]
    public void A_text_objective_is_its_markup_and_is_not_counted()
    {
        var line = Describe(new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Talk to <jSenna(2223, 2785)>"));

        Assert.That(line.Name, Is.Null);
        Assert.That(line.Markup, Is.EqualTo("Talk to <jSenna(2223, 2785)>"));
        Assert.That(line.IsCounted, Is.False);
        Assert.That(line.IsDone, Is.False);
    }

    private static ObjectiveLine Describe(QuestObjective objective)
    {
        return ObjectiveLine.Map([objective], Items, Characters).Single();
    }
}
