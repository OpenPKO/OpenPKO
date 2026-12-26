using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Core;

public class ClientSettings
{
    public const WindowMode DefaultWindowMode = WindowMode.Windowed;

    public const int MaxVolume = 10;

    private const int DefaultMusicVolume = 5;

    private const int DefaultSoundVolume = MaxVolume;

    public static readonly IReadOnlyList<int> RenderScales = [50, 55, 60, 65, 70, 75, 80, 85, 90, 95, 100];

    private readonly Setting<string> _themeId;

    private readonly Setting<string?> _languageId;

    private readonly Setting<bool> _areMountsShown;

    private readonly Setting<int> _musicVolume;

    private readonly Setting<int> _soundVolume;

    private readonly Setting<bool> _isBackgroundAudioOn;

    private readonly Setting<HashSet<MapLayer>> _mapLayers;

    private readonly Setting<HashSet<int>> _filteredItemIds;

    private readonly Setting<HashSet<string>> _questAutoPinServers;

    // TODO: Move the pinned quests from the client settings to the storage.
    private readonly Setting<List<PinnedQuests>> _pinnedQuests;

    // TODO: Move the chat panel size from the client settings to the storage.
    private readonly Setting<SavedSize?> _chatPanelSize;

    private readonly Setting<SavedSize?> _windowSize;

    private readonly Setting<WindowMode> _windowMode;

    private readonly Setting<bool> _isVsyncOn;

    private readonly Setting<FpsLimit> _fpsLimit;

    private readonly Setting<BackgroundFpsLimit> _backgroundFpsLimit;

    private readonly Setting<int?> _displayIndex;

    private readonly Setting<AntiAliasing?> _antiAliasing;

    private readonly Setting<int?> _renderScale;

    private readonly Setting<ShadowQuality?> _shadowQuality;

    private readonly Setting<UiScale> _uiScale;

    public ClientSettings(string path)
    {
        var file = new SettingsFile(path);

        _themeId = file.Read("ThemeId", () => ThemeLibrary.NavyId);
        _languageId = file.Read("LanguageId", () => (string?)null);
        _areMountsShown = file.Read("AreMountsShown", () => true);
        _musicVolume = file.Read("MusicVolume", () => DefaultMusicVolume);
        _soundVolume = file.Read("SoundVolume", () => DefaultSoundVolume);
        _isBackgroundAudioOn = file.Read("IsBackgroundAudioOn", () => true);
        _mapLayers = file.Read("MapLayers", () => new HashSet<MapLayer>(Enum.GetValues<MapLayer>()));
        _filteredItemIds = file.Read("FilteredItemIds", () => new HashSet<int>());
        _questAutoPinServers = file.Read("QuestAutoPinServers", () => new HashSet<string>());
        _pinnedQuests = file.Read("PinnedQuests", () => new List<PinnedQuests>());
        _chatPanelSize = file.Read("ChatPanelSize", () => (SavedSize?)null);
        _windowSize = file.Read("WindowSize", () => (SavedSize?)null);
        _windowMode = file.Read("WindowMode", () => DefaultWindowMode);
        _isVsyncOn = file.Read("IsVsyncOn", () => true);
        _fpsLimit = file.Read("FpsLimit", () => FpsLimit.None);
        _backgroundFpsLimit = file.Read("BackgroundFpsLimit", () => BackgroundFpsLimit.Fps30);
        _displayIndex = file.Read("Display", () => (int?)null);
        _antiAliasing = file.Read("AntiAliasing", () => (AntiAliasing?)null);
        _renderScale = file.Read("RenderScale", () => (int?)null);
        _shadowQuality = file.Read("ShadowQuality", () => (ShadowQuality?)null);
        _uiScale = file.Read("UiScale", () => UiScale.Auto);
    }

    public event Action? MountsShownChanged
    {
        add => _areMountsShown.Changed += value;
        remove => _areMountsShown.Changed -= value;
    }

    public event Action? VolumesChanged
    {
        add
        {
            _musicVolume.Changed += value;
            _soundVolume.Changed += value;
        }
        remove
        {
            _musicVolume.Changed -= value;
            _soundVolume.Changed -= value;
        }
    }

    public event Action? BackgroundAudioChanged
    {
        add => _isBackgroundAudioOn.Changed += value;
        remove => _isBackgroundAudioOn.Changed -= value;
    }

