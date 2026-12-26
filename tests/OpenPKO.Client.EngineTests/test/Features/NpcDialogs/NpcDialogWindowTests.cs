using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.NpcDialogs;

[TestSuite]
[RequireGodotRuntime]
public class NpcDialogWindowTests
{
    private const string ScenePath = "res://Features/NpcDialogs/NpcDialogWindow.tscn";

    private const float MaximumBodyHeight = 640f;

    private const int ShriveledLeaf = 4405;

    private const int ElixirOfValor = 1847;

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = ShriveledLeaf, Name = "Shriveled Leaf" },
        new ItemEntry { Id = ElixirOfValor, Name = "Elixir of Valor" }
    ]);

    private static readonly CharacterTable Characters = new([]);

    [TestCase]
    public void An_open_dialog_shows_the_name_as_the_title_the_role_as_the_note_and_the_text()
    {
        var window = AddWindow();

        window.ShowDialog(OpenDialog("Nurse - Anne", "Anne: Hello"));

        AssertThat(window.Visible).IsTrue();
        AssertThat(window.Title).IsEqual("Anne");
        AssertThat(window.Note).IsEqual("Nurse");
        AssertThat(window.NoteLabel.Visible).IsTrue();
        AssertThat(window.QuestText.GetParsedText()).IsEqual("Hello");
    }

    [TestCase]
    public void A_dialog_of_an_npc_with_no_role_has_no_note()
    {
        var window = AddWindow();

        window.ShowDialog(OpenDialog("Anne", "Hello"));

        AssertThat(window.NoteLabel.Visible).IsFalse();
    }

    [TestCase]
    public void A_closed_dialog_hides_the_window()
    {
        var window = AddWindow();
        var dialog = OpenDialog("Anne", "Hello");
        window.ShowDialog(dialog);

        dialog.Close();
        window.ShowDialog(dialog);

        AssertThat(window.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_long_text_scrolls_in_a_body_640_pixels_high()
    {
        var window = AddWindow();

        window.ShowDialog(OpenDialog("Anne", string.Join(" ", Enumerable.Repeat("Ahoy, sailor!", 400))));
        await ISceneRunner.SyncProcessFrame;
        await ISceneRunner.SyncProcessFrame;

        AssertThat(window.Scroll.Size.Y).IsEqual(MaximumBodyHeight);
        AssertThat(window.Content.Size.Y).IsGreater(MaximumBodyHeight);
    }

    [TestCase]
    public async Task A_short_text_shows_in_full_with_no_scroll()
    {
        var window = AddWindow();

        window.ShowDialog(OpenDialog("Anne", "Hello"));
        await ISceneRunner.SyncProcessFrame;
        await ISceneRunner.SyncProcessFrame;

        AssertThat(window.Scroll.Size.Y).IsEqual(window.Content.Size.Y);
        AssertThat(window.Scroll.Size.Y).IsLess(MaximumBodyHeight);
    }

    [TestCase]
    public void The_options_show_as_choice_rows_under_the_text()
    {
        var window = AddWindow();

        window.ShowDialog(OpenDialog("Anne", "Hello", ["Buy medicine", "@Forum http://top.example"]));

        AssertThat(window.OptionSection.Visible).IsTrue();
        AssertThat(OptionRows(window).Select(row => row.Text).ToArray())
            .IsEqual(new[] { "Buy medicine", "Forum" });
    }

    [TestCase]
    public void A_page_with_no_options_hides_the_option_section()
    {
        var window = AddWindow();

        window.ShowDialog(OpenDialog("Anne", "Hello"));

        AssertThat(window.OptionSection.Visible).IsFalse();
    }

    [TestCase]
    public void A_click_on_a_choice_row_reports_its_index()
    {
        var window = AddWindow();
        var selected = new List<int>();
        window.OptionSelected += selected.Add;
        window.ShowDialog(OpenDialog("Anne", "Hello", ["Buy medicine", "Regarding Argent City"]));

        OptionRows(window)[1].EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(selected).ContainsExactly(1);
    }

    [TestCase]
    public void The_text_shows_its_markup_and_a_click_on_a_link_reports_the_index_of_its_part()
    {
        var window = AddWindow();
        var clicked = new List<int>();
        window.LinkClicked += clicked.Add;
        window.ShowDialog(OpenDialog("Anne", "Anne: See <bSenna> at <j(2223, 2785)>.<n>Bye"));

        window.QuestText.EmitSignal(RichTextLabel.SignalName.MetaClicked, "3");

        AssertThat(window.QuestText.GetParsedText()).IsEqual("See Senna at (2223, 2785).\nBye");
        AssertThat(clicked).ContainsExactly(3);
    }

    [TestCase]
    public void The_next_page_replaces_the_choice_rows()
    {
        var window = AddWindow();
        var dialog = OpenDialog("Anne", "Hello", ["Buy medicine", "Regarding Argent City"]);
        window.ShowDialog(dialog);

        dialog.SetPage(Page("Anne: Pick one", ["Potion"], []), "Anne");
        window.ShowDialog(dialog);

        AssertThat(OptionRows(window).Select(row => row.Text).ToArray()).IsEqual(new[] { "Potion" });
    }

    [TestCase]
    public void A_waiting_dialog_disables_the_choice_rows()
    {
        var window = AddWindow();
        var dialog = OpenDialog("Anne", "Hello", ["Buy medicine", "Regarding Argent City"]);

        dialog.SelectOption(0);
        window.ShowDialog(dialog);

        AssertThat(OptionRows(window).All(row => row.Disabled)).IsTrue();
    }

    [TestCase]
    public void The_focused_option_shows_the_focus_ring_on_its_row()
    {
        var window = AddWindow();
        var dialog = OpenDialog("Anne", "Hello", ["Buy medicine", "Regarding Argent City"]);

        dialog.MoveFocus(-1);
        window.ShowDialog(dialog);

        AssertThat(OptionRows(window).Select(row => row.IsFocused).ToArray()).IsEqual(new[] { false, true });
    }

    [TestCase]
    public void Up_and_down_ask_to_move_the_focus_and_enter_asks_to_select_the_focused_option()
    {
        var window = AddWindow();
        var steps = new List<int>();
        var selections = 0;
        window.FocusMoveRequested += steps.Add;
        window.FocusedRowSelectRequested += () => selections++;
        var dialog = OpenDialog("Anne", "Hello", ["Buy medicine", "Regarding Argent City"]);
        dialog.MoveFocus(1);
        window.ShowDialog(dialog);

        window._UnhandledInput(new InputEventAction { Action = "ui_down", Pressed = true });
        window._UnhandledInput(new InputEventAction { Action = "ui_up", Pressed = true });
        window._UnhandledInput(new InputEventAction { Action = "ui_accept", Pressed = true });

        AssertThat(steps).ContainsExactly(1, -1);
        AssertThat(selections).IsEqual(1);
    }

    [TestCase]
    public void The_quests_show_as_quest_rows_under_a_quests_header_ready_first()
    {
        var window = AddWindow();
        var dialog = new NpcDialog();
        dialog.SetPage(Page("Anne: Hello", ["Buy medicine"],
        [
            new NpcDialogQuest("Leaves Collection", NpcDialogQuestState.New),
            new NpcDialogQuest("Mushroom Mushroom", NpcDialogQuestState.Ready)
        ]), "Anne");

        window.ShowDialog(dialog);

        var rows = window.QuestRows.GetChildren().Cast<QuestRow>().ToList();
        AssertThat(window.QuestSection.Visible).IsTrue();
        AssertThat(rows.Select(row => row.TitleLabel.Text).ToArray())
            .IsEqual(new[] { "Mushroom Mushroom", "Leaves Collection" });
        AssertThat(rows.Select(row => row.StatusLabel.Text).ToArray()).IsEqual(new[] { "Ready", "New" });
        AssertThat(rows.Any(row => row.Disabled)).IsFalse();
    }

    [TestCase]
    public void A_page_with_no_quests_hides_the_quest_section()
    {
        var window = AddWindow();

        window.ShowDialog(OpenDialog("Anne", "Hello", ["Buy medicine"]));

        AssertThat(window.QuestSection.Visible).IsFalse();
    }

    [TestCase]
    public void A_web_address_asks_for_a_confirmation_that_shows_the_address()
    {
        var window = AddWindow();
        window.ShowDialog(OpenDialog("Anne", "Hello", ["@Forum http://top.example"]));

        window.ConfirmAddress("http://top.example");

        AssertThat(window.ConfirmPopup.Visible).IsTrue();
        AssertThat(window.ConfirmPopup.MessageLabel.Text).Contains("http://top.example");
    }

    [TestCase]
    public void A_closed_dialog_closes_the_web_address_confirmation()
    {
        var window = AddWindow();
        var dialog = OpenDialog("Anne", "Hello", ["@Forum http://top.example"]);
        window.ShowDialog(dialog);
        window.ConfirmAddress("http://top.example");

        dialog.Close();
        window.ShowDialog(dialog);

        AssertThat(window.ConfirmPopup.Visible).IsFalse();
    }

    [TestCase]
    public void A_click_on_a_quest_row_reports_its_index()
    {
        var window = AddWindow();
        var selected = new List<int>();
        window.QuestSelected += selected.Add;
        window.ShowDialog(DialogWithQuests());

        QuestRows(window)[1].EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(selected).ContainsExactly(1);
    }

    [TestCase]
    public void The_focused_quest_row_shows_the_focus_ring()
    {
        var window = AddWindow();
        var dialog = DialogWithQuests();

        dialog.MoveFocus(1);
        window.ShowDialog(dialog);

        AssertThat(QuestRows(window).Select(row => row.IsFocused).ToArray()).IsEqual(new[] { true, false });
    }

    [TestCase]
    public void A_talk_page_has_no_footer()
    {
        var window = AddWindow();

        window.ShowDialog(DialogWithQuests());

        AssertThat(window.Footer.Visible).IsFalse();
        AssertThat(window.QuestPage.Visible).IsFalse();
    }

    [TestCase]
    public void A_new_quest_page_shows_the_quest_with_the_needed_counts_and_an_enabled_accept()
    {
        var window = AddWindow();

        window.ShowDialog(QuestPageDialog(NpcDialogQuestState.New));

        AssertThat(window.QuestPage.Visible).IsTrue();
        AssertThat(window.TextSection.Visible).IsFalse();
        AssertThat(window.QuestSection.Visible).IsFalse();
        AssertThat(window.OptionSection.Visible).IsFalse();
        AssertThat(window.Footer.Visible).IsTrue();
        AssertThat(window.QuestDetails.StateLabel.Text).IsEqual("New quest");
        AssertThat(window.QuestDetails.TitleLabel.Text).IsEqual("Leaves Collection");
        AssertThat(window.QuestDetails.QuestText.GetParsedText()).IsEqual("Bring me 10 leaves.");
        AssertThat(ObjectiveTexts(window)).IsEqual(new[] { "Collect Shriveled Leaf", "×10" });
        AssertThat(window.PrimaryButton.Text).IsEqual("Accept");
        AssertThat(window.PrimaryButton.Disabled).IsFalse();
        AssertThat(window.BackButton.Disabled).IsFalse();
    }

    [TestCase]
    public void A_quest_page_in_progress_shows_the_progress_and_a_disabled_complete()
    {
        var window = AddWindow();

        window.ShowDialog(QuestPageDialog(NpcDialogQuestState.InProgress));

        AssertThat(window.QuestDetails.StateLabel.Text).IsEqual("In progress");
        AssertThat(ObjectiveTexts(window)).IsEqual(new[] { "Collect Shriveled Leaf", "3/10" });
        AssertThat(window.PrimaryButton.Text).IsEqual("Complete");
        AssertThat(window.PrimaryButton.Disabled).IsTrue();
    }

    [TestCase]
    public async Task A_quest_page_opens_with_no_focused_button()
    {
        var window = AddWindow();

        window.ShowDialog(QuestPageDialog(NpcDialogQuestState.New));
        await ISceneRunner.SyncProcessFrame;
        await ISceneRunner.SyncProcessFrame;

        AssertThat(window.PrimaryButton.Disabled).IsFalse();
        AssertThat(window.PrimaryButton.HasFocus()).IsFalse();
        AssertThat(window.BackButton.HasFocus()).IsFalse();
    }

    [TestCase]
    public void A_ready_quest_page_enables_complete_once_a_reward_is_selected()
    {
        var window = AddWindow();
        var dialog = QuestPageDialog(NpcDialogQuestState.Ready);
        window.ShowDialog(dialog);
        var isDisabledFirst = window.PrimaryButton.Disabled;

        dialog.SelectReward(1);
        window.ShowDialog(dialog);

        AssertThat(window.QuestDetails.StateLabel.Text).IsEqual("Ready to turn in");
        AssertThat(isDisabledFirst).IsTrue();
        AssertThat(window.PrimaryButton.Text).IsEqual("Complete");
        AssertThat(window.PrimaryButton.Disabled).IsFalse();
        AssertThat(RewardRows(window).Select(row => row.ButtonPressed).ToArray()).IsEqual(new[] { false, true });
    }

    [TestCase]
    public void The_rewards_show_the_item_name_and_count_and_the_gold_amount()
    {
        var window = AddWindow();

        window.ShowDialog(QuestPageDialog(NpcDialogQuestState.Ready));

        var rows = RewardRows(window);
        AssertThat(window.QuestDetails.RewardSection.Visible).IsTrue();
        AssertThat(rows[0].NameLabel.Text).IsEqual("Elixir of Valor");
        AssertThat(rows[0].AmountLabel.Text).IsEqual("×2");
        AssertThat(rows[1].GoldIcon.Visible).IsTrue();
        AssertThat(rows[1].AmountLabel.Text).IsEqual("1,500");
    }

    [TestCase]
    public void The_trade_tax_and_fairy_experience_rewards_show_the_range_of_the_random_part()
    {
        var window = AddWindow();

        window.ShowDialog(QuestPageDialog(NpcDialogQuestState.Ready,
        [
            new QuestReward(QuestRewardKind.TradeTax, 30, 20), new QuestReward(QuestRewardKind.FairyExperience, 1000, 501),
            new QuestReward(QuestRewardKind.TradeTax, 3, 1), new QuestReward(QuestRewardKind.FairyExperience, 40, 0),
            new QuestReward(QuestRewardKind.Fame, 5, 9)
        ]));

        var rows = RewardRows(window);
        AssertThat(rows.Select(row => row.NameLabel.Text).ToArray()).IsEqual(new[]
        {
            "Trade tax", "Fairy experience", "Trade tax", "Fairy experience", "Fame"
        });
        AssertThat(rows.Select(row => row.AmountLabel.Text).ToArray())
            .IsEqual(new[] { "30–49", "1,000–1,500", "3", "40", "5" });
    }

    [TestCase]
    public void A_click_on_a_link_of_a_text_objective_reports_the_objective_and_the_part()
    {
        var window = AddWindow();
        var clicked = new List<string>();
        var dialog = DialogWithQuests();
        dialog.SelectQuest(0);
        dialog.SetQuestPage(new QuestPageShownEvent(42, NpcDialogQuestState.InProgress, "Leaves Collection",
            new QuestDetails([
                new QuestObjective(QuestObjectiveKind.Item, ShriveledLeaf, 10, 3, string.Empty),
                new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Talk <bMomo> at <j(1209, 3196)>.")
            ], QuestRewardMode.All, [], "Anne: Bring me 10 leaves.")));
        window.ObjectiveLinkClicked += (objectiveIndex, partIndex) => clicked.Add($"{objectiveIndex}:{partIndex}");
        window.ShowDialog(dialog);

        var objectiveText = window.QuestDetails.Objectives.GetChild<QuestText>(1);
        objectiveText.EmitSignal(RichTextLabel.SignalName.MetaClicked, "3");

        AssertThat(objectiveText.GetParsedText()).IsEqual("Talk Momo at (1209, 3196).");
        AssertThat(clicked).ContainsExactly("1:3");
    }

    [TestCase]
    public void A_quest_page_with_no_objectives_hides_the_objective_section()
    {
        var window = AddWindow();
        var dialog = DialogWithQuests();
        dialog.SelectQuest(0);
        dialog.SetQuestPage(new QuestPageShownEvent(42, NpcDialogQuestState.Ready, "Leaves Collection",
            new QuestDetails([], QuestRewardMode.All, [], "Anne: Thank you.")));

        window.ShowDialog(dialog);

        AssertThat(window.QuestDetails.ObjectiveSection.Visible).IsFalse();
        AssertThat(window.QuestDetails.Objectives.GetChildCount()).IsEqual(0);
    }

    [TestCase]
    public void A_click_on_a_reward_reports_its_index_and_the_buttons_report_back_and_confirm()
    {
        var window = AddWindow();
        var rewards = new List<int>();
        var backs = 0;
        var confirmations = 0;
        window.RewardSelected += rewards.Add;
        window.BackRequested += () => backs++;
        window.QuestPageConfirmed += () => confirmations++;
        window.ShowDialog(QuestPageDialog(NpcDialogQuestState.Ready));

        RewardRows(window)[1].EmitSignal(BaseButton.SignalName.Pressed);
        window.BackButton.EmitSignal(BaseButton.SignalName.Pressed);
        window.PrimaryButton.EmitSignal(BaseButton.SignalName.Pressed);
        window._UnhandledInput(new InputEventAction { Action = "ui_accept", Pressed = true });

        AssertThat(rewards).ContainsExactly(1);
        AssertThat(backs).IsEqual(1);
        AssertThat(confirmations).IsEqual(2);
    }

    [TestCase]
    public void Back_shows_the_talk_page_again()
    {
        var window = AddWindow();
        var dialog = QuestPageDialog(NpcDialogQuestState.New);
        window.ShowDialog(dialog);

        dialog.Back();
        window.ShowDialog(dialog);

        AssertThat(window.QuestPage.Visible).IsFalse();
        AssertThat(window.TextSection.Visible).IsTrue();
        AssertThat(window.QuestSection.Visible).IsTrue();
        AssertThat(window.Footer.Visible).IsFalse();
    }

    private static NpcDialog DialogWithQuests()
    {
        var dialog = new NpcDialog();

        dialog.SetPage(Page("Anne: Hello", ["Buy medicine"],
        [
            new NpcDialogQuest("Leaves Collection", NpcDialogQuestState.New),
            new NpcDialogQuest("Mushroom Mushroom", NpcDialogQuestState.New)
        ]), "Anne");

        return dialog;
    }

    private static NpcDialog QuestPageDialog(NpcDialogQuestState state, QuestReward[]? rewards = null)
    {
        var dialog = DialogWithQuests();

        dialog.SelectQuest(0);
        dialog.SetQuestPage(new QuestPageShownEvent(42, state, "Leaves Collection", new QuestDetails(
            [new QuestObjective(QuestObjectiveKind.Item, ShriveledLeaf, 10, 3, string.Empty)],
            QuestRewardMode.SelectOne,
            rewards ??
            [new QuestReward(QuestRewardKind.Item, ElixirOfValor, 2), new QuestReward(QuestRewardKind.Money, 1500, 0)],
            "Anne: Bring me 10 leaves.")));

        return dialog;
    }

    private static string[] ObjectiveTexts(NpcDialogWindow window)
    {
        return window.QuestDetails.Objectives.GetChildren()
            .SelectMany(row => row.GetChildren().OfType<Label>())
            .Select(label => label.Text)
            .ToArray();
    }

    private static List<QuestRow> QuestRows(NpcDialogWindow window)
    {
        return window.QuestRows.GetChildren().Cast<QuestRow>().ToList();
    }

    private static List<RewardRow> RewardRows(NpcDialogWindow window)
    {
        return window.QuestDetails.Rewards.GetChildren().Cast<RewardRow>().ToList();
    }

    private static NpcDialog OpenDialog(string npcName, string text, string[]? options = null)
    {
        var dialog = new NpcDialog();

        dialog.SetPage(Page(text, options ?? [], []), npcName);

        return dialog;
    }

    private static NpcDialogPageShownEvent Page(string text, string[] options, NpcDialogQuest[] quests)
    {
        return new NpcDialogPageShownEvent(42, 0, text, options, quests);
    }

    private static List<ChoiceRow> OptionRows(NpcDialogWindow window)
    {
        return window.OptionRows.GetChildren().Cast<ChoiceRow>().ToList();
    }

    private static NpcDialogWindow AddWindow()
    {
        var window = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<NpcDialogWindow>())!;
        var host = AutoFree(new Control { Size = new Godot.Vector2(1920f, 1080f) })!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(host);
        host.AddChild(window);
        window.Setup(new Localizer("en"), Items, Characters,
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]),
                Characters),
            TestContent.ServerContent.TextureCache);
        window.Hide();

        return window;
    }
}
