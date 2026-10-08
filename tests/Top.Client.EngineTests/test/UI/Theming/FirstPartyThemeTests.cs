using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.UI.Buttons;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.UI.Theming;

[TestSuite]
[RequireGodotRuntime]
public partial class FirstPartyThemeTests
{
    private static readonly string[] ClientFolders = ["Core", "Features", "Rendering", "Tools", "UI"];

    [TestCase]
    public async Task Navy_builds_with_no_missing_keys()
    {
        using var log = new CaptureLog();

        var themes = await ThemeLibrary.BuiltIn.LoadAll();

        AssertThat(log.Warnings.Concat(log.Errors)).IsEmpty();
        AssertThat(themes.Select(theme => theme.Id)).Contains(ThemeLibrary.NavyId);
    }

    [TestCase]
    public async Task Each_type_variation_that_a_client_scene_uses_exists_in_the_built_theme()
    {
        var theme = await BuildNavy();
        var types = theme.GetTypeList().Select(type => type.ToString()).ToHashSet();

        var absent = ClientFolders
            .SelectMany(folder => ScenePaths($"res://{folder}"))
            .SelectMany(path => VariationsOf(path).Select(variation => $"{path}: {variation}"))
            .Where(entry => !types.Contains(entry[(entry.LastIndexOf(' ') + 1)..]))
            .ToList();

        AssertThat(absent).IsEmpty();
    }

    [TestCase]
    public async Task Each_scene_button_inherits_from_its_role_and_each_role_inherits_from_button()
    {
        var theme = await BuildNavy();

        AssertThat(theme.GetTypeVariationBase(ButtonStyle.ScenePrimary)).IsEqual(ButtonStyle.Primary);
        AssertThat(theme.GetTypeVariationBase(ButtonStyle.SceneDestructive)).IsEqual(ButtonStyle.Destructive);

        foreach (var role in new[] { ButtonStyle.Primary, ButtonStyle.Secondary, ButtonStyle.Destructive })
        {
            AssertThat(theme.GetTypeVariationBase(role)).IsEqual((StringName)"Button");
        }
    }

    [TestCase]
    public async Task Each_role_is_a_complete_button()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var fills = new Dictionary<StringName, Color>
        {
            [ButtonStyle.Primary] = loaded!.Theme.Get(ThemeRegistry.AccentNormal),
            [ButtonStyle.Secondary] = Colors.Transparent,
            [ButtonStyle.Destructive] = loaded.Theme.Get(ThemeRegistry.DestructiveNormal)
        };

        foreach (var (role, fill) in fills)
        {
            AssertThat(theme.GetFontSize("font_size", role)).IsEqual(16);
            AssertThat(((StyleBoxFlat)theme.GetStylebox("normal", role)).BgColor).IsEqual(fill);

            foreach (var state in new[] { "hover", "pressed", "disabled", "focus" })
            {
                AssertThat(theme.HasStylebox(state, role)).IsTrue();
            }
        }
    }

    [TestCase]
    public async Task A_scene_button_takes_its_size_from_the_surface_and_its_colours_from_the_role()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var button = AutoFree(new Button
        {
            Theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders),
            ThemeTypeVariation = ButtonStyle.ScenePrimary
        })!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(button);

        AssertThat(button.GetThemeFontSize("font_size")).IsEqual(22);
        AssertThat(button.GetThemeColor("font_color")).IsEqual(loaded!.Theme.Get(ThemeRegistry.TextOnAccent));
        AssertThat(((StyleBoxFlat)button.GetThemeStylebox("normal")).BgColor).IsEqual(loaded.Theme.Get(ThemeRegistry.AccentNormal));
        AssertThat(((StyleBoxFlat)button.GetThemeStylebox("normal")).ShadowSize).IsGreater(0);
        AssertThat(((StyleBoxFlat)button.GetThemeStylebox("disabled")).ShadowSize).IsEqual(0);
    }

    [TestCase]
    public async Task The_committed_theme_resources_match_the_generator_output()
    {
        var stale = await ThemeLibrary.FindStale(StyleCatalog.Builders);

        AssertThat(stale)
            .OverrideFailureMessage($"{string.Join(", ", stale)} is not the generator output. Run Project > Tools > Regenerate first-party themes in the editor.")
            .IsEmpty();
    }

    private static async Task<Theme> BuildNavy()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);

        return ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
    }

    private static IEnumerable<string> ScenePaths(string folder)
    {
        foreach (var file in DirAccess.GetFilesAt(folder).Where(file => file.EndsWith(".tscn")))
        {
            yield return $"{folder}/{file}";
        }

        foreach (var directory in DirAccess.GetDirectoriesAt(folder))
        {
            foreach (var path in ScenePaths($"{folder}/{directory}"))
            {
                yield return path;
            }
        }
    }

    private static IEnumerable<string> VariationsOf(string scenePath)
    {
        return ThemeTypeVariation()
            .Matches(FileAccess.GetFileAsString(scenePath))
            .Select(match => match.Groups[1].Value)
            .Distinct();
    }

    [GeneratedRegex("^theme_type_variation = &\"([^\"]+)\"", RegexOptions.Multiline)]
    private static partial Regex ThemeTypeVariation();
}
