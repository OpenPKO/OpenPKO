using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Core;
using Top.Client.UI.Localization;

namespace Top.Client.Tools.Debug.Languages;

public partial class LanguagePicker : OptionButton
{
    private List<string> _languageIds = [];

    private Localizer _localizer = null!;

    private ClientSettings _settings = null!;

    public void Setup(Localizer localizer, ClientSettings settings)
    {
        _localizer = localizer;
        _settings = settings;
    }

    public override void _Ready()
    {
        ItemSelected += Choose;

        _languageIds = _localizer.ListLanguages().ToList();

        foreach (var id in _languageIds)
        {
            AddItem(id);
        }

        SelectCurrentLanguage();
    }

    private void Choose(long index)
    {
        var id = _languageIds[(int)index];

        _localizer.Select(id);
        _settings.ChangeLanguage(id);

        SelectCurrentLanguage();
    }

    private void SelectCurrentLanguage()
    {
        Selected = _languageIds.FindIndex(id => string.Equals(id, _localizer.LanguageId, StringComparison.OrdinalIgnoreCase));
    }
}
