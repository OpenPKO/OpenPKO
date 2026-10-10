using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.UI;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.UI;

[TestSuite]
[RequireGodotRuntime]
public class ToastStyleTests
{
    [TestCase]
    public async Task A_toast_takes_its_colours_and_radius_from_the_toast_keys()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var toast = AutoFree(new PanelContainer { Theme = theme, ThemeTypeVariation = ToastStyle.Toast })!;
        var text = AutoFree(new Label { Theme = theme, ThemeTypeVariation = ToastStyle.Text })!;
        var root = ((SceneTree)Engine.GetMainLoop()).Root;

        root.AddChild(toast);
        root.AddChild(text);

        var box = (StyleBoxFlat)toast.GetThemeStylebox("panel");

        AssertThat(box.BgColor).IsEqual(loaded!.Theme.Get(ThemeRegistry.ToastBackground));
        AssertThat(box.BorderColor).IsEqual(loaded.Theme.Get(ThemeRegistry.ToastBorder));
        AssertThat(box.CornerRadiusTopLeft).IsEqual((int)loaded.Theme.Get(ThemeRegistry.ToastRadius));
        AssertThat(text.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.ToastText));
    }

    [TestCase]
    public async Task The_content_margins_of_a_toast_are_spacing_steps()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var box = (StyleBoxFlat)ThemeLibrary.Compose(loaded!, StyleCatalog.Builders)
            .GetStylebox("panel", ToastStyle.Toast);
        var margins = new[]
        {
            box.ContentMarginLeft, box.ContentMarginTop, box.ContentMarginRight, box.ContentMarginBottom
        };

        foreach (var margin in margins)
        {
            AssertThat(Spacing.Steps.Contains((int)margin)).OverrideFailureMessage($"{margin} is not a step").IsTrue();
        }
    }

    [TestCase]
    public async Task The_busy_indicator_diamond_and_its_glow_take_the_loading_bar_fill_colour()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var color = loaded!.Theme.Get(ThemeRegistry.LoadingBarFill);
        var glow = (StyleBoxTexture)theme.GetStylebox("panel", BusyIndicatorStyle.Glow);
        var gradient = ((GradientTexture2D)glow.Texture).Gradient;

        AssertThat(((StyleBoxFlat)theme.GetStylebox("panel", BusyIndicatorStyle.Diamond)).BgColor).IsEqual(color);
        AssertThat(gradient.GetColor(0).R).IsEqual(color.R);
        AssertThat(gradient.GetColor(gradient.GetPointCount() - 1).A).IsEqual(0f);
    }
}
