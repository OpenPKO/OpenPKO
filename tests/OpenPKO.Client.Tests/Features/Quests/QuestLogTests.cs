using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Client.Messages.Quests.Commands;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.Quests;

public class QuestLogTests
{
    private const int LeavesId = 721;

    private const int RecipeId = 726;

    private const int ShriveledLeaf = 4405;

    private const int Mushroom = 1847;

    private const int GreedyShroom = 103;

    private const uint AnneId = 42;

    private const string Ascaron = "Ascaron";

    private const int NoArea = 0;

    private static readonly LinkPlaceLookup Places = new(
        new MapTable([
            new MapEntry { Id = 1, Name = "garner", DisplayName = "Ascaron" },
            new MapEntry { Id = 2, Name = "magicsea", DisplayName = "Magical Ocean" }
        ]),
        new NpcTable([new NpcEntry { Id = 1, Name = "Senna", MapName = "Ascaron" }]),
        new AreaTable([]));

    private QuestLog _log;

    [SetUp]
    public void CreateLog()
    {
        _log = new QuestLog();
    }

    [Test]
    public void A_new_log_has_no_quests()
    {
        Assert.That(_log.Quests, Is.Empty);
        Assert.That(_log.SelectedQuestId, Is.Null);
    }

    [Test]
    public void A_list_replaces_the_quests_and_asks_for_the_details_of_each()
    {
        var commands = _log.List(Listed(Entry(LeavesId), Entry(RecipeId, QuestLogState.Complete)));

        Assert.That(_log.Quests.Select(quest => quest.QuestId), Is.EqualTo(new[] { LeavesId, RecipeId }));
        Assert.That(_log.Quests.Select(quest => quest.State),
            Is.EqualTo(new[] { QuestLogState.InProgress, QuestLogState.Complete }));
        Assert.That(commands.Select(command => command.QuestId), Is.EqualTo(new[] { LeavesId, RecipeId }));
    }

    [Test]
    public void A_list_selects_the_first_quest_when_the_selection_is_gone()
    {
        _log.List(Listed(Entry(LeavesId), Entry(RecipeId)));
        _log.Select(RecipeId);

        _log.List(Listed(Entry(LeavesId)));

        Assert.That(_log.SelectedQuestId, Is.EqualTo(LeavesId));
    }

    [Test]
    public void A_list_keeps_the_details_of_a_quest_that_stays()
    {
        _log.List(Listed(Entry(LeavesId)));
        _log.SetDetails(LeavesDetails(3));

        _log.List(Listed(Entry(LeavesId), Entry(RecipeId)));

        Assert.That(_log.Find(LeavesId)!.Details, Is.Not.Null);
    }

    [Test]
    public void An_added_quest_goes_at_the_end_and_its_details_are_asked_for()
    {
        _log.List(Listed(Entry(LeavesId)));

        var command = _log.Add(new QuestLogAddedEvent(RecipeId, QuestLogState.InProgress));

        Assert.That(_log.Quests.Select(quest => quest.QuestId), Is.EqualTo(new[] { LeavesId, RecipeId }));
        Assert.That(command.QuestId, Is.EqualTo(RecipeId));
    }

    [Test]
    public void An_added_quest_that_is_in_the_log_changes_its_state_and_stays_in_its_place()
    {
        _log.List(Listed(Entry(LeavesId), Entry(RecipeId)));

        _log.Add(new QuestLogAddedEvent(LeavesId, QuestLogState.Complete));

        Assert.That(_log.Quests.Select(quest => quest.QuestId), Is.EqualTo(new[] { LeavesId, RecipeId }));
        Assert.That(_log.Find(LeavesId)!.State, Is.EqualTo(QuestLogState.Complete));
    }

    [Test]
    public void The_first_added_quest_is_selected()
    {
        _log.Add(new QuestLogAddedEvent(RecipeId, QuestLogState.InProgress));

        Assert.That(_log.SelectedQuestId, Is.EqualTo(RecipeId));
    }

