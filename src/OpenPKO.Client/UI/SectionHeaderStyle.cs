using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class SectionHeaderStyle
{
    public static readonly StringName Header = "SectionHeader";

    private const int FontSize = 11;

    private const int GlyphSpacing = 2;

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Header, LabelType);
        theme.SetColor("font_color", Header, context.Get(ThemeRegistry.TextLabel));
        theme.SetFont("font", Header, context.Get(ThemeRegistry.Caps, FontWeight.Bold, GlyphSpacing));
        theme.SetFontSize("font_size", Header, FontSize);
    }
}
