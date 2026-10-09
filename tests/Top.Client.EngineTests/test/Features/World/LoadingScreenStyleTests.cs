using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.World;
using Top.Client.UI.Popups;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.World;

[TestSuite]
[RequireGodotRuntime]
public class LoadingScreenStyleTests
{
    [TestCase]
    public async Task Each_derived_loading_variation_inherits_from_its_base()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var bases = new Dictionary<StringName, StringName>
        {
            [LoadingScreenStyle.Background] = "Panel",
            [LoadingScreenStyle.Bar] = "ProgressBar",
            [LoadingScreenStyle.FailedBar] = LoadingScreenStyle.Bar,
            [LoadingScreenStyle.Title] = "Label",
            [LoadingScreenStyle.StageWord] = "Label",
            [LoadingScreenStyle.Percent] = LoadingScreenStyle.StageWord,
            [LoadingScreenStyle.Tip] = "Label",
            [LoadingScreenStyle.ZoneWord] = "Label",
            [LoadingScreenStyle.SafeZoneWord] = LoadingScreenStyle.ZoneWord,
            [LoadingScreenStyle.BattleZoneWord] = LoadingScreenStyle.ZoneWord,
            [LoadingScreenStyle.CityZoneWord] = LoadingScreenStyle.ZoneWord,
            [LoadingScreenStyle.FieldZoneWord] = LoadingScreenStyle.ZoneWord,
            [GameMenuStyle.ConfirmTitle] = "Label",
            [GameMenuStyle.ConfirmText] = "Label"
        };

        foreach (var variation in bases)
        {
            AssertThat(theme.GetTypeVariationBase(variation.Key))
                .OverrideFailureMessage($"{variation.Key} does not derive from {variation.Value}")
                .IsEqual(variation.Value);
        }
    }

    [TestCase]
    public async Task Each_base_loading_label_is_a_complete_label()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var labels = new[]
        {
            LoadingScreenStyle.Title, LoadingScreenStyle.StageWord, LoadingScreenStyle.Tip,
            LoadingScreenStyle.ZoneWord, GameMenuStyle.ConfirmTitle, GameMenuStyle.ConfirmText
        };

        foreach (var label in labels)
        {
            AssertThat(theme.HasColor("font_color", label)).OverrideFailureMessage($"{label} has no colour").IsTrue();
            AssertThat(theme.HasFont("font", label)).OverrideFailureMessage($"{label} has no font").IsTrue();
            AssertThat(theme.HasFontSize("font_size", label))
                .OverrideFailureMessage($"{label} has no font size")
                .IsTrue();
        }
    }

    [TestCase]
    public async Task A_failed_bar_changes_the_fill_and_keeps_the_track()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var bar = AddToRoot(new ProgressBar { Theme = theme, ThemeTypeVariation = LoadingScreenStyle.Bar });
        var failed = AddToRoot(new ProgressBar { Theme = theme, ThemeTypeVariation = LoadingScreenStyle.FailedBar });

        AssertThat(((StyleBoxFlat)bar.GetThemeStylebox("fill")).BgColor)
            .IsEqual(loaded!.Theme.Get(ThemeRegistry.LoadingBarFill));
        AssertThat(((StyleBoxFlat)failed.GetThemeStylebox("fill")).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.LoadingBarFillFailed));
        AssertThat(((StyleBoxFlat)failed.GetThemeStylebox("background")).BgColor)
            .IsEqual(loaded.Theme.Get(ThemeRegistry.LoadingBarTrack));
    }

    [TestCase]
    public async Task A_zone_word_takes_its_colour_from_its_zone_key_and_its_size_from_the_zone_word()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var zones = new Dictionary<StringName, ColorKey>
        {
            [LoadingScreenStyle.SafeZoneWord] = ThemeRegistry.ZoneSafe,
            [LoadingScreenStyle.BattleZoneWord] = ThemeRegistry.ZoneBattle,
            [LoadingScreenStyle.CityZoneWord] = ThemeRegistry.ZoneCity,
            [LoadingScreenStyle.FieldZoneWord] = ThemeRegistry.ZoneField
        };
        var plain = AddToRoot(new Label { Theme = theme, ThemeTypeVariation = LoadingScreenStyle.ZoneWord });

        foreach (var zone in zones)
        {
            var label = AddToRoot(new Label { Theme = theme, ThemeTypeVariation = zone.Key });

            AssertThat(label.GetThemeColor("font_color")).IsEqual(loaded!.Theme.Get(zone.Value));
            AssertThat(label.GetThemeFontSize("font_size")).IsEqual(plain.GetThemeFontSize("font_size"));
        }
    }

    [TestCase]
    public async Task A_confirm_text_of_the_game_menu_takes_its_shadow_colour_from_the_scene_text_shadow_colour()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var label = AddToRoot(new Label { Theme = theme, ThemeTypeVariation = GameMenuStyle.ConfirmText });

        AssertThat(label.GetThemeColor("font_color")).IsEqual(loaded!.Theme.Get(ThemeRegistry.SceneTextSecondary));
        AssertThat(label.GetThemeColor("font_shadow_color"))
            .IsEqual(loaded.Theme.Get(ThemeRegistry.SceneTextShadowColor));
        AssertThat(label.GetThemeConstant("shadow_outline_size")).IsGreater(0);
    }

    [TestCase]
    public async Task The_game_menu_dim_shows_the_scrim_colour()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var dim = AddToRoot(new Panel { Theme = theme, ThemeTypeVariation = PopupStyle.Scrim });

        AssertThat(((StyleBoxFlat)dim.GetThemeStylebox("panel")).BgColor)
            .IsEqual(loaded!.Theme.Get(ThemeRegistry.Scrim));
    }

    private T AddToRoot<T>(T control)
        where T : Control
    {
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(control);

        return AutoFree(control)!;
    }
}
