using GdUnit4;
using Godot;
using Top.Client.Features.NpcDialogs;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.NpcDialogs;

[TestSuite]
[RequireGodotRuntime]
public class ChoiceRowTests
{
    private const string ScenePath = "res://Features/NpcDialogs/ChoiceRow.tscn";

    [TestCase]
    public void A_row_at_rest_shows_secondary_text_on_no_background()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        AssertThat(row.GetThemeStylebox("normal")).IsInstanceOf<StyleBoxEmpty>();
        AssertThat(row.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.TextSecondary));
        AssertThat(row.MouseDefaultCursorShape).IsEqual(Control.CursorShape.PointingHand);
    }

    [TestCase]
    public void A_row_under_the_pointer_shows_primary_text_on_the_hover_background()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        AssertThat(((StyleBoxFlat)row.GetThemeStylebox("hover")).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ControlBackgroundHover));
        AssertThat(row.GetThemeColor("font_hover_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.TextPrimary));
    }

    [TestCase]
    public void A_focused_row_shows_primary_text_on_the_hover_background_in_the_focus_ring()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        row.IsFocused = true;

        AssertThat(((StyleBoxFlat)row.GetThemeStylebox("normal")).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ControlBackgroundHover));
        AssertThat(row.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.TextPrimary));
        AssertThat(((StyleBoxFlat)row.GetThemeStylebox("focus")).BorderColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.FocusRing));
    }

    [TestCase]
    public void A_row_that_loses_the_focus_shows_its_rest_look_again()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();
        row.IsFocused = true;

        row.IsFocused = false;

        AssertThat(row.GetThemeStylebox("normal")).IsInstanceOf<StyleBoxEmpty>();
        AssertThat(row.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.TextSecondary));
    }

    [TestCase]
    public void A_disabled_row_shows_disabled_text_and_the_arrow()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        row.IsEnabled = false;

        AssertThat(row.Disabled).IsTrue();
        AssertThat(row.GetThemeColor("font_disabled_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.TextDisabled));
        AssertThat(row.MouseDefaultCursorShape).IsEqual(Control.CursorShape.Arrow);
    }

    private static NpcDialogRow AddRow()
    {
        var row = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<NpcDialogRow>())!;

        row.Theme = TestTheme.Navy;
        row.IsEnabled = true;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(row);

        return row;
    }
}