    [Test]
    public void A_state_change_changes_the_state_of_the_quest()
    {
        _log.List(Listed(Entry(LeavesId)));

        var isChanged = _log.ChangeState(new QuestLogStateChangedEvent(LeavesId, QuestLogState.Failed));

        Assert.That(isChanged, Is.True);
        Assert.That(_log.Find(LeavesId)!.State, Is.EqualTo(QuestLogState.Failed));
    }

    [Test]
    public void A_state_change_for_a_quest_that_is_not_in_the_log_changes_nothing()
    {
        Assert.That(_log.ChangeState(new QuestLogStateChangedEvent(LeavesId, QuestLogState.Failed)), Is.False);
        Assert.That(_log.Quests, Is.Empty);
    }

    [Test]
    public void A_removed_quest_leaves_the_log_and_the_selection_goes_to_the_first_quest()
    {
        _log.List(Listed(Entry(LeavesId), Entry(RecipeId)));
        _log.Select(LeavesId);

        _log.Remove(new QuestLogRemovedEvent(LeavesId));

        Assert.That(_log.Quests.Select(quest => quest.QuestId), Is.EqualTo(new[] { RecipeId }));
        Assert.That(_log.SelectedQuestId, Is.EqualTo(RecipeId));
    }

    [Test]
    public void The_last_removed_quest_leaves_no_selection()
    {
        _log.List(Listed(Entry(LeavesId)));

        _log.Remove(new QuestLogRemovedEvent(LeavesId));

        Assert.That(_log.SelectedQuestId, Is.Null);
    }

    [Test]
    public void Details_of_a_quest_in_the_log_give_its_title_and_objectives()
    {
        _log.List(Listed(Entry(LeavesId)));

        var isShown = _log.SetDetails(LeavesDetails(3));

        Assert.That(isShown, Is.True);
        Assert.That(_log.Find(LeavesId)!.Title, Is.EqualTo("Leaves Collection"));
        Assert.That(_log.Find(LeavesId)!.Details!.Objectives, Has.Count.EqualTo(2));
    }

    [Test]
    public void Details_of_a_quest_that_is_not_in_the_log_are_dropped()
    {
        Assert.That(_log.SetDetails(LeavesDetails(3)), Is.False);
        Assert.That(_log.Find(LeavesId), Is.Null);
    }

    [Test]
    public void A_selection_asks_for_the_details_of_the_quest()
    {
        _log.List(Listed(Entry(LeavesId), Entry(RecipeId)));

        var command = _log.Select(RecipeId);

        Assert.That(command!.QuestId, Is.EqualTo(RecipeId));
        Assert.That(_log.SelectedQuestId, Is.EqualTo(RecipeId));
    }

    [Test]
    public void A_selection_of_a_quest_that_is_not_in_the_log_asks_for_nothing()
    {
        Assert.That(_log.Select(RecipeId), Is.Null);
        Assert.That(_log.SelectedQuestId, Is.Null);
    }

    [Test]
    public void Progress_updates_each_objective_with_the_same_kind_and_target()
    {
        _log.List(Listed(Entry(LeavesId)));
        _log.SetDetails(LeavesDetails(3));

        var changed = _log.ApplyProgress(new QuestProgressChangedEvent(QuestObjectiveKind.Item, ShriveledLeaf, 10, 4));

        var objectives = _log.Find(LeavesId)!.Details!.Objectives;
        Assert.That(changed, Is.EqualTo(new[] { new QuestProgress(LeavesId, 0) }));
        Assert.That(objectives[0].CurrentCount, Is.EqualTo(4));
        Assert.That(objectives[1].CurrentCount, Is.EqualTo(0));
    }

