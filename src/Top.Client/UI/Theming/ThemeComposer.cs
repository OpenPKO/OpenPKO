using System.Collections.Generic;
using Godot;

namespace Top.Client.UI.Theming;

public static class ThemeComposer
{
    private const int DefaultFontSize = 14;

    private const string LegacyThemePath = "res://UI/Assets/Default.tres";

    public static Theme Build(ThemeContext context, IEnumerable<StyleBuilder> builders)
    {
        var theme = new Theme
        {
            DefaultFont = context.Get(ThemeRegistry.Body, FontWeight.Regular),
            DefaultFontSize = DefaultFontSize
        };

        foreach (var build in builders)
        {
            build(theme, context);
        }

        return theme;
    }

    public static Theme MergeOverLegacy(Theme built)
    {
        var theme = (Theme)ResourceLoader.Load(LegacyThemePath, "", ResourceLoader.CacheMode.Ignore);

        theme.MergeWith(built);
        theme.DefaultFont = built.DefaultFont;
        theme.DefaultFontSize = built.DefaultFontSize;
        theme.DefaultBaseScale = built.DefaultBaseScale;

        return theme;
    }
}
