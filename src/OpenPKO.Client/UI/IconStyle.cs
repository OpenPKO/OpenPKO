using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class IconStyle
{
    public static readonly StringName Icon = "Icon";

    private const string FontPath = "res://UI/Assets/Fonts/MaterialSymbolsRounded.woff2";

    private const int FontSize = 24;

    private static readonly StringName LabelType = "Label";

    public static Font Font => GD.Load<FontFile>(FontPath);

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Icon, LabelType);
        theme.SetFont("font", Icon, Font);
        theme.SetFontSize("font_size", Icon, FontSize);
    }
}