    [Test]
    public void Progress_updates_the_objectives_of_every_quest_that_needs_the_target()
    {
        _log.List(Listed(Entry(LeavesId), Entry(RecipeId)));
        _log.SetDetails(LeavesDetails(3));
        _log.SetDetails(new QuestDetailsShownEvent(RecipeId, "Decoction Recipe",
            Details(new QuestObjective(QuestObjectiveKind.Item, ShriveledLeaf, 5, 0, string.Empty))));

        var changed = _log.ApplyProgress(new QuestProgressChangedEvent(QuestObjectiveKind.Item, ShriveledLeaf, 10, 4));

        Assert.That(changed.Select(progress => progress.QuestId), Is.EqualTo(new[] { LeavesId, RecipeId }));
        Assert.That(_log.Find(RecipeId)!.Details!.Objectives[0].CurrentCount, Is.EqualTo(4));
    }

    [Test]
    public void Progress_of_another_kind_with_the_same_id_changes_nothing()
    {
        _log.List(Listed(Entry(LeavesId)));
        _log.SetDetails(LeavesDetails(3));

        var changed = _log.ApplyProgress(new QuestProgressChangedEvent(QuestObjectiveKind.Kill, ShriveledLeaf, 10, 4));

        Assert.That(changed, Is.Empty);
        Assert.That(_log.Find(LeavesId)!.Details!.Objectives[0].CurrentCount, Is.EqualTo(3));
    }

    [Test]
    public void Progress_of_a_kill_updates_the_kill_objective()
    {
        _log.List(Listed(Entry(LeavesId)));
        _log.SetDetails(LeavesDetails(3));

        _log.ApplyProgress(new QuestProgressChangedEvent(QuestObjectiveKind.Kill, GreedyShroom, 5, 5));

        Assert.That(_log.Find(LeavesId)!.Details!.Objectives[1].CurrentCount, Is.EqualTo(5));
    }

    [Test]
    public void Progress_for_a_quest_with_no_details_yet_changes_nothing()
    {
        _log.List(Listed(Entry(LeavesId)));

        Assert.That(_log.ApplyProgress(new QuestProgressChangedEvent(QuestObjectiveKind.Item, Mushroom, 10, 4)),
            Is.Empty);
    }

    [Test]
    public void A_bag_with_fewer_items_than_the_count_asks_for_the_details_of_the_quests_that_need_them()
    {
        _log.List(Listed(Entry(LeavesId), Entry(RecipeId)));
        _log.SetDetails(LeavesDetails(7));
        _log.SetDetails(new QuestDetailsShownEvent(RecipeId, "Decoction Recipe",
            Details(new QuestObjective(QuestObjectiveKind.Item, Mushroom, 5, 2, string.Empty))));

        var commands = _log.SyncItemObjectives(itemId => itemId == ShriveledLeaf ? 4 : 2);

        Assert.That(commands.Select(command => command.QuestId), Is.EqualTo(new[] { LeavesId }));
    }

    [Test]
    public void A_bag_with_more_items_than_the_needed_count_asks_for_nothing()
    {
        _log.List(Listed(Entry(LeavesId)));
        _log.SetDetails(LeavesDetails(10));

        Assert.That(_log.SyncItemObjectives(_ => 25), Is.Empty);
        Assert.That(_log.SyncItemObjectives(_ => 10), Is.Empty);
        Assert.That(_log.SyncItemObjectives(_ => 9).Select(command => command.QuestId),
            Is.EqualTo(new[] { LeavesId }));
    }

    [Test]
    public void A_bag_check_skips_kill_objectives_and_quests_with_no_details()
    {
        _log.List(Listed(Entry(LeavesId), Entry(RecipeId)));
        _log.SetDetails(new QuestDetailsShownEvent(LeavesId, "Leaves Collection",
            Details(new QuestObjective(QuestObjectiveKind.Kill, GreedyShroom, 5, 3, string.Empty))));

        Assert.That(_log.SyncItemObjectives(_ => 0), Is.Empty);
    }

