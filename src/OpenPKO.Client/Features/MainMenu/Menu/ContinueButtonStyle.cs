using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.MainMenu.Menu;

public static class ContinueButtonStyle
{
    public static readonly StringName Icon = "ContinueButtonIcon";

    public static readonly StringName Caption = "ContinueButtonCaption";

    public static readonly StringName Detail = "ContinueButtonDetail";

    private const int IconFontSize = 30;

    private const int CaptionFontSize = 24;

    private const int CaptionGlyphSpacing = 3;

    private const int DetailFontSize = 18;

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        var text = context.Get(ThemeRegistry.TextOnAccent);

        theme.SetTypeVariation(Icon, IconStyle.Icon);
        theme.SetColor("font_color", Icon, text);
        theme.SetFontSize("font_size", Icon, IconFontSize);

        theme.SetTypeVariation(Caption, LabelType);
        theme.SetColor("font_color", Caption, text);
        theme.SetFont("font", Caption, context.Get(ThemeRegistry.Caps, FontWeight.Bold, CaptionGlyphSpacing));
        theme.SetFontSize("font_size", Caption, CaptionFontSize);

        theme.SetTypeVariation(Detail, LabelType);
        theme.SetColor("font_color", Detail, text);
        theme.SetFont("font", Detail, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Detail, DetailFontSize);
    }
}
