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
    public const int MaxVolume = 10;

    private const int DefaultMusicVolume = 5;

    private const int DefaultSoundVolume = MaxVolume;

    private readonly string _path;

    private readonly HashSet<MapLayer> _mapLayers = [.. Enum.GetValues<MapLayer>()];

    private readonly HashSet<int> _filteredItemIds = [];

    private readonly HashSet<string> _questAutoPinServers = [];

    // TODO: Move the pinned quests from the client settings to the storage.
    private readonly List<PinnedQuests> _pinnedQuests = [];

    private string? _savedLanguageId;

    public ClientSettings(string path)
    {
        _path = path;

        Read();
    }

    public event Action? MountsShownChanged;

    public event Action? VolumesChanged;

    public string ThemeId { get; private set; } = ThemeLibrary.NavyId;

    public bool AreMountsShown { get; private set; } = true;

    public int MusicVolume { get; private set; } = DefaultMusicVolume;

    public int SoundVolume { get; private set; } = DefaultSoundVolume;

    public string LanguageId => _savedLanguageId ?? OS.GetLocaleLanguage();

    public IReadOnlySet<MapLayer> MapLayers => _mapLayers;

    public IReadOnlySet<int> FilteredItemIds => _filteredItemIds;

    // TODO: Move the chat panel size from the client settings to the storage.
    public Vector2I? ChatPanelSize { get; private set; }

    public bool IsQuestAutoPinOn(string serverAddress)
    {
        return _questAutoPinServers.Contains(serverAddress);
    }

    public IReadOnlyList<int> FindPinnedQuestIds(string serverAddress, string characterName)
    {
        return _pinnedQuests.Find(pinned => pinned.ServerAddress == serverAddress
                                            && pinned.CharacterName == characterName)?.QuestIds ?? [];
    }

    public void ChangeQuestAutoPin(string serverAddress, bool isOn)
    {
        if (isOn)
        {
            _questAutoPinServers.Add(serverAddress);
        }
        else
        {
            _questAutoPinServers.Remove(serverAddress);
        }

        Save();
    }

    public void ChangePinnedQuestIds(string serverAddress, string characterName, IReadOnlyList<int> questIds)
    {
        _pinnedQuests.RemoveAll(pinned => pinned.ServerAddress == serverAddress
                                          && pinned.CharacterName == characterName);

        if (questIds.Count > 0)
        {
            _pinnedQuests.Add(new PinnedQuests(serverAddress, characterName, [.. questIds]));
        }

        Save();
    }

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

    public void ChangeMountsShown(bool areMountsShown)
    {
        if (areMountsShown == AreMountsShown)
        {
            return;
        }

        AreMountsShown = areMountsShown;

        Save();
        MountsShownChanged?.Invoke();
    }

    public void ChangeMusicVolume(int volume)
    {
        ChangeVolumes(ClampVolume(volume), SoundVolume);
    }

    public void ChangeSoundVolume(int volume)
    {
        ChangeVolumes(MusicVolume, ClampVolume(volume));
    }

    public void ChangeChatPanelSize(Vector2I size)
    {
        ChatPanelSize = size;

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
            JsonFile.Write(_path, new SavedSettings(ThemeId, _savedLanguageId, [.. _mapLayers], [.. _filteredItemIds],
                [.. _questAutoPinServers], [.. _pinnedQuests],
                ChatPanelSize is { } chatPanelSize ? new SavedSize(chatPanelSize.X, chatPanelSize.Y) : null,
                AreMountsShown, MusicVolume, SoundVolume));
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

            if (saved?.QuestAutoPinServers is { } questAutoPinServers)
            {
                _questAutoPinServers.UnionWith(questAutoPinServers);
            }

            if (saved?.PinnedQuests is { } pinnedQuests)
            {
                _pinnedQuests.AddRange(pinnedQuests);
            }

            if (saved?.ChatPanelSize is { } chatPanelSize)
            {
                ChatPanelSize = new Vector2I(chatPanelSize.Width, chatPanelSize.Height);
            }

            if (saved?.AreMountsShown is { } areMountsShown)
            {
                AreMountsShown = areMountsShown;
            }

            if (saved?.MusicVolume is { } musicVolume)
            {
                MusicVolume = ClampVolume(musicVolume);
            }

            if (saved?.SoundVolume is { } soundVolume)
            {
                SoundVolume = ClampVolume(soundVolume);
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            Log.Error($"{_path} did not read, starting with the default settings", exception);
        }
    }

    private void ChangeVolumes(int musicVolume, int soundVolume)
    {
        if (musicVolume == MusicVolume && soundVolume == SoundVolume)
        {
            return;
        }

        MusicVolume = musicVolume;
        SoundVolume = soundVolume;

        Save();
        VolumesChanged?.Invoke();
    }

    private static int ClampVolume(int volume)
    {
        return Math.Clamp(volume, 0, MaxVolume);
    }

    private record SavedSettings(string? ThemeId, string? LanguageId, IReadOnlyList<MapLayer>? MapLayers,
        IReadOnlyList<int>? FilteredItemIds, IReadOnlyList<string>? QuestAutoPinServers,
        IReadOnlyList<PinnedQuests>? PinnedQuests, SavedSize? ChatPanelSize, bool? AreMountsShown,
        int? MusicVolume, int? SoundVolume);

    private record SavedSize(int Width, int Height);

    private record PinnedQuests(string ServerAddress, string CharacterName, IReadOnlyList<int> QuestIds);
}
