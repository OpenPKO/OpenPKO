using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using Top.Client.Features.Maps.Views;
using Top.Client.UI.Theming;
using Top.Logging;

namespace Top.Client.Core;

public class ClientSettings
{
    private readonly string _path;

    private readonly HashSet<MapLayer> _mapLayers = [.. Enum.GetValues<MapLayer>()];

    private readonly HashSet<int> _filteredItemIds = [];

    private string? _savedLanguageId;

    public ClientSettings(string path)
    {
        _path = path;

        Read();
    }

    public string ThemeId { get; private set; } = ThemeLibrary.NavyId;

    public string LanguageId => _savedLanguageId ?? OS.GetLocaleLanguage();

    public IReadOnlySet<MapLayer> MapLayers => _mapLayers;

    public IReadOnlySet<int> FilteredItemIds => _filteredItemIds;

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

    public void AddMapLayer(MapLayer layer)
    {
        _mapLayers.Add(layer);

        Save();
    }

    public void RemoveMapLayer(MapLayer layer)
    {
        _mapLayers.Remove(layer);

        Save();
    }

    public void AddFilteredItem(int itemId)
    {
        _filteredItemIds.Add(itemId);

        Save();
    }

    public void RemoveFilteredItem(int itemId)
    {
        _filteredItemIds.Remove(itemId);

        Save();
    }

    private void Save()
    {
        try
        {
            JsonFile.Write(_path, new SavedSettings(ThemeId, _savedLanguageId, [.. _mapLayers], [.. _filteredItemIds]));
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

            if (saved?.MapLayers is { } mapLayers)
            {
                _mapLayers.Clear();
                _mapLayers.UnionWith(mapLayers);
            }

            if (saved?.FilteredItemIds is { } filteredItemIds)
            {
                _filteredItemIds.UnionWith(filteredItemIds);
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            Log.Error($"{_path} did not read, starting with the default settings", exception);
        }
    }

    private record SavedSettings(string? ThemeId, string? LanguageId, IReadOnlyList<MapLayer>? MapLayers,
        IReadOnlyList<int>? FilteredItemIds);
}
