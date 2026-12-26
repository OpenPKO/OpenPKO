using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.UI.Localization;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Hud;

[TestSuite]
[RequireGodotRuntime]
public class ZoneBannerTests
{
    private const string BannerPath = "res://Features/Hud/ZoneBanner.tscn";

    private const string ZoneLinePath = "res://Features/Hud/ZoneLine.tscn";

    private const double FrameSeconds = 1.0 / 60.0;

    [TestCase]
    public void A_loading_zone_line_shows_only_the_type_in_its_zone_color()
    {
        var line = AddZoneLine(ZoneLineKind.Loading);

        line.ShowZone(ZoneType.City);

        AssertThat(line.Visible).IsTrue();
        AssertThat(line.TypeWord.Text).IsEqual("City");
        AssertThat(line.TypeWord.ThemeTypeVariation).IsEqual(ZoneLineStyle.CityWord);
    }

    [TestCase]
    public void A_banner_zone_line_shows_only_a_plain_type()
    {
        var line = AddZoneLine(ZoneLineKind.Banner);

        line.ShowZone(ZoneType.Field);

        AssertThat(line.TypeWord.Text).IsEqual("Field");
        AssertThat(line.TypeWord.ThemeTypeVariation).IsEqual(ZoneLineStyle.BannerWord);
    }

    [TestCase]
    public void A_zone_line_with_no_type_hides()
    {
        var line = AddZoneLine(ZoneLineKind.Loading);

        line.ShowZone(null);

        AssertThat(line.Visible).IsFalse();
    }

    [TestCase]
    public void A_banner_for_a_destination_shows_its_type_its_title_and_lines_in_the_rule_color()
    {
        var banner = AddBanner();

        banner.ShowDestination(new Destination("Argent City", ZoneType.City, ZoneRule.Safe));

        AssertThat(banner.Visible).IsTrue();
        AssertThat(banner.ZoneLine.Visible).IsTrue();
        AssertThat(banner.ZoneLine.TypeWord.Text).IsEqual("City");
        AssertThat(banner.Title.Text).IsEqual("Argent City");
        AssertThat(banner.TopLine.Visible).IsTrue();
        AssertThat(banner.TopLine.ThemeTypeVariation).IsEqual(ZoneBannerStyle.SafeLine);
        AssertThat(banner.BottomLine.ThemeTypeVariation).IsEqual(ZoneBannerStyle.SafeLine);
    }

    [TestCase]
    public void A_banner_for_a_destination_with_no_type_shows_only_its_title_with_no_lines()
    {
        var banner = AddBanner();

        banner.ShowDestination(new Destination("Ascaron Sea Region", null, ZoneRule.Battle));

        AssertThat(banner.ZoneLine.Visible).IsFalse();
        AssertThat(banner.Title.Text).IsEqual("Ascaron Sea Region");
        AssertThat(banner.TopLine.Visible).IsFalse();
        AssertThat(banner.BottomLine.Visible).IsFalse();
    }

    [TestCase]
    public void A_banner_starts_clear_with_a_narrow_band_and_an_unscaled_title()
    {
        var banner = AddBanner();

        banner.ShowDestination(new Destination("Arena", ZoneType.Field, ZoneRule.Battle));

        AssertThat(banner.Modulate.A).IsEqual(0f);
        AssertThat(banner.Scale.X).IsEqual(1f);
        AssertThat(banner.Background.Scale.X).IsEqual(0.55f);
        AssertThat(banner.TopLine.Scale.X).IsEqual(0.55f);
        AssertThat(banner.BottomLine.Scale.X).IsEqual(0.55f);
    }

    [TestCase]
    public void A_banner_title_only_comes_together_while_it_shows_and_only_moves_apart_while_it_hides()
    {
        var banner = AddBanner();

        banner.ShowDestination(new Destination("Argent City", ZoneType.City, ZoneRule.Safe));

        var widths = new List<float> { banner.Title.GetMinimumSize().X };

        for (var frame = 0; frame < 220; frame++)
        {
            StepTweens(banner, FrameSeconds);
            widths.Add(banner.Title.GetMinimumSize().X);
        }

        var showing = widths.Take(60).ToList();
        var hiding = widths.Skip(170).Take(36).ToList();

        AssertThat(showing.Zip(showing.Skip(1)).All(pair => pair.Second <= pair.First)).IsTrue();
        AssertThat(hiding.Zip(hiding.Skip(1)).All(pair => pair.Second >= pair.First)).IsTrue();
        AssertThat(hiding[^1] - hiding[0]).IsGreater(showing[0] - showing[^1] - 1f);
    }

