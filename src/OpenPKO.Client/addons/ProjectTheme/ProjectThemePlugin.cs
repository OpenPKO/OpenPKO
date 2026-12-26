#if TOOLS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Logging;

namespace OpenPKO.Client.Addons.ProjectTheme;

[Tool]
public partial class ProjectThemePlugin : EditorPlugin
{
    private bool _isApplying;

    private bool _isApplyRequested;

    private IReadOnlyList<ThemeFile> _themeFiles = [];

    private EditorFileSystem? _fileSystem;

    public ProjectThemePlugin()
    {
        Callable.From(Start).CallDeferred();
    }

    public override void _ExitTree()
    {
        if (_fileSystem != null && IsInstanceValid(_fileSystem))
        {
            _fileSystem.FilesystemChanged -= Apply;
        }

        _fileSystem = null;
    }

    private void Start()
    {
        Log.Writer ??= new GodotLogWriter();

        _fileSystem = EditorInterface.Singleton.GetResourceFilesystem();
        _fileSystem.FilesystemChanged += Apply;

        Apply();
    }

    private async void Apply()
    {
        if (_isApplying)
        {
            _isApplyRequested = true;

            return;
        }

        _isApplying = true;

        try
        {
            do
            {
                _isApplyRequested = false;

                await ApplyOnce();
            }
            while (_isApplyRequested);
        }
        catch (Exception exception)
        {
            Log.Error($"the project theme did not apply: {exception}");
        }
        finally
        {
            _isApplying = false;
        }
    }

    private async Task ApplyOnce()
    {
        var themeFiles = ReadThemeFiles();

        if (themeFiles.SequenceEqual(_themeFiles))
        {
            return;
        }

        _themeFiles = themeFiles;

        if (ThemeLibrary.WriteSchema())
        {
            _themeFiles = ReadThemeFiles();

            EditorInterface.Singleton.GetResourceFilesystem().UpdateFile(ThemeLibrary.SchemaPath);
            Log.Info($"Regenerated {ThemeLibrary.SchemaPath}");
        }

        if (await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId) is { } navy)
        {
            UI.ProjectTheme.Apply(ThemeLibrary.Compose(navy, StyleCatalog.Builders));
        }
    }

    private static IReadOnlyList<ThemeFile> ReadThemeFiles()
    {
        return Directory
            .EnumerateFiles(ProjectSettings.GlobalizePath(ThemeLibrary.ThemeFolder), "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(path => new FileInfo(path))
            .Select(file => new ThemeFile(file.FullName, file.Length, file.LastWriteTimeUtc))
            .ToList();
    }

    private record ThemeFile(string Path, long Size, DateTime ChangeTime);
}
#endif
