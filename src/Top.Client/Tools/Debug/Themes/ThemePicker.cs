using System.Collections.Generic;
using Godot;
using Top.Client.Core;
using Top.Client.UI.Theming;

namespace Top.Client.Tools.Debug.Themes;

public partial class ThemePicker : OptionButton
{
    private readonly List<string> _themeIds = [];

    private ActiveTheme _activeTheme = null!;

    private ClientSettings _settings = null!;

    public void Setup(ActiveTheme activeTheme, ClientSettings settings)
    {
        _activeTheme = activeTheme;
        _settings = settings;
    }

    public override async void _Ready()
    {
        ItemSelected += Choose;

        foreach (var theme in await _activeTheme.ListSelectable())
        {
            AddItem(theme.Name);

            _themeIds.Add(theme.Id);
        }

        SelectActiveTheme();
    }

    private async void Choose(long index)
    {
        var id = _themeIds[(int)index];

        Disabled = true;

        if (await _activeTheme.Select(id))
        {
            _settings.ChangeTheme(id);
        }

        SelectActiveTheme();

        Disabled = false;
    }

    private void SelectActiveTheme()
    {
        Selected = _activeTheme.Id is { } id ? _themeIds.IndexOf(id) : -1;
    }
}