    public event Action? WindowSizeChanged
    {
        add => _windowSize.Changed += value;
        remove => _windowSize.Changed -= value;
    }

    public event Action? DisplayChanged
    {
        add => _displayIndex.Changed += value;
        remove => _displayIndex.Changed -= value;
    }

    public event Action? AntiAliasingChanged
    {
        add => _antiAliasing.Changed += value;
        remove => _antiAliasing.Changed -= value;
    }

    public event Action? RenderScaleChanged
    {
        add => _renderScale.Changed += value;
        remove => _renderScale.Changed -= value;
    }

    public event Action? ShadowQualityChanged
    {
        add => _shadowQuality.Changed += value;
        remove => _shadowQuality.Changed -= value;
    }

    public event Action? UiScaleChanged
    {
        add => _uiScale.Changed += value;
        remove => _uiScale.Changed -= value;
    }

    public event Action? VsyncChanged
    {
        add => _isVsyncOn.Changed += value;
        remove => _isVsyncOn.Changed -= value;
    }

    public event Action? FpsLimitChanged
    {
        add => _fpsLimit.Changed += value;
        remove => _fpsLimit.Changed -= value;
    }

    public event Action? BackgroundFpsLimitChanged
    {
        add => _backgroundFpsLimit.Changed += value;
        remove => _backgroundFpsLimit.Changed -= value;
    }

    public string ThemeId => _themeId.Value;

    public bool AreMountsShown => _areMountsShown.Value;

    public int MusicVolume => ClampVolume(_musicVolume.Value);

    public int SoundVolume => ClampVolume(_soundVolume.Value);

    public bool IsBackgroundAudioOn => _isBackgroundAudioOn.Value;

    public string LanguageId => _languageId.Value ?? OS.GetLocaleLanguage();

    public IReadOnlySet<MapLayer> MapLayers => _mapLayers.Value;

    public IReadOnlySet<int> FilteredItemIds => _filteredItemIds.Value;

    public Vector2I? ChatPanelSize => _chatPanelSize.Value?.ToVector2I();

    public Vector2I? WindowSize => _windowSize.Value?.ToVector2I();

    public WindowMode WindowMode => _windowMode.Value;

    public bool IsVsyncOn => _isVsyncOn.Value;

    public FpsLimit FpsLimit => _fpsLimit.Value;

    public BackgroundFpsLimit BackgroundFpsLimit => _backgroundFpsLimit.Value;

    public int? DisplayIndex => _displayIndex.Value;

    public AntiAliasing AntiAliasing => _antiAliasing.Value ?? DefaultGraphics.AntiAliasing;

    public int RenderScale => _renderScale.Value is { } percent && RenderScales.Contains(percent)
        ? percent
        : DefaultGraphics.RenderScale;

    public ShadowQuality ShadowQuality => _shadowQuality.Value ?? DefaultGraphics.ShadowQuality;

    public UiScale UiScale => _uiScale.Value;

    private static GraphicsSettings DefaultGraphics =>
        GraphicsSettings.GetDefault(RenderingServer.GetVideoAdapterType());

    public bool IsQuestAutoPinOn(string serverAddress)
    {
        return !_questAutoPinServers.Value.Contains(serverAddress);
    }

    public IReadOnlyList<int> FindPinnedQuestIds(string serverAddress, string characterName)
    {
        return _pinnedQuests.Value.Find(pinned => pinned.ServerAddress == serverAddress
                                                  && pinned.CharacterName == characterName)?.QuestIds ?? [];
    }

    public void ChangeQuestAutoPin(string serverAddress, bool isOn)
    {
        if (isOn)
        {
            _questAutoPinServers.Change(servers => servers.Remove(serverAddress));
        }
        else
        {
            _questAutoPinServers.Change(servers => servers.Add(serverAddress));
        }
    }

    public void ChangePinnedQuestIds(string serverAddress, string characterName, IReadOnlyList<int> questIds)
    {
        _pinnedQuests.Change(pinnedQuests =>
        {
            pinnedQuests.RemoveAll(pinned => pinned.ServerAddress == serverAddress
                                             && pinned.CharacterName == characterName);

            if (questIds.Count > 0)
            {
                pinnedQuests.Add(new PinnedQuests(serverAddress, characterName, [.. questIds]));
            }
        });
    }