    [Test]
    public void A_quest_log_link_gives_the_same_walk_target_as_the_same_npc_dialog_link()
    {
        var dialog = new NpcDialog();

        dialog.SetPage(new NpcDialogPageShownEvent(AnneId, 0, "Anne: See <jSenna(2223, 2785)>.", [], []),
            "Nurse - Anne");

        var questLog = QuestLogWithText("See <jSenna(2223, 2785)>.");

        Assert.That(dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places).WalkTarget,
            Is.EqualTo(new Vector2(2223f, 2785f)));
        Assert.That(questLog.FollowLink(1)?.Point, Is.EqualTo(new Vector2(2223f, 2785f)));
        Assert.That(Places.IsOnMap(questLog.FollowLink(1)!, Ascaron, FindAreaIdAt), Is.True);
    }

    [Test]
    public void A_quest_log_link_whose_place_is_another_map_gives_a_place_on_another_map()
    {
        var questLog = QuestLogWithText("Go to <jMagical Ocean(1350, 550)>.");

        Assert.That(questLog.FollowLink(1)?.Point, Is.EqualTo(new Vector2(1350f, 550f)));
        Assert.That(Places.IsOnMap(questLog.FollowLink(1)!, Ascaron, FindAreaIdAt), Is.False);
    }

    [Test]
    public void A_quest_log_link_of_a_text_objective_gives_its_place()
    {
        _log.List(Listed(Entry(LeavesId), Entry(RecipeId)));
        _log.SetDetails(new QuestDetailsShownEvent(RecipeId, "Decoction Recipe", Details(
            new QuestObjective(QuestObjectiveKind.Item, ShriveledLeaf, 5, 0, string.Empty),
            new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Look for Merrix at (1118, 3611)"))));

        Assert.That(_log.FollowObjectiveLink(RecipeId, 1, 1)?.Point, Is.EqualTo(new Vector2(1118f, 3611f)));
        Assert.That(_log.FollowObjectiveLink(RecipeId, 1, 0), Is.Null);
        Assert.That(_log.FollowObjectiveLink(RecipeId, 0, 0), Is.Null);
        Assert.That(_log.FollowObjectiveLink(RecipeId, 2, 0), Is.Null);
        Assert.That(_log.FollowObjectiveLink(LeavesId, 1, 1), Is.Null);
    }

    [Test]
    public void A_quest_log_click_on_a_part_that_is_not_a_link_gives_no_place()
    {
        var questLog = QuestLogWithText("Go to <jMagical Ocean(1350, 550)>.");

        Assert.That(questLog.FollowLink(0), Is.Null);
        Assert.That(questLog.FollowLink(9), Is.Null);
        Assert.That(new QuestLog().FollowLink(1), Is.Null);
    }

    private static QuestLogListedEvent Listed(params QuestLogEntry[] entries)
    {
        return new QuestLogListedEvent(entries);
    }

    private static QuestLogEntry Entry(int questId, QuestLogState state = QuestLogState.InProgress)
    {
        return new QuestLogEntry(questId, state);
    }

    private static QuestDetailsShownEvent LeavesDetails(int leafCount)
    {
        return new QuestDetailsShownEvent(LeavesId, "Leaves Collection", Details(
            new QuestObjective(QuestObjectiveKind.Item, ShriveledLeaf, 10, leafCount, string.Empty),
            new QuestObjective(QuestObjectiveKind.Kill, GreedyShroom, 5, 0, string.Empty)));
    }

    private static QuestDetails Details(params QuestObjective[] objectives)
    {
        return new QuestDetails(objectives, QuestRewardMode.All, [], "Ditto: Bring me leaves.");
    }

    private static QuestLog QuestLogWithText(string text)
    {
        var questLog = new QuestLog();

        questLog.Add(new QuestLogAddedEvent(7, QuestLogState.InProgress));
        questLog.SetDetails(new QuestDetailsShownEvent(7, "Leaves",
            new QuestDetails([], QuestRewardMode.All, [], text)));

        return questLog;
    }

    private static int FindAreaIdAt(Vector2 point)
    {
        return NoArea;
    }
}
