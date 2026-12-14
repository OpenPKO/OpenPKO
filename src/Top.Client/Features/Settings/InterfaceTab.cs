using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Top.Client.Core;
using Top.Client.UI;
using Top.Client.UI.Localization;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Settings;

public partial class InterfaceTab : SettingsTab
{
    private readonly List<string> _themeIds = [];

    private List<string> _languageIds = [];

    private ClientSettings _settings = null!;

    private ActiveTheme _activeTheme = null!;

    private Localizer _localizer = null!;

    [Export] public Dropdown ThemeDropdown { get; set; } = null!;

    [Export] public Dropdown LanguageDropdown { get; set; } = null!;

    public void Setup(ClientSettings settings, ActiveTheme activeTheme, Localizer localizer)
    {
        _settings = settings;
        _activeTheme = activeTheme;
        _localizer = localizer;
    }

    public override void _EnterTree()
    {
        _activeTheme.Changed += SelectActiveTheme;
        _localizer.LanguageChanged += SelectCurrentLanguage;
    }

    public override void _ExitTree()
    {
        _activeTheme.Changed -= SelectActiveTheme;
        _localizer.LanguageChanged -= SelectCurrentLanguage;
    }

    public override async void _Ready()
    {
        ThemeDropdown.ItemSelected += index => _ = ChangeTheme(_themeIds[index]);
        LanguageDropdown.ItemSelected += index => ChangeLanguage(_languageIds[index]);

        _languageIds = _localizer.ListLanguages().ToList();
        LanguageDropdown.SetItems(_languageIds.Select(GetLanguageName).ToList());
        SelectCurrentLanguage();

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
