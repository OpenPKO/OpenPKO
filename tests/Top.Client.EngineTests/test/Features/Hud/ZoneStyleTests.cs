using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Hud;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Hud;

[TestSuite]
[RequireGodotRuntime]
public class ZoneStyleTests
{
    [TestCase]
    public async Task Each_derived_zone_variation_inherits_from_its_base()
    {
        var theme = (await BuildNavy()).Theme;
        var bases = new Dictionary<StringName, StringName>
        {
            [ZoneLineStyle.Word] = "Label",
            [ZoneLineStyle.CityWord] = ZoneLineStyle.Word,
            [ZoneLineStyle.FieldWord] = ZoneLineStyle.Word,
            [ZoneLineStyle.BannerWord] = ZoneLineStyle.Word,
            [ZoneBannerStyle.Background] = "Panel",
            [ZoneBannerStyle.Line] = "Panel",
            [ZoneBannerStyle.SafeLine] = ZoneBannerStyle.Line,
            [ZoneBannerStyle.BattleLine] = ZoneBannerStyle.Line,
            [ZoneBannerStyle.PlayerKillingLine] = ZoneBannerStyle.Line,
            [ZoneBannerStyle.Title] = "Label"
        };

        foreach (var variation in bases)
        {
            AssertThat(theme.GetTypeVariationBase(variation.Key))
                .OverrideFailureMessage($"{variation.Key} does not derive from {variation.Value}")
                .IsEqual(variation.Value);
        }
    }

    [TestCase]
    public async Task A_loading_zone_word_takes_its_colour_from_its_zone_key_and_its_size_from_the_zone_word()
    {
        var navy = await BuildNavy();
        var theme = navy.Theme;
        var zones = new Dictionary<StringName, ColorKey>
        {
            [ZoneLineStyle.CityWord] = ThemeRegistry.ZoneCity,
            [ZoneLineStyle.FieldWord] = ThemeRegistry.ZoneField
        };
        var plain = AddToRoot(new Label { Theme = theme, ThemeTypeVariation = ZoneLineStyle.Word });

        AssertThat(plain.GetThemeColor("font_color")).IsEqual(navy.Loaded.Theme.Get(ThemeRegistry.LoadingTextZone));

        foreach (var zone in zones)
        {
            var label = AddToRoot(new Label { Theme = theme, ThemeTypeVariation = zone.Key });

            AssertThat(label.GetThemeColor("font_color")).IsEqual(navy.Loaded.Theme.Get(zone.Value));
            AssertThat(label.GetThemeFontSize("font_size")).IsEqual(plain.GetThemeFontSize("font_size"));
        }
    }

    [TestCase]
    public async Task A_banner_type_word_is_secondary_scene_text()
    {
        var navy = await BuildNavy();
        var word = AddToRoot(new Label { Theme = navy.Theme, ThemeTypeVariation = ZoneLineStyle.BannerWord });

        AssertThat(word.GetThemeColor("font_color")).IsEqual(navy.Loaded.Theme.Get(ThemeRegistry.SceneTextSecondary));
    }

    [TestCase]
    public async Task A_banner_line_is_clear_at_both_ends_and_has_the_rule_colour_in_the_middle()
    {
        var navy = await BuildNavy();
        var theme = navy.Theme;
        var lines = new Dictionary<StringName, ColorKey>
        {
            [ZoneBannerStyle.Line] = ThemeRegistry.SceneTextSecondary,
            [ZoneBannerStyle.SafeLine] = ThemeRegistry.ZoneSafe,
            [ZoneBannerStyle.BattleLine] = ThemeRegistry.ZoneBattle,
            [ZoneBannerStyle.PlayerKillingLine] = ThemeRegistry.SceneDestructiveText
        };

        foreach (var line in lines)
        {
            var gradient = ReadGradient(theme, line.Key);

            AssertThat(gradient.Sample(0f).A).IsEqual(0f);
            AssertThat(gradient.Sample(0.5f)).IsEqual(navy.Loaded.Theme.Get(line.Value));
            AssertThat(gradient.Sample(1f).A).IsEqual(0f);
        }
    }

    [TestCase]
    public async Task The_banner_background_is_clear_at_both_ends_and_has_the_background_colour_in_the_middle()
    {
        var navy = await BuildNavy();
        var theme = navy.Theme;
        var gradient = ReadGradient(theme, ZoneBannerStyle.Background);

        AssertThat(gradient.Sample(0f).A).IsEqual(0f);
        AssertThat(gradient.Sample(0.5f)).IsEqual(navy.Loaded.Theme.Get(ThemeRegistry.ZoneBannerBackground));
        AssertThat(gradient.Sample(1f).A).IsEqual(0f);
    }

    [TestCase]
    public async Task The_banner_title_is_primary_scene_text_with_the_scene_text_shadow()
    {
        var navy = await BuildNavy();
        var theme = navy.Theme;
        var title = AddToRoot(new Label { Theme = theme, ThemeTypeVariation = ZoneBannerStyle.Title });

        AssertThat(title.GetThemeColor("font_color")).IsEqual(navy.Loaded.Theme.Get(ThemeRegistry.SceneTextPrimary));
        AssertThat(title.GetThemeColor("font_shadow_color"))
            .IsEqual(navy.Loaded.Theme.Get(ThemeRegistry.SceneTextShadowColor));
        AssertThat(title.GetThemeFontSize("font_size")).IsEqual(32);
    }

    private static Gradient ReadGradient(Theme theme, StringName variation)
    {
        var box = (StyleBoxTexture)theme.GetStylebox("panel", variation);

        return ((GradientTexture1D)box.Texture).Gradient;
    }

    private static async Task<NavyTheme> BuildNavy()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);

        return new NavyTheme(loaded!, ThemeLibrary.Compose(loaded!, StyleCatalog.Builders));
    }

    private static T AddToRoot<T>(T control)
        where T : Control
    {
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(control);

        return AutoFree(control)!;
    }

    private record NavyTheme(LoadedTheme Loaded, Theme Theme);
}
