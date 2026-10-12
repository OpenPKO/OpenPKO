using System;
using System.IO;
using System.Text.Json;
using Godot;
using Top.Client.UI.Theming;
using Top.Logging;

namespace Top.Client.Core;

public class ClientSettings
{
    private readonly string _path;

    private string? _savedLanguageId;

    public ClientSettings(string path)
    {
        _path = path;

        Read();
    }

    public string ThemeId { get; private set; } = ThemeLibrary.NavyId;

    public string LanguageId => _savedLanguageId ?? OS.GetLocaleLanguage();

    public void ChangeTheme(string id)
    {
        ThemeId = id;

        Save();
    }

    public void ChangeLanguage(string id)
    {
        _savedLanguageId = id;

        Save();
    }

    private void Save()
    {
        try
        {
            JsonFile.Write(_path, new SavedSettings(ThemeId, _savedLanguageId));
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
            var saved = JsonFile.Read<SavedSettings>(_path);

            if (saved?.ThemeId is { Length: > 0 } themeId)
            {
                ThemeId = themeId;
            }

            if (saved?.LanguageId is { Length: > 0 } languageId)
            {
                _savedLanguageId = languageId;
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            Log.Error($"{_path} did not read, starting with the default settings", exception);
        }
    }

    private record SavedSettings(string? ThemeId, string? LanguageId);
}
