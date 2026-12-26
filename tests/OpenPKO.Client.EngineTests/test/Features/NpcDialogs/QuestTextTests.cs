using GdUnit4;
using Godot;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.NpcDialogs;

[TestSuite]
[RequireGodotRuntime]
public class QuestTextTests
{
    private const string ScenePath = "res://Features/NpcDialogs/QuestText.tscn";

    [TestCase]
    public void Plain_text_shows_in_the_secondary_text_color()
    {
        var loaded = TestTheme.LoadedNavy;
        var text = AddText();

        text.SetParts(MarkupParser.Parse("Feeling unwell?"));

        AssertThat(text.GetParsedText()).IsEqual("Feeling unwell?");
        AssertThat(text.GetThemeColor("default_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.TextSecondary));
    }

    [TestCase]
    public void Each_marked_kind_shows_bold_in_the_color_of_its_theme_key()
    {
        var loaded = TestTheme.LoadedNavy;
        var text = AddText();

        text.SetParts(MarkupParser.Parse("<bAnne><pBank><yBottles><rWolves><gMaybe>"));

        AssertThat(text.GetParsedText()).IsEqual("AnneBankBottlesWolvesMaybe");
        AssertThat(text.Text).IsEqual(Bold(loaded, ThemeRegistry.TextMarkupNpc, "Anne")
                                      + Bold(loaded, ThemeRegistry.TextMarkupPlace, "Bank")
                                      + Bold(loaded, ThemeRegistry.TextMarkupItem, "Bottles")
                                      + Bold(loaded, ThemeRegistry.TextMarkupTarget, "Wolves")
                                      + Bold(loaded, ThemeRegistry.TextMarkupMuted, "Maybe"));
    }

    [TestCase("<t>Kill them.<n><t>I will reward you.", "Kill them.\n\nI will reward you.")]
    [TestCase("Kill them.<t>I will reward you.", "Kill them.\nI will reward you.")]
    [TestCase("Kill them.<n>I will reward you.", "Kill them.\nI will reward you.")]
    public void A_paragraph_mark_starts_a_new_line_but_not_at_the_start_of_the_text(string markup, string shown)
    {
        var text = AddText();

        text.SetParts(MarkupParser.Parse(markup));

        AssertThat(text.GetParsedText()).IsEqual(shown);
    }

    [TestCase]
    public void A_coordinate_link_shows_its_label_in_the_link_color()
    {
        var loaded = TestTheme.LoadedNavy;
        var text = AddText();

        text.SetParts(MarkupParser.Parse("See <j(2223, 2785)>."));

        AssertThat(text.GetParsedText()).IsEqual("See (2223, 2785).");
        AssertThat(text.Text).IsEqual(
            $"See [url=1][color=#{loaded.Theme.Get(ThemeRegistry.TextLink).ToHtml()}](2223, 2785)[/color][/url].");
        AssertThat(text.MetaUnderlined).IsTrue();
    }

    [TestCase]
    public void A_click_on_a_link_reports_the_index_of_its_part()
    {
        var text = AddText();
        var clicked = -1;
        text.LinkClicked += partIndex => clicked = partIndex;
        text.SetParts(MarkupParser.Parse("See <j(2223, 2785)>."));

        text.EmitSignal(RichTextLabel.SignalName.MetaClicked, "1");

        AssertThat(clicked).IsEqual(1);
    }

    [TestCase]
    public void A_square_bracket_in_the_text_shows_as_text()
    {
        var text = AddText();

        text.SetParts(MarkupParser.Parse("[b]Ahoy[/b]"));

        AssertThat(text.GetParsedText()).IsEqual("[b]Ahoy[/b]");
    }

    private static string Bold(LoadedTheme loaded, ColorKey key, string text)
    {
        return $"[b][color=#{loaded.Theme.Get(key).ToHtml()}]{text}[/color][/b]";
    }

    private static QuestText AddText()
    {
        var text = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<QuestText>())!;

        text.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(text);

        return text;
    }
}
