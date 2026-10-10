using System.Collections.Generic;
using Godot;

namespace Top.Client.UI.Theming;

public static class ThemeComposer
{
    private const int DefaultFontSize = 14;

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
}
