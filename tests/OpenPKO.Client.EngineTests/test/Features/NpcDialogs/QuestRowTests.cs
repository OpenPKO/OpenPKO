using GdUnit4;
using Godot;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.NpcDialogs;

[TestSuite]
[RequireGodotRuntime]
public class QuestRowTests
{
    private const string ScenePath = "res://Features/NpcDialogs/QuestRow.tscn";

    [TestCase]
    public void A_new_quest_shows_its_title_a_gold_outline_mark_and_a_tertiary_status()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        row.SetQuest(new NpcDialogQuest("Leaves Collection", NpcDialogQuestState.New), true);

        var mark = (StyleBoxFlat)row.Mark.GetThemeStylebox("panel");
        AssertThat(row.TitleLabel.Text).IsEqual("Leaves Collection");
        AssertThat(row.TitleLabel.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.TextPrimary));
        AssertThat(mark.DrawCenter).IsFalse();
        AssertThat(mark.BorderColor).IsEqual(loaded.Theme.Get(ThemeRegistry.AccentNormal));
        AssertThat(row.StatusLabel.GetThemeColor("font_color"))
            .IsEqual(loaded.Theme.Get(ThemeRegistry.TextTertiary));
    }

    [TestCase]
    public void A_ready_quest_shows_a_filled_gold_mark_and_an_accent_status()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        row.SetQuest(new NpcDialogQuest("Mushroom Mushroom", NpcDialogQuestState.Ready), true);

        var mark = (StyleBoxFlat)row.Mark.GetThemeStylebox("panel");
        AssertThat(mark.DrawCenter).IsTrue();
        AssertThat(mark.BgColor).IsEqual(loaded.Theme.Get(ThemeRegistry.AccentNormal));
        AssertThat(row.StatusLabel.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.AccentText));
    }

    [TestCase]
    public void A_quest_in_progress_shows_a_grey_outline_mark_and_a_label_status()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        row.SetQuest(new NpcDialogQuest("Decoction Recipe", NpcDialogQuestState.InProgress), true);

        var mark = (StyleBoxFlat)row.Mark.GetThemeStylebox("panel");
        AssertThat(mark.DrawCenter).IsFalse();
        AssertThat(mark.BorderColor).IsEqual(loaded.Theme.Get(ThemeRegistry.TextPlaceholder));
        AssertThat(row.StatusLabel.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.TextLabel));
    }

    [TestCase]
    public void A_quest_row_at_rest_has_no_background_and_the_hover_background_under_the_pointer()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        row.SetQuest(new NpcDialogQuest("Leaves Collection", NpcDialogQuestState.New), true);

        AssertThat(row.GetThemeStylebox("normal")).IsInstanceOf<StyleBoxEmpty>();
        AssertThat(((StyleBoxFlat)row.GetThemeStylebox("hover")).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ControlBackgroundHover));
        AssertThat(row.MouseDefaultCursorShape).IsEqual(Control.CursorShape.PointingHand);
    }

    [TestCase]
    public void A_focused_quest_row_shows_the_hover_background_in_the_focus_ring()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();
        row.SetQuest(new NpcDialogQuest("Leaves Collection", NpcDialogQuestState.New), true);

        row.IsFocused = true;

        AssertThat(((StyleBoxFlat)row.GetThemeStylebox("normal")).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ControlBackgroundHover));
        AssertThat(((StyleBoxFlat)row.GetThemeStylebox("focus")).BorderColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.FocusRing));
    }

    [TestCase]
    public void A_disabled_quest_row_shows_a_secondary_title_keeps_its_mark_and_status_and_shows_the_arrow()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        row.SetQuest(new NpcDialogQuest("Mushroom Mushroom", NpcDialogQuestState.Ready), false);

        AssertThat(row.Disabled).IsTrue();
        AssertThat(row.MouseDefaultCursorShape).IsEqual(Control.CursorShape.Arrow);
        AssertThat(row.TitleLabel.GetThemeColor("font_color"))
            .IsEqual(loaded.Theme.Get(ThemeRegistry.TextSecondary));
        AssertThat(((StyleBoxFlat)row.Mark.GetThemeStylebox("panel")).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.AccentNormal));
        AssertThat(row.StatusLabel.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.AccentText));
    }

    private static QuestRow AddRow()
    {
        var row = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<QuestRow>())!;

        row.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(row);

        return row;
    }
}