    [TestCase]
    public void A_title_only_banner_has_no_zone_line_and_plain_lines()
    {
        var banner = AddBanner();

        banner.ShowTitle("Welcome");

        AssertThat(banner.Visible).IsTrue();
        AssertThat(banner.ZoneLine.Visible).IsFalse();
        AssertThat(banner.Title.Text).IsEqual("Welcome");
        AssertThat(banner.TopLine.Visible).IsTrue();
        AssertThat(banner.TopLine.ThemeTypeVariation).IsEqual(ZoneBannerStyle.Line);
    }

    [TestCase]
    public void A_level_up_banner_shows_the_word_level_up_and_the_new_level_with_experience_lines()
    {
        var banner = AddBanner();

        banner.ShowLevelUp(33);

        AssertThat(banner.Visible).IsTrue();
        AssertThat(banner.ZoneLine.Visible).IsTrue();
        AssertThat(banner.ZoneLine.TypeWord.Text).IsEqual("Level up");
        AssertThat(banner.ZoneLine.TypeWord.ThemeTypeVariation).IsEqual(ZoneLineStyle.LevelUpBannerWord);
        AssertThat(banner.Title.Text).IsEqual("Level 33");
        AssertThat(banner.TopLine.ThemeTypeVariation).IsEqual(ZoneBannerStyle.LevelUpLine);
        AssertThat(banner.BottomLine.ThemeTypeVariation).IsEqual(ZoneBannerStyle.LevelUpLine);
    }

    [TestCase]
    public void A_zone_banner_after_a_level_up_shows_the_zone_type_word_again()
    {
        var banner = AddBanner();

        banner.ShowLevelUp(33);
        banner.ShowDestination(new Destination("Argent City", ZoneType.City, ZoneRule.Safe));

        AssertThat(banner.ZoneLine.TypeWord.Text).IsEqual("City");
        AssertThat(banner.ZoneLine.TypeWord.ThemeTypeVariation).IsEqual(ZoneLineStyle.BannerWord);
        AssertThat(banner.Title.Text).IsEqual("Argent City");
        AssertThat(banner.TopLine.ThemeTypeVariation).IsEqual(ZoneBannerStyle.SafeLine);
    }

    [TestCase]
    public void A_new_banner_replaces_the_old_one_at_once()
    {
        var banner = AddBanner();

        banner.ShowDestination(new Destination("Argent City", ZoneType.City, ZoneRule.Safe));
        banner.ShowDestination(new Destination("Andes Forest", ZoneType.Field, ZoneRule.Battle));

        AssertThat(banner.Title.Text).IsEqual("Andes Forest");
        AssertThat(banner.TopLine.ThemeTypeVariation).IsEqual(ZoneBannerStyle.BattleLine);
        AssertThat(banner.Modulate.A).IsEqual(0f);
    }

    [TestCase]
    public void A_hidden_banner_stays_hidden()
    {
        var banner = AddBanner();

        banner.ShowDestination(new Destination("Argent City", ZoneType.City, ZoneRule.Safe));
        banner.Hide();

        AssertThat(banner.Visible).IsFalse();
    }

    [TestCase]
    public void A_banner_title_narrows_on_each_frame_while_its_letter_spacing_eases()
    {
        var banner = AddBanner();

        banner.ShowDestination(new Destination("Argent City", ZoneType.City, ZoneRule.Safe));

        var widths = new List<float>();

        for (var frame = 0; frame < 50; frame++)
        {
            StepTweens(banner, FrameSeconds);
            widths.Add(banner.Title.GetMinimumSize().X);
        }

        AssertThat(widths.Skip(20).Zip(widths.Skip(21)).All(pair => pair.Second < pair.First)).IsTrue();
    }

    private static void StepTweens(Node node, double seconds)
    {
        foreach (var tween in node.GetTree().GetProcessedTweens())
        {
            tween.CustomStep(seconds);
        }
    }

    private static ZoneLine AddZoneLine(ZoneLineKind kind)
    {
        var line = AddToRoot(GD.Load<PackedScene>(ZoneLinePath).Instantiate<ZoneLine>());

        line.Kind = kind;
        line.Setup(new Localizer("en"));

        return line;
    }

    private static ZoneBanner AddBanner()
    {
        var banner = AddToRoot(GD.Load<PackedScene>(BannerPath).Instantiate<ZoneBanner>());

        banner.Setup(new Localizer("en"));

        return banner;
    }

    private static T AddToRoot<T>(T control)
        where T : Control
    {
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(control);

        return AutoFree(control)!;
    }
}
