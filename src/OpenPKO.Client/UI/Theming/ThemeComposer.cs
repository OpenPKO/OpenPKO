using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.UI.Theming;

public static class ThemeComposer
{
    private const int DefaultFontSize = 14;

    private const float BorderAntiAliasingSize = 0.5f;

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

        SetBorderAntiAliasing(theme);

        return theme;
    }

    private static void SetBorderAntiAliasing(Theme theme)
    {
        foreach (var themeType in theme.GetStyleboxTypeList())
        {
            foreach (var name in theme.GetStyleboxList(themeType))
            {
                if (theme.GetStylebox(name, themeType) is StyleBoxFlat box && HasBorder(box))
                {
                    box.AntiAliasingSize = BorderAntiAliasingSize;
                }
            }
        }
    }

    private static bool HasBorder(StyleBoxFlat box)
    {
        return box.BorderWidthLeft > 0 || box.BorderWidthTop > 0 || box.BorderWidthRight > 0
               || box.BorderWidthBottom > 0;
    }
}
