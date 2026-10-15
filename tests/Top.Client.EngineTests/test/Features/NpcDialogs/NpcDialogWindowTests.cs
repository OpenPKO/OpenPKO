using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Features.NpcDialogs;
using Top.Client.Messages.NpcDialog.Data;
using Top.Client.Messages.NpcDialog.Events;
using Top.Client.UI.Localization;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.NpcDialogs;

[TestSuite]
[RequireGodotRuntime]
public class NpcDialogWindowTests
{
    private const string ScenePath = "res://Features/NpcDialogs/NpcDialogWindow.tscn";

    private const float MaximumBodyHeight = 640f;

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
    public void The_window_opens_at_560_170()
    {
        var window = AddWindow();
        window.Position = new Godot.Vector2(10f, 10f);

        window.ShowDialog(OpenDialog("Anne", "Hello"));

        AssertThat(window.Position).IsEqual(new Godot.Vector2(560f, 170f));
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

        dialog.ShowPage(Page("Anne: Pick one", ["Potion"], []), "Anne");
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
        window.FocusedOptionSelectRequested += () => selections++;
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
    public void The_quests_show_as_disabled_quest_rows_under_a_quests_header_ready_first()
    {
        var window = AddWindow();
        var dialog = new NpcDialog();
        dialog.ShowPage(Page("Anne: Hello", ["Buy medicine"],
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
        AssertThat(rows.All(row => row.Disabled)).IsTrue();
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

    private static NpcDialog OpenDialog(string npcName, string text, string[]? options = null)
    {
        var dialog = new NpcDialog();

        dialog.ShowPage(Page(text, options ?? [], []), npcName);

        return dialog;
    }

    private static NpcDialogPageShownEvent Page(string text, string[] options, NpcDialogQuest[] quests)
    {
        return new NpcDialogPageShownEvent(42, 0, text, options, quests);
    }

    private static List<NpcDialogRow> OptionRows(NpcDialogWindow window)
    {
        return window.OptionRows.GetChildren().Cast<NpcDialogRow>().ToList();
    }

    private static NpcDialogWindow AddWindow()
    {
        var window = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<NpcDialogWindow>())!;
        var host = AutoFree(new Control { Size = new Godot.Vector2(1920f, 1080f) })!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(host);
        host.AddChild(window);
        window.Setup(new Localizer("en"));
        window.Hide();

        return window;
    }
}
