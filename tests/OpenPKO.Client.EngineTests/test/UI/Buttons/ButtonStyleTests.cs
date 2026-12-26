using GdUnit4;
using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Buttons;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI.Buttons;

[TestSuite]
[RequireGodotRuntime]
public class ButtonStyleTests
{
    private static readonly StringName NormalName = "normal";

    private static readonly StringName HoverName = "hover";

    private static readonly StringName DisabledName = "disabled";

    [TestCase]
    public void A_secondary_button_draws_its_border_as_a_rounded_rect_with_the_control_border_colors()
    {
        var context = ThemeContext.FromBytes(TestTheme.LoadedNavy.Theme, TestTheme.LoadedNavy.Files);
        var normal = BoxOf(NormalName);

        AssertThat(normal.BorderWidth).IsEqual(context.Get(ThemeRegistry.BorderWidth));
        AssertThat(normal.CornerRadius).IsEqual(context.Get(ThemeRegistry.ButtonRadius));
        AssertThat(normal.BorderColor).IsEqual(context.Get(ThemeRegistry.ControlBorder));
        AssertThat(BoxOf(HoverName).BorderColor).IsEqual(context.Get(ThemeRegistry.ControlBorderHover));
        AssertThat(BoxOf(HoverName).BackgroundColor).IsEqual(context.Get(ThemeRegistry.ControlBackgroundHover));
        AssertThat(BoxOf(DisabledName).BorderColor).IsEqual(context.Get(ThemeRegistry.ControlBorderDisabled));
    }

    [TestCase]
    public void A_button_with_no_border_keeps_a_flat_box()
    {
        AssertThat(TestTheme.Navy.GetStylebox(NormalName, ButtonStyle.Primary)).IsInstanceOf<StyleBoxFlat>();
    }

    [TestCase]
    public void A_secondary_button_draws_at_its_size()
    {
        var button = new Button { ThemeTypeVariation = ButtonStyle.Secondary, Text = "Cancel", Theme = TestTheme.Navy };

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(button);

        AssertThat(button.GetMinimumSize().Y).IsGreater(0f);
        AssertThat(button.GetThemeStylebox(NormalName)).IsInstanceOf<RoundedRectStyleBox>();

        button.QueueFree();
    }

    private static RoundedRectStyleBox BoxOf(StringName state)
    {
        return (RoundedRectStyleBox)TestTheme.Navy.GetStylebox(state, ButtonStyle.Secondary);
    }
}
