using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI.Theming;

[TestSuite]
[RequireGodotRuntime]
public partial class SceneVariationTests
{
    private static readonly string[] SkippedFolders = [".godot", "addons"];

    [TestCase]
    public async Task Each_built_in_theme_has_every_variation_that_a_scene_names()
    {
        var variations = ReadSceneVariations();
        var defaultTheme = ThemeDB.GetDefaultTheme();

        AssertThat(variations).IsNotEmpty();

        foreach (var resolved in await ThemeLibrary.BuiltIn.LoadAll())
        {
            var theme = ThemeLibrary.Compose((await ThemeLibrary.BuiltIn.Load(resolved.Id))!, StyleCatalog.Builders);
            var missing = variations
                .Where(variation => !HasType(theme, variation.Name) && !HasType(defaultTheme, variation.Name))
                .Select(variation => $"{resolved.Id} {variation.Scene}: {variation.Name}");

            AssertThat(missing).IsEmpty();
        }
    }

    private static List<SceneVariation> ReadSceneVariations()
    {
        var root = ProjectSettings.GlobalizePath("res://");

        return Directory.EnumerateDirectories(root)
            .Where(folder => !SkippedFolders.Contains(Path.GetFileName(folder)))
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.tscn", SearchOption.AllDirectories))
            .SelectMany(scene => VariationPattern().Matches(File.ReadAllText(scene))
                .Select(match => new SceneVariation(Path.GetRelativePath(root, scene), match.Groups[1].Value)))
            .ToList();
    }

    private static bool HasType(Theme theme, string name)
    {
        return theme.GetTypeList().Contains(name) || !string.IsNullOrEmpty(theme.GetTypeVariationBase(name));
    }

    [GeneratedRegex("theme_type_variation = &\"([^\"]+)\"")]
    private static partial Regex VariationPattern();

    private record SceneVariation(string Scene, string Name);
}