    public void ChangeTheme(string id)
    {
        _themeId.Change(id);
    }

    public void ResetTheme()
    {
        _themeId.Reset();
    }

    public void ChangeLanguage(string id)
    {
        _languageId.Change(id);
    }

    public void ResetLanguage()
    {
        _languageId.Reset();
    }

    public void ChangeMountsShown(bool areMountsShown)
    {
        _areMountsShown.Change(areMountsShown);
    }

    public void ResetMountsShown()
    {
        _areMountsShown.Reset();
    }

    public void ChangeMusicVolume(int volume)
    {
        _musicVolume.Change(ClampVolume(volume));
    }

    public void ResetMusicVolume()
    {
        _musicVolume.Reset();
    }

    public void ChangeSoundVolume(int volume)
    {
        _soundVolume.Change(ClampVolume(volume));
    }

    public void ResetSoundVolume()
    {
        _soundVolume.Reset();
    }

    public void ChangeBackgroundAudio(bool isOn)
    {
        _isBackgroundAudioOn.Change(isOn);
    }

    public void ResetBackgroundAudio()
    {
        _isBackgroundAudioOn.Reset();
    }

    public void ChangeShadowQuality(ShadowQuality quality)
    {
        _shadowQuality.Change(quality);
    }

    public void ResetShadowQuality()
    {
        _shadowQuality.Reset();
    }

    public void ChangeChatPanelSize(Vector2I size)
    {
        _chatPanelSize.Change(SavedSize.From(size));
    }

    public void ChangeWindowSize(Vector2I size)
    {
        if (size == WindowSize)
        {
            return;
        }

        _windowSize.Change(SavedSize.From(size));
    }

    public void ResetWindowSize()
    {
        _windowSize.Reset();
    }

    public void ChangeWindowMode(WindowMode mode)
    {
        _windowMode.Change(mode);
    }

    public void ChangeDisplay(int displayIndex)
    {
        _displayIndex.Change(displayIndex);
    }

    public void ResetDisplay()
    {
        _displayIndex.Reset();
    }

    public void ChangeAntiAliasing(AntiAliasing antiAliasing)
    {
        _antiAliasing.Change(antiAliasing);
    }

    public void ResetAntiAliasing()
    {
        _antiAliasing.Reset();
    }

    public void ChangeRenderScale(int percent)
    {
        _renderScale.Change(percent);
    }

    public void ResetRenderScale()
    {
        _renderScale.Reset();
    }

    public void ChangeUiScale(UiScale scale)
    {
        _uiScale.Change(scale);
    }

    public void ResetUiScale()
    {
        _uiScale.Reset();
    }

    public void ChangeVsync(bool isOn)
    {
        _isVsyncOn.Change(isOn);
    }

    public void ResetVsync()
    {
        _isVsyncOn.Reset();
    }

    public void ChangeFpsLimit(FpsLimit limit)
    {
        _fpsLimit.Change(limit);
    }

    public void ResetFpsLimit()
    {
        _fpsLimit.Reset();
    }

    public void ChangeBackgroundFpsLimit(BackgroundFpsLimit limit)
    {
        _backgroundFpsLimit.Change(limit);
    }

    public void ResetBackgroundFpsLimit()
    {
        _backgroundFpsLimit.Reset();
    }

    public void AddMapLayer(MapLayer layer)
    {
        _mapLayers.Change(layers => layers.Add(layer));
    }

    public void RemoveMapLayer(MapLayer layer)
    {
        _mapLayers.Change(layers => layers.Remove(layer));
    }

    public void AddFilteredItem(int itemId)
    {
        _filteredItemIds.Change(itemIds => itemIds.Add(itemId));
    }

    public void RemoveFilteredItem(int itemId)
    {
        _filteredItemIds.Change(itemIds => itemIds.Remove(itemId));
    }

    private static int ClampVolume(int volume)
    {
        return Math.Clamp(volume, 0, MaxVolume);
    }

    private record SavedSize(int Width, int Height)
    {
        public static SavedSize From(Vector2I size)
        {
            return new SavedSize(size.X, size.Y);
        }

        public Vector2I ToVector2I()
        {
            return new Vector2I(Width, Height);
        }
    }

    private record PinnedQuests(string ServerAddress, string CharacterName, IReadOnlyList<int> QuestIds);
}
