using System;
using System.IO;
using System.Text.Json;
using Top.Client.UI.Theming;
using Top.Logging;

namespace Top.Client.Core;

public class ClientSettings
{
    private readonly string _path;

    public ClientSettings(string path)
    {
        _path = path;

        Read();
    }

    public string ThemeId { get; private set; } = ThemeLibrary.NavyId;

    public void ChangeTheme(string id)
    {
        ThemeId = id;

        Save();
    }

    private void Save()
    {
        try
        {
            JsonFile.Write(_path, new SavedSettings(ThemeId));
        }
        catch (IOException exception)
        {
            Log.Error($"{_path} did not save", exception);
        }
    }

    private void Read()
    {
        if (!File.Exists(_path))
        {
            return;
        }

        try
        {
            if (JsonFile.Read<SavedSettings>(_path)?.ThemeId is { Length: > 0 } themeId)
            {
                ThemeId = themeId;
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            Log.Error($"{_path} did not read, starting with the default settings", exception);
        }
    }

    private record SavedSettings(string? ThemeId);
}
