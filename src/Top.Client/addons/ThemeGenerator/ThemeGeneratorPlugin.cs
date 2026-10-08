#if TOOLS
using System;
using System.Threading.Tasks;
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

    private bool _isGenerationRequested;

    private EditorFileSystem? _fileSystem;

    public ThemeGeneratorPlugin()
    {
        Callable.From(Start).CallDeferred();
    }

    public override void _EnterTree()
    {
        Log.Writer ??= new GodotLogWriter();

        AddToolMenuItem(MenuItemText, Callable.From(Generate));
    }

    public override void _ExitTree()
    {
        RemoveToolMenuItem(MenuItemText);

        if (_fileSystem != null && IsInstanceValid(_fileSystem))
        {
            _fileSystem.FilesystemChanged -= Generate;
        }

        _fileSystem = null;
    }

    private void Start()
    {
        Log.Writer ??= new GodotLogWriter();

        _fileSystem = EditorInterface.Singleton.GetResourceFilesystem();
        _fileSystem.FilesystemChanged += Generate;

        Generate();
    }

    private async void Generate()
    {
        if (_isGenerating)
        {
            _isGenerationRequested = true;

            return;
        }

        _isGenerating = true;

        try
        {
            do
            {
                _isGenerationRequested = false;

                await GenerateOnce();
            }
            while (_isGenerationRequested);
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

    private static async Task GenerateOnce()
    {
        var written = await ThemeLibrary.Generate(StyleCatalog.Builders);

        foreach (var path in written)
        {
            EditorInterface.Singleton.GetResourceFilesystem().UpdateFile(path);

            if (path.EndsWith(".tres", StringComparison.Ordinal))
            {
                ResourceLoader.Load(path, "", ResourceLoader.CacheMode.Replace);
            }
        }

        if (written.Count > 0)
        {
            Log.Info($"Regenerated {string.Join(", ", written)}");
        }
    }
}
#endif
