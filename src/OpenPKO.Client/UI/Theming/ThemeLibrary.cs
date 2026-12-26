using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Content;
using OpenPKO.Logging;

namespace OpenPKO.Client.UI.Theming;

public class ThemeLibrary(IContentSource source)
{
    public const string NavyId = "top:navy";

    public const string ThemeFolder = "res://UI/Theming/Themes";

    public const string SchemaPath = ThemeFolder + "/theme.schema.json";

    private const string BaseThemePath = ThemeFolder + "/base/theme.json";

    public static ThemeLibrary BuiltIn { get; } = new ThemeLibrary(new ResourceContentSource(ThemeFolder));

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
