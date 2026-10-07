using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Top.Content;
using Top.Logging;

namespace Top.Client.UI.Theming;

public static class ThemeLibrary
{
    public const string NavyId = "top:navy";

    private const string ThemeFolder = "res://UI/Theming/Themes";

    private const string GeneratedFolder = "res://UI/Theming/Generated";

    public static async Task<IReadOnlyList<ResolvedTheme>> LoadAll()
    {
        return await ThemeLoader.Load(OpenSource());
    }

    public static async Task<LoadedTheme?> Load(string id)
    {
        if ((await LoadAll()).FirstOrDefault(theme => theme.Id == id) is not { } theme)
        {
            Log.Error($"the first-party theme {id} is not available");

            return null;
        }

        return new LoadedTheme(theme, await ThemeContext.ReadFiles(theme, OpenSource()));
    }

    public static Theme Compose(LoadedTheme loaded, IEnumerable<StyleBuilder> builders)
    {
        return ThemeComposer.MergeOverLegacy(ThemeComposer.Build(ThemeContext.FromBytes(loaded.Theme, loaded.Files), builders));
    }

    public static async Task<IReadOnlyList<string>> Generate(IReadOnlyList<StyleBuilder> builders)
    {
        var written = new List<string>();

        foreach (var theme in (await LoadAll()))
        {
            if (ThemeGenerator.Write(ComposeImported(theme, builders), GetGeneratedPath(theme)))
            {
                written.Add(GetGeneratedPath(theme));
            }
        }

        return written;
    }

    public static async Task<IReadOnlyList<string>> FindStale(IReadOnlyList<StyleBuilder> builders)
    {
        return (await LoadAll())
            .Where(theme => !ThemeGenerator.IsCurrent(ComposeImported(theme, builders), GetGeneratedPath(theme)))
            .Select(GetGeneratedPath)
            .ToList();
    }

    private static IContentSource OpenSource()
    {
        return new FolderContentSource(ProjectSettings.GlobalizePath(ThemeFolder));
    }

    private static Theme ComposeImported(ResolvedTheme theme, IEnumerable<StyleBuilder> builders)
    {
        return ThemeComposer.MergeOverLegacy(ThemeComposer.Build(ThemeContext.FromImported(theme, ThemeFolder), builders));
    }

    private static string GetGeneratedPath(ResolvedTheme theme)
    {
        return $"{GeneratedFolder}/{theme.Id[(theme.Id.IndexOf(':') + 1)..]}.tres";
    }
}
