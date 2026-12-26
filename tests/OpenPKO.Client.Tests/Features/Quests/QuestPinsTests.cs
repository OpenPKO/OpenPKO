using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Tests.Features.Quests;

public class QuestPinsTests
{
    private const int LeavesId = 721;

    private const int RecipeId = 726;

    private const int ShroomsId = 215;

    private const int StoneId = 216;

    [Test]
    public void New_pins_have_no_quest_and_auto_pin_off()
    {
        var pins = new QuestPins(false, []);

        Assert.That(pins.PinnedQuestIds, Is.Empty);
        Assert.That(pins.IsAutoPinOn, Is.False);
    }

    [Test]
    public void Pin_keeps_at_most_three_quests_in_the_order_of_the_pins()
    {
        var pins = new QuestPins(false, []);

        var results = new[] { pins.Pin(RecipeId), pins.Pin(LeavesId), pins.Pin(ShroomsId), pins.Pin(StoneId) };

        Assert.That(results, Is.EqualTo(new[] { true, true, true, false }));
        Assert.That(pins.PinnedQuestIds, Is.EqualTo(new[] { RecipeId, LeavesId, ShroomsId }));
        Assert.That(pins.CanPin(StoneId), Is.False);
        Assert.That(pins.Pin(LeavesId), Is.False);
    }

    [Test]
    public void Unpin_frees_the_place_of_the_quest()
    {
        var pins = new QuestPins(false, [LeavesId, RecipeId, ShroomsId]);

        Assert.That(pins.Unpin(RecipeId), Is.True);
        Assert.That(pins.Unpin(RecipeId), Is.False);
        Assert.That(pins.PinnedQuestIds, Is.EqualTo(new[] { LeavesId, ShroomsId }));
        Assert.That(pins.CanPin(StoneId), Is.True);
    }

    [Test]
    public void An_accepted_quest_is_pinned_only_when_auto_pin_is_on()
    {
        var pins = new QuestPins(false, []);

        Assert.That(pins.PinAcceptedQuest(LeavesId), Is.False);

        pins.ChangeAutoPin(true);

        Assert.That(pins.PinAcceptedQuest(RecipeId), Is.True);
        Assert.That(pins.PinnedQuestIds, Is.EqualTo(new[] { RecipeId }));
    }

    [Test]
    public void An_accepted_quest_with_three_pinned_quests_goes_only_to_the_book()
    {
        var pins = new QuestPins(true, [LeavesId, RecipeId, ShroomsId]);

        Assert.That(pins.PinAcceptedQuest(StoneId), Is.False);
        Assert.That(pins.PinnedQuestIds, Is.EqualTo(new[] { LeavesId, RecipeId, ShroomsId }));
    }

    [Test]
    public void A_pinned_quest_that_leaves_the_log_gives_its_place_to_the_newest_unpinned_quest_with_auto_pin_on()
    {
        var pins = new QuestPins(true, [LeavesId, RecipeId, ShroomsId]);

        var isChanged = pins.UnpinRemovedQuest(RecipeId, Log(LeavesId, StoneId, ShroomsId, 300));

        Assert.That(isChanged, Is.True);
        Assert.That(pins.PinnedQuestIds, Is.EqualTo(new[] { LeavesId, ShroomsId, 300 }));
    }

    [Test]
    public void A_pinned_quest_that_leaves_the_log_leaves_its_place_free_with_auto_pin_off()
    {
        var pins = new QuestPins(false, [LeavesId, RecipeId]);

        Assert.That(pins.UnpinRemovedQuest(RecipeId, Log(LeavesId, StoneId)), Is.True);
        Assert.That(pins.PinnedQuestIds, Is.EqualTo(new[] { LeavesId }));
    }

    [Test]
    public void An_unpinned_quest_that_leaves_the_log_changes_no_pin()
    {
        var pins = new QuestPins(true, [LeavesId]);

        Assert.That(pins.UnpinRemovedQuest(StoneId, Log(LeavesId, RecipeId)), Is.False);
        Assert.That(pins.PinnedQuestIds, Is.EqualTo(new[] { LeavesId }));
    }

    [Test]
    public void A_listed_log_drops_the_pins_of_quests_that_are_not_in_it()
    {
        var pins = new QuestPins(true, [LeavesId, RecipeId, ShroomsId]);

        Assert.That(pins.UnpinMissingQuests(Log(ShroomsId, LeavesId, StoneId)), Is.True);
        Assert.That(pins.PinnedQuestIds, Is.EqualTo(new[] { LeavesId, ShroomsId }));
        Assert.That(pins.UnpinMissingQuests(Log(ShroomsId, LeavesId)), Is.False);
    }

    [Test]
    public void Saved_pins_keep_their_order_and_at_most_three_quests()
    {
        var pins = new QuestPins(true, [StoneId, LeavesId, StoneId, RecipeId, ShroomsId]);

        Assert.That(pins.PinnedQuestIds, Is.EqualTo(new[] { StoneId, LeavesId, RecipeId }));
        Assert.That(pins.IsAutoPinOn, Is.True);
    }

    private static LoggedQuest[] Log(params int[] questIds)
    {
        return questIds.Select(questId => new LoggedQuest(questId, QuestLogState.InProgress)).ToArray();
    }
}
