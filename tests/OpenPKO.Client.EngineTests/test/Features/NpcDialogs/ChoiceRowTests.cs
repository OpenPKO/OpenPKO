using GdUnit4;
using Godot;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.NpcDialogs;

[TestSuite]
[RequireGodotRuntime]
public class ChoiceRowTests
{
    private const string ScenePath = "res://Features/NpcDialogs/ChoiceRow.tscn";

    private static readonly StringName FontColorName = "font_color";

    private static readonly Rect2 RowBox = new(20, 20, 300, 40);

    [TestCase]
    public void A_row_at_rest_shows_secondary_text_on_no_background()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        AssertThat(row.GetThemeStylebox(PressablePanelStyle.NormalName)).IsInstanceOf<StyleBoxEmpty>();
        AssertThat(row.TextLabel.GetThemeColor(FontColorName)).IsEqual(loaded.Theme.Get(ThemeRegistry.TextSecondary));
        AssertThat(row.MouseDefaultCursorShape).IsEqual(Control.CursorShape.PointingHand);
    }

    [TestCase]
    public void A_row_under_the_pointer_shows_primary_text_on_the_hover_background()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        PointAt(RowBox.GetCenter());

        AssertThat(row.IsHovered()).IsTrue();
        AssertThat(((StyleBoxFlat)row.GetThemeStylebox(PressablePanelStyle.HoverName)).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ControlBackgroundHover));
        AssertThat(row.TextLabel.GetThemeColor(FontColorName)).IsEqual(loaded.Theme.Get(ThemeRegistry.TextPrimary));
    }

    [TestCase]
    public void A_row_that_the_pointer_leaves_shows_secondary_text_again()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();
        PointAt(RowBox.GetCenter());

        PointAt(RowBox.End + new Vector2(20, 20));

        AssertThat(row.TextLabel.GetThemeColor(FontColorName)).IsEqual(loaded.Theme.Get(ThemeRegistry.TextSecondary));
    }

    [TestCase]
    public void A_focused_row_shows_primary_text_on_the_hover_background_in_the_focus_ring()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        row.IsFocused = true;

        AssertThat(((StyleBoxFlat)row.GetThemeStylebox(PressablePanelStyle.NormalName)).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ControlBackgroundHover));
        AssertThat(row.TextLabel.GetThemeColor(FontColorName)).IsEqual(loaded.Theme.Get(ThemeRegistry.TextPrimary));
        AssertThat(((StyleBoxFlat)row.GetThemeStylebox(PressablePanelStyle.FocusName)).BorderColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.FocusRing));
    }

    [TestCase]
    public void A_row_that_loses_the_focus_shows_its_rest_look_again()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();
        row.IsFocused = true;

        row.IsFocused = false;

        AssertThat(row.GetThemeStylebox(PressablePanelStyle.NormalName)).IsInstanceOf<StyleBoxEmpty>();
        AssertThat(row.TextLabel.GetThemeColor(FontColorName)).IsEqual(loaded.Theme.Get(ThemeRegistry.TextSecondary));
    }

    [TestCase]
    public void A_disabled_row_shows_disabled_text_and_the_arrow()
    {
        var loaded = TestTheme.LoadedNavy;
        var row = AddRow();

        row.IsEnabled = false;

        AssertThat(row.Disabled).IsTrue();
        AssertThat(row.TextLabel.GetThemeColor(FontColorName)).IsEqual(loaded.Theme.Get(ThemeRegistry.TextDisabled));
        AssertThat(row.MouseDefaultCursorShape).IsEqual(Control.CursorShape.Arrow);
    }

    private static ChoiceRow AddRow()
    {
        var row = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ChoiceRow>())!;

        row.Theme = TestTheme.Navy;
        row.IsEnabled = true;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(row);
        row.Position = RowBox.Position;
        row.Size = RowBox.Size;

        return row;
    }

    private static void PointAt(Vector2 point)
    {
        ((SceneTree)Engine.GetMainLoop()).Root.PushInput(
            new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);
    }
}
