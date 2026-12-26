using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Settings;

public partial class InterfaceTab : SettingsTab
{
    private const string UiScalePercentKey = "settings.ui-scale.percent";

    private const string UiScaleAutoKey = "settings.ui-scale.auto";

    private static readonly UiScale[] UiScales = Enum.GetValues<UiScale>();

    private readonly List<string> _themeIds = [];

    private List<string> _languageIds = [];

    private ClientSettings _settings = null!;

    private MainWindow _mainWindow = null!;

    private Window _window = null!;

    private ActiveTheme _activeTheme = null!;

    private Localizer _localizer = null!;

    [Export] public Dropdown ThemeDropdown { get; set; } = null!;

    [Export] public Dropdown LanguageDropdown { get; set; } = null!;

    [Export] public Dropdown UiScaleDropdown { get; set; } = null!;

    public void Setup(ClientSettings settings, MainWindow mainWindow, ActiveTheme activeTheme, Localizer localizer)
    {
        _settings = settings;
        _mainWindow = mainWindow;
        _activeTheme = activeTheme;
        _localizer = localizer;
    }

    public override void _EnterTree()
    {
        _activeTheme.Changed += SelectActiveTheme;
        _localizer.LanguageChanged += SelectCurrentLanguage;
        _window = GetWindow();
        _window.SizeChanged += UpdateUiScaleDropdown;
        _settings.UiScaleChanged += UpdateUiScaleDropdown;
        _mainWindow.UiScaleChanged += UpdateUiScaleDropdown;
        _localizer.LanguageChanged += UpdateUiScaleDropdown;
    }

    public override void _ExitTree()
    {
        _window.SizeChanged -= UpdateUiScaleDropdown;
        _settings.UiScaleChanged -= UpdateUiScaleDropdown;
        _mainWindow.UiScaleChanged -= UpdateUiScaleDropdown;
        _localizer.LanguageChanged -= UpdateUiScaleDropdown;
        _activeTheme.Changed -= SelectActiveTheme;
        _localizer.LanguageChanged -= SelectCurrentLanguage;
    }

    public override async void _Ready()
    {
        ThemeDropdown.ItemSelected += index => _ = ChangeTheme(_themeIds[index]);
        LanguageDropdown.ItemSelected += index => ChangeLanguage(_languageIds[index]);
        UiScaleDropdown.ItemSelected += index => _settings.ChangeUiScale(UiScales[index]);

        _languageIds = _localizer.ListLanguages().ToList();
        LanguageDropdown.SetItems(_languageIds.Select(GetLanguageName).ToList());
        SelectCurrentLanguage();
        UpdateUiScaleDropdown();

        var themes = await _activeTheme.ListSelectable();

        if (!IsInstanceValid(this))
        {
            return;
        }

        _themeIds.AddRange(themes.Select(theme => theme.Id));
        ThemeDropdown.SetItems(themes.Select(theme => theme.Name).ToList());
        SelectActiveTheme();
    }

    public override void ResetToDefaults()
    {
        _settings.ResetTheme();
        _settings.ResetLanguage();
        _settings.ResetUiScale();

        _ = ApplyTheme(_settings.ThemeId);
        ApplyLanguage(_settings.LanguageId);
    }

    private async Task ChangeTheme(string id)
    {
        if (await ApplyTheme(id))
        {
            _settings.ChangeTheme(id);
        }
    }

    private async Task<bool> ApplyTheme(string id)
    {
        ThemeDropdown.Disabled = true;

        var isApplied = await _activeTheme.Select(id);

        if (IsInstanceValid(this))
        {
            SelectActiveTheme();

            ThemeDropdown.Disabled = false;
        }

        return isApplied;
    }

    private void ChangeLanguage(string id)
    {
        ApplyLanguage(id);
        _settings.ChangeLanguage(id);
    }

    private void ApplyLanguage(string id)
    {
        _localizer.Select(id);

        SelectCurrentLanguage();
    }

    private void UpdateUiScaleDropdown()
    {
        UiScaleDropdown.SetItems([.. UiScales.Select(GetUiScaleText)]);

        for (var index = 0; index < UiScales.Length; index++)
        {
            UiScaleDropdown.SetItemDisabled(index, !_mainWindow.FitsWindow(UiScales[index]));
        }

        UiScaleDropdown.Select(Array.IndexOf(UiScales,
            _settings.UiScale == UiScale.Auto ? UiScale.Auto : _mainWindow.UiScale));
    }

    private string GetUiScaleText(UiScale scale)
    {
        var percent = scale == UiScale.Auto ? _mainWindow.AutoUiScale.ToPercent() : scale.ToPercent();

        return _localizer.Text(scale == UiScale.Auto ? UiScaleAutoKey : UiScalePercentKey,
            new Dictionary<string, object> { ["percent"] = percent });
    }

    private void SelectActiveTheme()
    {
        ThemeDropdown.Select(_activeTheme.Id is { } id ? _themeIds.IndexOf(id) : -1);
    }

    private void SelectCurrentLanguage()
    {
        LanguageDropdown.Select(_languageIds.FindIndex(id =>
            string.Equals(id, _localizer.LanguageId, StringComparison.OrdinalIgnoreCase)));
    }

    private static string GetLanguageName(string languageId)
    {
        try
        {
            var culture = CultureInfo.GetCultureInfo(languageId);

            return culture.TextInfo.ToUpper(culture.NativeName[0]) + culture.NativeName[1..];
        }
        catch (CultureNotFoundException)
        {
            return languageId;
        }
    }
}
