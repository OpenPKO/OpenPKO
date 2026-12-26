using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.NpcDialogs;

public class NpcDialogTests
{
    private const uint AnneId = 42;

    private const uint MaryId = 43;

    private const string Ascaron = "Ascaron";

    private const int ArgentCityArea = 1;

    private const int NoArea = 0;

    private static readonly LinkPlaceLookup Places = new(
        new MapTable([
            new MapEntry { Id = 1, Name = "garner", DisplayName = "Ascaron" },
            new MapEntry { Id = 2, Name = "magicsea", DisplayName = "Magical Ocean" }
        ]),
        new NpcTable([
            new NpcEntry { Id = 1, Name = "Senna", MapName = "Ascaron" },
            new NpcEntry { Id = 2, Name = "Granny Dong", MapName = "Magical Ocean" }
        ]),
        new AreaTable([
            new AreaEntry { Id = ArgentCityArea, Name = "Argent City", Kind = AreaKind.City },
            new AreaEntry { Id = 2, Name = "Shaitan City", Kind = AreaKind.City }
        ]));

    private static readonly Vector2 ArgentCityPoint = new(2231f, 2778f);

    private static readonly Vector2 AnnePosition = new(100f, 100f);

    private NpcDialog _dialog;

    [SetUp]
    public void CreateDialog()
    {
        _dialog = new NpcDialog();
    }

    [Test]
    public void A_new_dialog_is_closed()
    {
        Assert.That(_dialog.IsOpen, Is.False);
    }

    [Test]
    public void A_page_opens_the_dialog_with_the_name_and_the_role_split_from_role_dash_name()
    {
        _dialog.SetPage(Page(AnneId, 0, "Hello"), "Nurse - Anne");

        Assert.That(_dialog.IsOpen, Is.True);
        Assert.That(_dialog.NpcId, Is.EqualTo(AnneId));
        Assert.That(_dialog.NpcName, Is.EqualTo("Anne"));
        Assert.That(_dialog.NpcRole, Is.EqualTo("Nurse"));
        Assert.That(_dialog.Text, Is.EqualTo("Hello"));
    }

    [Test]
    public void A_name_without_the_separator_is_the_name_only_with_no_role()
    {
        _dialog.SetPage(Page(AnneId, 0, "Hello"), "Anne");

        Assert.That(_dialog.NpcName, Is.EqualTo("Anne"));
        Assert.That(_dialog.NpcRole, Is.Empty);
    }

    [Test]
    public void The_name_prefix_is_removed_from_the_start_of_the_text()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Hi! I am Nurse Anne."), "Nurse - Anne");

