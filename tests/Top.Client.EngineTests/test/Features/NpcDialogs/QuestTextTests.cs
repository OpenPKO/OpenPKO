using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.NpcDialogs;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.NpcDialogs;

[TestSuite]
[RequireGodotRuntime]
public class QuestTextTests
{
    private const string ScenePath = "res://Features/NpcDialogs/QuestText.tscn";

    [TestCase]
    public async Task Plain_text_shows_in_the_secondary_text_colour()
    {
        var loaded = await LoadNavy();
        var text = AddText(loaded);

        text.ShowParts(MarkupParser.Parse("Feeling unwell?"));

        AssertThat(text.GetParsedText()).IsEqual("Feeling unwell?");
        AssertThat(text.GetThemeColor("default_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.TextSecondary));
    }

    [TestCase]
    public async Task Each_marked_kind_shows_bold_in_the_colour_of_its_theme_key()
    {
        var loaded = await LoadNavy();
        var text = AddText(loaded);

        text.ShowParts(MarkupParser.Parse("<bAnne><pBank><yBottles><rWolves><gMaybe>"));

        AssertThat(text.GetParsedText()).IsEqual("AnneBankBottlesWolvesMaybe");
        AssertThat(text.Text).IsEqual(Bold(loaded, ThemeRegistry.TextMarkupNpc, "Anne")
                                      + Bold(loaded, ThemeRegistry.TextMarkupPlace, "Bank")
                                      + Bold(loaded, ThemeRegistry.TextMarkupItem, "Bottles")
                                      + Bold(loaded, ThemeRegistry.TextMarkupTarget, "Wolves")
                                      + Bold(loaded, ThemeRegistry.TextMarkupMuted, "Maybe"));
    }

    [TestCase]
    public async Task A_new_line_starts_a_line_and_an_indent_shows_as_four_spaces()
    {
        var text = AddText(await LoadNavy());

        text.ShowParts(MarkupParser.Parse("<t>Kill them.<n><t>I will reward you."));

        AssertThat(text.GetParsedText()).IsEqual("    Kill them.\n    I will reward you.");
    }

    [TestCase]
    public async Task A_coordinate_link_shows_its_label_in_the_link_colour()
    {
        var loaded = await LoadNavy();
        var text = AddText(loaded);

        text.ShowParts(MarkupParser.Parse("See <j(2223, 2785)>."));

        AssertThat(text.GetParsedText()).IsEqual("See (2223, 2785).");
        AssertThat(text.Text).IsEqual(
            $"See [url=1][color=#{loaded.Theme.Get(ThemeRegistry.TextLink).ToHtml()}](2223, 2785)[/color][/url].");
        AssertThat(text.MetaUnderlined).IsTrue();
    }

    [TestCase]
    public async Task A_click_on_a_link_reports_the_index_of_its_part()
    {
        var text = AddText(await LoadNavy());
        var clicked = -1;
        text.LinkClicked += partIndex => clicked = partIndex;
        text.ShowParts(MarkupParser.Parse("See <j(2223, 2785)>."));

        text.EmitSignal(RichTextLabel.SignalName.MetaClicked, "1");

        AssertThat(clicked).IsEqual(1);
    }

    [TestCase]
    public async Task A_square_bracket_in_the_text_shows_as_text()
    {
        var text = AddText(await LoadNavy());

        text.ShowParts(MarkupParser.Parse("[b]Ahoy[/b]"));

        AssertThat(text.GetParsedText()).IsEqual("[b]Ahoy[/b]");
    }

    private static string Bold(LoadedTheme loaded, ColorKey key, string text)
    {
        return $"[b][color=#{loaded.Theme.Get(key).ToHtml()}]{text}[/color][/b]";
    }

    private static async Task<LoadedTheme> LoadNavy()
    {
        return (await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId))!;
    }

    private static QuestText AddText(LoadedTheme loaded)
    {
        var text = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<QuestText>())!;

        text.Theme = ThemeLibrary.Compose(loaded, StyleCatalog.Builders);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(text);

        return text;
    }
}
