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

    public const string ThemeFolder = "res://UI/Theming/Themes";

    public const string SchemaPath = ThemeFolder + "/theme.schema.json";

    private const string BaseThemePath = ThemeFolder + "/base/theme.json";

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

    public static bool WriteSchema()
    {
        var text = ThemeSchema.Generate(File.ReadAllBytes(ProjectSettings.GlobalizePath(BaseThemePath)));
        var path = ProjectSettings.GlobalizePath(SchemaPath);

        if (File.Exists(path) && File.ReadAllText(path).ReplaceLineEndings("\n") == text)
        {
            return false;
        }

        File.WriteAllText(path, text);

        return true;
    }
}