        Assert.That(_dialog.Text, Is.EqualTo("Hi! I am Nurse Anne."));
    }

    [Test]
    public void The_full_name_prefix_is_removed_from_the_start_of_the_text()
    {
        _dialog.SetPage(Page(AnneId, 0, "Nurse - Anne: I am quite busy."), "Nurse - Anne");

        Assert.That(_dialog.Text, Is.EqualTo("I am quite busy."));
    }

    [Test]
    public void A_name_inside_the_text_stays()
    {
        _dialog.SetPage(Page(AnneId, 0, "Ask Anne: she knows."), "Nurse - Anne");

        Assert.That(_dialog.Text, Is.EqualTo("Ask Anne: she knows."));
    }

    [Test]
    public void A_legacy_line_break_becomes_one_space()
    {
        _dialog.SetPage(Page(AnneId, 0, "If you_think so, bring this _letter_ here."),
            "Nurse - Anne");

        Assert.That(_dialog.Text, Is.EqualTo("If you think so, bring this letter here."));
    }

    [Test]
    public void A_page_for_another_npc_replaces_the_dialog()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Hello"), "Nurse - Anne");

        _dialog.SetPage(Page(MaryId, 0, "Mary: Ahoy"), "Mary");

        Assert.That(_dialog.NpcId, Is.EqualTo(MaryId));
        Assert.That(_dialog.NpcName, Is.EqualTo("Mary"));
        Assert.That(_dialog.NpcRole, Is.Empty);
        Assert.That(_dialog.Text, Is.EqualTo("Ahoy"));
    }

    [Test]
    public void Close_closes_the_dialog()
    {
        ShowAnne();

        _dialog.Close();

        Assert.That(_dialog.IsOpen, Is.False);
    }

    [Test]
    public void A_close_from_the_server_for_the_npc_of_the_dialog_closes_it()
    {
        ShowAnne();

        _dialog.CloseByServer(new NpcDialogClosedEvent(AnneId));

        Assert.That(_dialog.IsOpen, Is.False);
    }

    [Test]
    public void A_close_from_the_server_for_another_npc_keeps_the_dialog_open()
    {
        ShowAnne();

        _dialog.CloseByServer(new NpcDialogClosedEvent(MaryId));

        Assert.That(_dialog.IsOpen, Is.True);
    }

    [Test]
    public void The_dialog_stays_open_while_the_player_is_within_3_meters_of_the_npc()
    {
        ShowAnne();

        var isClosed = _dialog.CloseByDistance(new Vector2(100f, 103f), AnnePosition);

        Assert.That(_dialog.IsOpen, Is.True);
        Assert.That(isClosed, Is.False);
    }

    [Test]
    public void The_dialog_closes_when_the_player_is_further_than_3_meters_from_the_npc()
    {
        ShowAnne();

        var isClosed = _dialog.CloseByDistance(new Vector2(100f, 103.1f), AnnePosition);

        Assert.That(_dialog.IsOpen, Is.False);
        Assert.That(isClosed, Is.True);
    }

    [Test]
    public void The_dialog_of_an_npc_that_is_not_in_view_does_not_close_by_distance()
    {
        _dialog.SetPage(Page(uint.MaxValue, 255, "Not enough gold."), string.Empty);

        _dialog.CloseByDistance(new Vector2(500f, 500f), null);

        Assert.That(_dialog.IsOpen, Is.True);
    }

    [Test]
    public void A_page_shows_its_options_as_rows()
    {
        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", ["Buy medicine", "Regarding Argent City"]), "Nurse - Anne");

        Assert.That(_dialog.Options.Select(option => option.Text),
            Is.EqualTo(new[] { "Buy medicine", "Regarding Argent City" }));
        Assert.That(_dialog.Options.Select(option => option.Address), Is.All.Null);
    }

    [Test]
    public void A_page_shows_up_to_8_options()
    {
        var options = Enumerable.Range(1, 10).Select(number => $"Option {number}").ToArray();

        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", options), "Nurse - Anne");

        Assert.That(_dialog.Options.Select(option => option.Text), Is.EqualTo(options.Take(8)));
    }

    [Test]
    public void A_click_on_an_option_asks_for_it_with_the_page_and_the_option_index()
    {
        ShowAnneWithOptions();

        var step = _dialog.SelectOption(1);

        var command = (SelectNpcDialogOptionCommand)step.Command!;
        Assert.That(command.NpcId, Is.EqualTo(AnneId));
        Assert.That(command.PageId, Is.EqualTo(3));
        Assert.That(command.OptionIndex, Is.EqualTo(1));
        Assert.That(step.IsDialogChanged, Is.True);
    }

    [Test]
    public void A_selection_disables_the_options_until_the_next_page()
    {
        ShowAnneWithOptions();

        _dialog.SelectOption(0);

        Assert.That(_dialog.IsWaiting, Is.True);
        Assert.That(_dialog.SelectOption(1), Is.EqualTo(NpcDialogStep.None));
    }

    [Test]
    public void The_next_page_replaces_the_content_and_enables_the_options()
    {
        ShowAnneWithOptions();
        _dialog.SelectOption(0);

        _dialog.SetPage(Page(AnneId, 4, "Anne: Pick one", ["Potion"]), "Nurse - Anne");

        Assert.That(_dialog.IsWaiting, Is.False);
        Assert.That(_dialog.Text, Is.EqualTo("Pick one"));
        Assert.That(_dialog.Options.Select(option => option.Text), Is.EqualTo(new[] { "Potion" }));
        Assert.That(((SelectNpcDialogOptionCommand)_dialog.SelectOption(0).Command!).PageId, Is.EqualTo(4));
    }

    [Test]
    public void A_selection_with_no_answer_closes_the_dialog_after_3_seconds()
    {
        ShowAnneWithOptions();
        _dialog.SelectOption(0);

        var isClosedEarly = _dialog.CloseByTimeout(TimeSpan.FromSeconds(2.9));
        var isClosedLate = _dialog.CloseByTimeout(TimeSpan.FromSeconds(0.1));

        Assert.That(isClosedEarly, Is.False);
        Assert.That(isClosedLate, Is.True);
        Assert.That(_dialog.IsOpen, Is.False);
    }

    [Test]
    public void An_open_dialog_with_no_selection_stays_open_after_3_seconds()
    {
        ShowAnneWithOptions();

        _dialog.CloseByTimeout(TimeSpan.FromSeconds(10));

        Assert.That(_dialog.IsOpen, Is.True);
    }

    [Test]
    public void A_page_within_3_seconds_of_a_selection_stops_the_timeout()
    {
        ShowAnneWithOptions();
        _dialog.SelectOption(0);
        _dialog.CloseByTimeout(TimeSpan.FromSeconds(2));

        ShowAnneWithOptions();
        _dialog.CloseByTimeout(TimeSpan.FromSeconds(2));

        Assert.That(_dialog.IsOpen, Is.True);
    }

    [Test]
    public void A_new_page_has_no_focus()
    {
        ShowAnneWithOptions();

        Assert.That(_dialog.FocusedOptionIndex, Is.Null);
    }

    [Test]
    public void Down_focuses_the_first_option_then_the_next_and_stops_at_the_last()
    {
        ShowAnneWithOptions();

        _dialog.MoveFocus(1);
        var first = _dialog.FocusedOptionIndex;
        _dialog.MoveFocus(1);
        var second = _dialog.FocusedOptionIndex;
        _dialog.MoveFocus(1);

        Assert.That(first, Is.EqualTo(0));
        Assert.That(second, Is.EqualTo(1));
        Assert.That(_dialog.FocusedOptionIndex, Is.EqualTo(1));
    }

    [Test]
    public void Up_focuses_the_last_option_then_the_previous_and_stops_at_the_first()
    {
        ShowAnneWithOptions();

        _dialog.MoveFocus(-1);
        var last = _dialog.FocusedOptionIndex;
        _dialog.MoveFocus(-1);
        _dialog.MoveFocus(-1);

        Assert.That(last, Is.EqualTo(1));
        Assert.That(_dialog.FocusedOptionIndex, Is.EqualTo(0));
    }

    [Test]
    public void The_focus_does_not_move_while_the_options_are_disabled()
    {
        ShowAnneWithOptions();
        _dialog.MoveFocus(1);
        _dialog.SelectOption(0);

        _dialog.MoveFocus(1);

        Assert.That(_dialog.FocusedOptionIndex, Is.EqualTo(0));
    }

    [Test]
    public void The_focus_does_not_move_on_a_page_with_no_options()
    {
        ShowAnne();

        _dialog.MoveFocus(1);

        Assert.That(_dialog.FocusedOptionIndex, Is.Null);
    }

    [Test]
    public void Enter_selects_the_focused_option()
    {
        ShowAnneWithOptions();
        _dialog.MoveFocus(-1);

        var step = _dialog.SelectFocusedRow();

        Assert.That(((SelectNpcDialogOptionCommand)step.Command!).OptionIndex, Is.EqualTo(1));
    }

    [Test]
    public void Enter_with_no_focus_selects_nothing()
    {
        ShowAnneWithOptions();

        Assert.That(_dialog.SelectFocusedRow(), Is.EqualTo(NpcDialogStep.None));
        Assert.That(_dialog.IsWaiting, Is.False);
    }

    [Test]
    public void The_quests_are_sorted_ready_then_new_then_in_progress()
    {
        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", [],
        [
            new NpcDialogQuest("Recipe", NpcDialogQuestState.InProgress),
            new NpcDialogQuest("Leaves", NpcDialogQuestState.New),
            new NpcDialogQuest("Mushroom", NpcDialogQuestState.Ready),
            new NpcDialogQuest("Herbs", NpcDialogQuestState.New)
        ]), "Nurse - Anne");

        Assert.That(_dialog.Quests.Select(quest => quest.Title),
            Is.EqualTo(new[] { "Mushroom", "Leaves", "Herbs", "Recipe" }));
    }

    [Test]
    public void A_click_on_a_quest_row_asks_for_the_quest_with_its_index_in_the_page_not_in_the_sorted_list()
    {
        ShowAnneWithQuests();

        var step = _dialog.SelectQuest(0);

        var command = (SelectNpcDialogQuestCommand)step.Command!;
        Assert.That(command.NpcId, Is.EqualTo(AnneId));
        Assert.That(command.QuestIndex, Is.EqualTo(2));
        Assert.That(step.IsDialogChanged, Is.True);
        Assert.That(_dialog.IsWaiting, Is.True);
    }

    [Test]
    public void Quests_with_the_same_state_keep_their_page_order_and_index()
    {
        ShowAnneWithQuests();

        Assert.That(((SelectNpcDialogQuestCommand)_dialog.SelectQuest(1).Command!).QuestIndex, Is.EqualTo(1));
        ShowAnneWithQuests();
        Assert.That(((SelectNpcDialogQuestCommand)_dialog.SelectQuest(2).Command!).QuestIndex, Is.EqualTo(3));
        ShowAnneWithQuests();
        Assert.That(((SelectNpcDialogQuestCommand)_dialog.SelectQuest(3).Command!).QuestIndex, Is.EqualTo(0));
    }

    [Test]
    public void A_quest_row_out_of_the_list_or_while_waiting_asks_for_nothing()
    {
        ShowAnneWithQuests();

        Assert.That(_dialog.SelectQuest(4), Is.EqualTo(NpcDialogStep.None));
        _dialog.SelectQuest(0);
        Assert.That(_dialog.SelectQuest(1), Is.EqualTo(NpcDialogStep.None));
    }

    [Test]
    public void The_focus_moves_over_the_quest_rows_first_then_the_option_rows()
    {
        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", ["Buy"],
            [new NpcDialogQuest("Leaves", NpcDialogQuestState.New)]), "Nurse - Anne");

        _dialog.MoveFocus(1);
        var quest = _dialog.FocusedQuestIndex;
        _dialog.MoveFocus(1);

        Assert.That(quest, Is.EqualTo(0));
        Assert.That(_dialog.FocusedQuestIndex, Is.Null);
        Assert.That(_dialog.FocusedOptionIndex, Is.EqualTo(0));
    }

    [Test]
    public void Enter_on_a_focused_quest_row_asks_for_the_quest()
    {
        ShowAnneWithQuests();
        _dialog.MoveFocus(1);

        Assert.That(_dialog.SelectFocusedRow().Command, Is.InstanceOf<SelectNpcDialogQuestCommand>());
    }

    [Test]
    public void A_quest_page_for_the_npc_of_the_dialog_shows_the_quest_and_ends_the_wait()
    {
        ShowAnneWithQuests();
        _dialog.SelectQuest(0);

        var isShown = _dialog.SetQuestPage(QuestPage(AnneId, NpcDialogQuestState.New));

        Assert.That(isShown, Is.True);
        Assert.That(_dialog.QuestPage!.Title, Is.EqualTo("Leaves"));
        Assert.That(_dialog.QuestPage.State, Is.EqualTo(NpcDialogQuestState.New));
        Assert.That(_dialog.IsWaiting, Is.False);
    }

    [Test]
    public void A_quest_page_for_another_npc_or_a_closed_dialog_shows_nothing()
    {
        Assert.That(_dialog.SetQuestPage(QuestPage(AnneId, NpcDialogQuestState.New)), Is.False);

        ShowAnneWithQuests();

        Assert.That(_dialog.SetQuestPage(QuestPage(MaryId, NpcDialogQuestState.New)), Is.False);
        Assert.That(_dialog.QuestPage, Is.Null);
    }

    [Test]
    public void AcceptQuest_on_a_new_quest_sends_the_accept_and_waits()
    {
        ShowQuestPage(NpcDialogQuestState.New);

        var step = _dialog.AcceptQuest();

        Assert.That(((AcceptQuestCommand)step.Command!).NpcId, Is.EqualTo(AnneId));
        Assert.That(step.IsDialogChanged, Is.True);
        Assert.That(_dialog.IsWaiting, Is.True);
        Assert.That(_dialog.CanAccept, Is.False);
    }

    [TestCase(NpcDialogQuestState.Ready)]
    [TestCase(NpcDialogQuestState.InProgress)]
    public void AcceptQuest_on_a_quest_that_is_not_new_sends_nothing(NpcDialogQuestState state)
    {
        ShowQuestPage(state);

        Assert.That(_dialog.CanAccept, Is.False);
        Assert.That(_dialog.AcceptQuest(), Is.EqualTo(NpcDialogStep.None));
    }

    [Test]
    public void CompleteQuest_on_a_ready_quest_with_all_rewards_sends_the_complete_with_reward_0()
    {
        ShowQuestPage(NpcDialogQuestState.Ready, QuestRewardMode.All);

        var step = _dialog.CompleteQuest();

        var command = (CompleteQuestCommand)step.Command!;
        Assert.That(command.NpcId, Is.EqualTo(AnneId));
        Assert.That(command.RewardIndex, Is.EqualTo(0));
        Assert.That(_dialog.IsWaiting, Is.True);
    }

    [Test]
    public void CompleteQuest_on_a_quest_in_progress_is_disabled()
    {
        ShowQuestPage(NpcDialogQuestState.InProgress, QuestRewardMode.All);

        Assert.That(_dialog.CanComplete, Is.False);
        Assert.That(_dialog.CompleteQuest(), Is.EqualTo(NpcDialogStep.None));
    }

    [Test]
    public void In_the_select_one_mode_complete_stays_disabled_until_a_reward_is_selected()
    {
        ShowQuestPage(NpcDialogQuestState.Ready, QuestRewardMode.SelectOne);

        var canCompleteFirst = _dialog.CanComplete;
        var isSelected = _dialog.SelectReward(1);

        Assert.That(canCompleteFirst, Is.False);
        Assert.That(isSelected, Is.True);
        Assert.That(_dialog.SelectedRewardIndex, Is.EqualTo(1));
        Assert.That(((CompleteQuestCommand)_dialog.CompleteQuest().Command!).RewardIndex, Is.EqualTo(1));
    }

    [Test]
    public void In_the_select_one_mode_with_no_rewards_complete_is_enabled()
    {
        ShowAnneWithQuests();
        _dialog.SelectQuest(0);
        _dialog.SetQuestPage(new QuestPageShownEvent(AnneId, NpcDialogQuestState.Ready, "Leaves",
            new QuestDetails([], QuestRewardMode.SelectOne, [], "Thanks.")));

        Assert.That(_dialog.CanSelectRewards, Is.False);
        Assert.That(_dialog.CanComplete, Is.True);
    }

    [TestCase(NpcDialogQuestState.New, QuestRewardMode.SelectOne)]
    [TestCase(NpcDialogQuestState.InProgress, QuestRewardMode.SelectOne)]
    [TestCase(NpcDialogQuestState.Ready, QuestRewardMode.All)]
    public void Rewards_are_selectable_only_on_a_ready_page_in_the_select_one_mode(NpcDialogQuestState state,
        QuestRewardMode mode)
    {
        ShowQuestPage(state, mode);

        Assert.That(_dialog.CanSelectRewards, Is.False);
        Assert.That(_dialog.SelectReward(0), Is.False);
        Assert.That(_dialog.SelectedRewardIndex, Is.Null);
    }

    [Test]
    public void A_reward_out_of_the_list_is_not_selected()
    {
        ShowQuestPage(NpcDialogQuestState.Ready, QuestRewardMode.SelectOne);

        Assert.That(_dialog.SelectReward(2), Is.False);
        Assert.That(_dialog.SelectReward(-1), Is.False);
    }

    [Test]
    public void Enter_on_a_quest_page_accepts_a_new_quest_and_completes_a_ready_quest()
    {
        ShowQuestPage(NpcDialogQuestState.New);
        var accept = _dialog.ConfirmQuestPage();
        ShowQuestPage(NpcDialogQuestState.Ready, QuestRewardMode.All);
        var complete = _dialog.ConfirmQuestPage();

        Assert.That(accept.Command, Is.InstanceOf<AcceptQuestCommand>());
        Assert.That(complete.Command, Is.InstanceOf<CompleteQuestCommand>());
    }

    [Test]
    public void Back_shows_the_function_page_again_with_the_focus_on_the_quest_row_and_sends_nothing()
    {
        ShowAnneWithQuests();
        _dialog.SelectQuest(2);
        _dialog.SetQuestPage(QuestPage(AnneId, NpcDialogQuestState.New));

        var isBack = _dialog.Back();

        Assert.That(isBack, Is.True);
        Assert.That(_dialog.QuestPage, Is.Null);
        Assert.That(_dialog.Text, Is.EqualTo("Hello"));
        Assert.That(_dialog.Quests, Has.Count.EqualTo(4));
        Assert.That(_dialog.FocusedQuestIndex, Is.EqualTo(2));
    }

    [Test]
    public void Back_while_the_accept_waits_does_nothing()
    {
        ShowQuestPage(NpcDialogQuestState.New);
        _dialog.AcceptQuest();

        Assert.That(_dialog.Back(), Is.False);
        Assert.That(_dialog.QuestPage, Is.Not.Null);
    }

    [Test]
    public void An_accept_with_no_answer_closes_the_dialog_after_3_seconds()
    {
        ShowQuestPage(NpcDialogQuestState.New);
        _dialog.AcceptQuest();

        Assert.That(_dialog.CloseByTimeout(TimeSpan.FromSeconds(3)), Is.True);
        Assert.That(_dialog.IsOpen, Is.False);
    }

    [TestCase(NpcDialogQuestState.New)]
    [TestCase(NpcDialogQuestState.Ready)]
    public void Accept_and_complete_also_ask_for_the_first_page_of_the_npc_again(NpcDialogQuestState state)
    {
        ShowQuestPage(state, QuestRewardMode.All);

        var step = _dialog.ConfirmQuestPage();

        Assert.That(step.PageRequest!.NpcId, Is.EqualTo(AnneId));
    }

    [Test]
    public void A_server_notice_while_the_accept_waits_keeps_the_wait_for_the_first_page()
    {
        ShowQuestPage(NpcDialogQuestState.New);
        _dialog.AcceptQuest();

        var isChanged = _dialog.StopWaiting();

        Assert.That(isChanged, Is.False);
        Assert.That(_dialog.IsWaiting, Is.True);
    }

    [Test]
    public void A_server_notice_while_an_option_waits_ends_the_wait()
    {
        ShowAnneWithOptions();
        _dialog.SelectOption(0);

        var isChanged = _dialog.StopWaiting();

        Assert.That(isChanged, Is.True);
        Assert.That(_dialog.IsWaiting, Is.False);
    }

    [Test]
    public void A_server_notice_with_no_wait_changes_nothing()
    {
        ShowQuestPage(NpcDialogQuestState.New);

        Assert.That(_dialog.StopWaiting(), Is.False);
    }

    [Test]
    public void The_first_page_after_an_accept_ends_the_quest_action()
    {
        ShowQuestPage(NpcDialogQuestState.New);
        _dialog.AcceptQuest();
        ShowAnneWithOptions();
        _dialog.SelectOption(0);

        Assert.That(_dialog.StopWaiting(), Is.True);
    }

    [Test]
    public void A_function_page_replaces_the_quest_page()
    {
        ShowQuestPage(NpcDialogQuestState.Ready, QuestRewardMode.SelectOne);
        _dialog.SelectReward(0);

        ShowAnneWithQuests();

        Assert.That(_dialog.QuestPage, Is.Null);
        Assert.That(_dialog.SelectedRewardIndex, Is.Null);
    }

    [Test]
    public void The_quest_text_loses_the_name_prefix_and_gives_its_markup_parts()
    {
        ShowQuestPage(NpcDialogQuestState.New);

        Assert.That(string.Concat(_dialog.QuestPage!.TextParts.Select(part => part.Text)),
            Is.EqualTo("Bring me leaves."));
    }

    [Test]
    public void A_coordinate_link_in_the_quest_text_gives_a_walk_target()
    {
        ShowAnneWithQuests();
        _dialog.SelectQuest(0);
        _dialog.SetQuestPage(new QuestPageShownEvent(AnneId, NpcDialogQuestState.New, "Leaves",
            new QuestDetails([], QuestRewardMode.All, [], "Anne: Go to <jthe shore(2240, 2880)>.")));

        var linkIndex = _dialog.QuestPage!.TextParts.ToList().FindIndex(part => part.Kind == MarkupPartKind.Link);
        var step = _dialog.FollowLink(linkIndex, Ascaron, FindAreaIdAt, Places);

        Assert.That(step.WalkTarget, Is.EqualTo(new Vector2(2240f, 2880f)));
    }

    [Test]
    public void The_focus_does_not_move_on_a_quest_page()
    {
        ShowQuestPage(NpcDialogQuestState.New);

        _dialog.MoveFocus(1);

        Assert.That(_dialog.FocusedQuestIndex, Is.Null);
        Assert.That(_dialog.FocusedOptionIndex, Is.Null);
    }

    [Test]
    public void An_option_that_starts_with_at_and_contains_http_shows_the_text_before_http_as_a_link()
    {
        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", ["@Visit the forum http://top.example/forum"]),
            "Nurse - Anne");

        Assert.That(_dialog.Options[0].Text, Is.EqualTo("Visit the forum"));
        Assert.That(_dialog.Options[0].Address, Is.EqualTo("http://top.example/forum"));
    }

    [Test]
    public void An_option_that_starts_with_at_and_has_no_http_is_a_plain_option_with_no_at()
    {
        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", ["@Trade"]), "Nurse - Anne");

        Assert.That(_dialog.Options[0].Text, Is.EqualTo("Trade"));
        Assert.That(_dialog.Options[0].Address, Is.Null);
    }

    [Test]
    public void An_option_with_http_and_no_at_is_a_plain_option()
    {
        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", ["See http://top.example"]), "Nurse - Anne");

        Assert.That(_dialog.Options[0].Text, Is.EqualTo("See http://top.example"));
        Assert.That(_dialog.Options[0].Address, Is.Null);
    }

    [Test]
    public void A_link_option_asks_to_confirm_its_address_and_sends_nothing()
    {
        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", ["Buy", "@Forum http://top.example"]), "Nurse - Anne");

        var step = _dialog.SelectOption(1);

        Assert.That(step.Command, Is.Null);
        Assert.That(step.AddressToConfirm, Is.EqualTo("http://top.example"));
        Assert.That(_dialog.IsWaiting, Is.False);
    }

    [Test]
    public void A_link_option_with_an_address_that_is_not_a_web_address_does_nothing()
    {
        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", ["@Forum httpx://top.example"]), "Nurse - Anne");

        Assert.That(_dialog.SelectOption(0), Is.EqualTo(NpcDialogStep.None));
    }

    [Test]
    public void The_text_parts_come_from_the_markup_of_the_text_without_the_name_prefix()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: See <bSenna>.<n>"), "Nurse - Anne");

        Assert.That(_dialog.TextParts, Is.EqualTo(new[]
        {
            new MarkupPart(MarkupPartKind.Plain, "See "),
            new MarkupPart(MarkupPartKind.Npc, "Senna"),
            new MarkupPart(MarkupPartKind.Plain, "."),
            new MarkupPart(MarkupPartKind.NewLine)
        }));
    }

    [Test]
    public void A_click_on_a_coordinate_link_gives_a_walk_target_at_its_point()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: See <bSenna> at <j(2223, 2785)>."), "Nurse - Anne");

        var step = _dialog.FollowLink(3, Ascaron, FindAreaIdAt, Places);

        Assert.That(step.WalkTarget, Is.EqualTo(new Vector2(2223f, 2785f)));
        Assert.That(step.Command, Is.Null);
    }

    [Test]
    public void A_click_on_a_link_of_a_text_objective_on_a_quest_page_gives_a_walk_target_at_its_point()
    {
        ShowAnneWithQuests();
        _dialog.SelectQuest(0);
        _dialog.SetQuestPage(new QuestPageShownEvent(AnneId, NpcDialogQuestState.InProgress, "Leaves",
            new QuestDetails([
                new QuestObjective(QuestObjectiveKind.Item, 4405, 10, 3, string.Empty),
                new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Talk <bMomo> at <j(1209, 3196)>."),
                new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Go to <jMagical Ocean(1350, 550)>.")
            ], QuestRewardMode.All, [], "Anne: Thanks.")));

        Assert.That(_dialog.FollowObjectiveLink(1, 3, Ascaron, FindAreaIdAt, Places).WalkTarget,
            Is.EqualTo(new Vector2(1209f, 3196f)));
        Assert.That(_dialog.FollowObjectiveLink(2, 1, Ascaron, FindAreaIdAt, Places),
            Is.EqualTo(new NpcDialogStep(IsTargetOnOtherMap: true)));
        Assert.That(_dialog.FollowObjectiveLink(1, 1, Ascaron, FindAreaIdAt, Places), Is.EqualTo(NpcDialogStep.None));
        Assert.That(_dialog.FollowObjectiveLink(0, 0, Ascaron, FindAreaIdAt, Places), Is.EqualTo(NpcDialogStep.None));
        Assert.That(_dialog.FollowObjectiveLink(3, 0, Ascaron, FindAreaIdAt, Places), Is.EqualTo(NpcDialogStep.None));
    }

    [Test]
    public void A_click_on_an_objective_link_with_no_quest_page_does_nothing()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Go to <j(2223, 2785)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowObjectiveLink(0, 0, Ascaron, FindAreaIdAt, Places), Is.EqualTo(NpcDialogStep.None));
    }

    [Test]
    public void A_click_on_a_part_that_is_not_a_link_does_nothing()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: See <bSenna> at <j(2223, 2785)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places), Is.EqualTo(NpcDialogStep.None));
        Assert.That(_dialog.FollowLink(9, Ascaron, FindAreaIdAt, Places), Is.EqualTo(NpcDialogStep.None));
    }

    [Test]
    public void A_click_on_a_link_of_a_closed_dialog_does_nothing()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Go to <j(2223, 2785)>."), "Nurse - Anne");
        _dialog.Close();

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places), Is.EqualTo(NpcDialogStep.None));
    }

    [Test]
    public void A_link_whose_place_is_the_current_map_gives_a_walk_target()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Go to <jAscaron(1497, 1707)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places).WalkTarget, Is.EqualTo(new Vector2(1497f, 1707f)));
    }

    [Test]
    public void A_link_whose_place_is_another_map_gives_a_target_on_another_map()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Go to <jMagical Ocean(1350, 550)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places),
            Is.EqualTo(new NpcDialogStep(IsTargetOnOtherMap: true)));
    }

    [Test]
    public void A_link_whose_place_is_an_npc_on_another_map_gives_a_target_on_another_map()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: See <jGranny Dong(795,363)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places),
            Is.EqualTo(new NpcDialogStep(IsTargetOnOtherMap: true)));
    }

    [Test]
    public void A_link_whose_place_is_an_npc_on_the_current_map_gives_a_walk_target()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: See <jSenna(2223, 2785)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places).WalkTarget, Is.EqualTo(new Vector2(2223f, 2785f)));
    }

    [Test]
    public void A_link_whose_place_is_not_known_gives_a_walk_target_on_the_current_map()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Go to <jDream Island(296,494)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places).WalkTarget, Is.EqualTo(new Vector2(296f, 494f)));
    }

    [Test]
    public void A_link_whose_place_is_the_area_at_its_point_gives_a_walk_target()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Go to <jArgent City(2231, 2778)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places).WalkTarget, Is.EqualTo(ArgentCityPoint));
    }

    [Test]
    public void A_link_whose_place_is_an_area_that_is_not_at_its_point_gives_a_target_on_another_map()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Go to <jShaitan City(862, 3500)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places),
            Is.EqualTo(new NpcDialogStep(IsTargetOnOtherMap: true)));
    }

    [Test]
    public void A_link_with_coordinates_out_of_the_map_does_nothing()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Go to <j(4097, 10)>."), "Nurse - Anne");

        Assert.That(_dialog.FollowLink(1, Ascaron, FindAreaIdAt, Places), Is.EqualTo(NpcDialogStep.None));
    }

    private static int FindAreaIdAt(Vector2 point)
    {
        return point == ArgentCityPoint ? ArgentCityArea : NoArea;
    }

    private static NpcDialogPageShownEvent Page(uint npcId, byte pageId, string text, string[]? options = null,
        NpcDialogQuest[]? quests = null)
    {
        return new NpcDialogPageShownEvent(npcId, pageId, text, options ?? [], quests ?? []);
    }

    private static QuestPageShownEvent QuestPage(uint npcId, NpcDialogQuestState state,
        QuestRewardMode mode = QuestRewardMode.SelectOne)
    {
        return new QuestPageShownEvent(npcId, state, "Leaves",
            new QuestDetails([new QuestObjective(QuestObjectiveKind.Item, 4405, 10, 0, string.Empty)], mode,
                [new QuestReward(QuestRewardKind.Item, 1847, 2), new QuestReward(QuestRewardKind.Money, 300, 0)],
                "Anne: Bring me leaves."));
    }

    private void ShowAnneWithQuests()
    {
        _dialog.SetPage(Page(AnneId, 1, "Anne: Hello", ["Buy"],
        [
            new NpcDialogQuest("Recipe", NpcDialogQuestState.InProgress),
            new NpcDialogQuest("Herbs", NpcDialogQuestState.New),
            new NpcDialogQuest("Mushroom", NpcDialogQuestState.Ready),
            new NpcDialogQuest("Leaves", NpcDialogQuestState.New)
        ]), "Nurse - Anne");
    }

    private void ShowQuestPage(NpcDialogQuestState state, QuestRewardMode mode = QuestRewardMode.SelectOne)
    {
        ShowAnneWithQuests();
        _dialog.SelectQuest(0);
        _dialog.SetQuestPage(QuestPage(AnneId, state, mode));
    }

    private void ShowAnneWithOptions()
    {
        _dialog.SetPage(Page(AnneId, 3, "Anne: Hello", ["Buy medicine", "Regarding Argent City"]), "Nurse - Anne");
    }

    private void ShowAnne()
    {
        _dialog.SetPage(Page(AnneId, 0, "Anne: Hello"), "Nurse - Anne");
    }
}
