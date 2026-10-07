#if TOOLS
using System;
using Godot;
using Top.Client.Core;
using Top.Client.UI.Theming;
using Top.Logging;

namespace Top.Client.Addons.ThemeGenerator;

[Tool]
public partial class ThemeGeneratorPlugin : EditorPlugin
{
    private const string MenuItemText = "Regenerate first-party themes";

    private bool _isGenerating;

    public override void _EnterTree()
    {
        Log.Writer ??= new GodotLogWriter();

        AddToolMenuItem(MenuItemText, Callable.From(Generate));
    }

    public override void _ExitTree()
    {
        RemoveToolMenuItem(MenuItemText);
    }

    private async void Generate()
    {
        if (_isGenerating)
        {
            return;
        }

        _isGenerating = true;

        try
        {
            var written = await ThemeLibrary.Generate(StyleCatalog.Builders);

            foreach (var path in written)
            {
                EditorInterface.Singleton.GetResourceFilesystem().UpdateFile(path);
                ResourceLoader.Load(path, "", ResourceLoader.CacheMode.Replace);
            }

            Log.Info(written.Count == 0
                ? "The first-party theme resources are up to date"
                : $"Regenerated {string.Join(", ", written)}");
        }
        catch (Exception exception)
        {
            Log.Error($"the first-party theme resources did not regenerate: {exception}");
        }
        finally
        {
            _isGenerating = false;
        }
    }
}
#endif
