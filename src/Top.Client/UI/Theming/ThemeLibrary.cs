using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Top.Content;
using Top.Logging;

namespace Top.Client.UI.Theming;

public class ThemeLibrary(IContentSource source)
{
    public const string NavyId = "top:navy";

    private const string ThemeFolder = "res://UI/Theming/Themes";

    private const string SchemaPath = ThemeFolder + "/theme.schema.json";

    private const string BaseThemePath = ThemeFolder + "/base/theme.json";

    private const string GeneratedFolder = "res://UI/Theming/Generated";

    // TODO: this reads res:// with System.IO, so it works only in the source checkout. An exported build keeps res://
    // inside the .pck, so it has no themes, custom cursors or nameplate font. Before the first export, read through an
    // IContentSource on Godot FileAccess and add the theme folders to the export filter.
    public static ThemeLibrary BuiltIn { get; } =
        new ThemeLibrary(new FolderContentSource(ProjectSettings.GlobalizePath(ThemeFolder)));

    public async Task<IReadOnlyList<ResolvedTheme>> LoadAll()
    {
        return await ThemeLoader.Load(source);
    }

    public async Task<LoadedTheme?> Load(string id)
    {
        if ((await LoadAll()).FirstOrDefault(theme => theme.Id == id) is not { } theme)
        {
            Log.Error($"the theme {id} is not available");

            return null;
        }

        return new LoadedTheme(theme, await ThemeContext.ReadFiles(theme, source));
    }

    public static Theme Compose(LoadedTheme loaded, IEnumerable<StyleBuilder> builders)
    {
        return Compose(ThemeContext.FromBytes(loaded.Theme, loaded.Files), builders);
    }

    public static Theme Compose(ThemeContext context, IEnumerable<StyleBuilder> builders)
    {
        return ThemeComposer.Build(context, builders);
    }

    public static async Task<IReadOnlyList<string>> Generate(IReadOnlyList<StyleBuilder> builders)
    {
        var written = new List<string>();

        var baseTheme = await File.ReadAllBytesAsync(ProjectSettings.GlobalizePath(BaseThemePath));

        if (ThemeGenerator.WriteText(ThemeSchema.Generate(baseTheme), SchemaPath))
        {
            written.Add(SchemaPath);
        }

        foreach (var theme in await BuiltIn.LoadAll())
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
        return (await BuiltIn.LoadAll())
            .Where(theme => !ThemeGenerator.IsCurrent(ComposeImported(theme, builders), GetGeneratedPath(theme)))
            .Select(GetGeneratedPath)
            .ToList();
    }

    private static Theme ComposeImported(ResolvedTheme theme, IEnumerable<StyleBuilder> builders)
    {
        return Compose(ThemeContext.FromImported(theme, ThemeFolder), builders);
    }

    private static string GetGeneratedPath(ResolvedTheme theme)
    {
        return $"{GeneratedFolder}/{theme.Id[(theme.Id.IndexOf(':') + 1)..]}.tres";
    }
}
