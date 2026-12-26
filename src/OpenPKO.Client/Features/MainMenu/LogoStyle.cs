using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.MainMenu;

public static class LogoStyle
{
    public static readonly StringName Title = "LogoTitle";

    public static readonly StringName SmallTitle = "SmallLogoTitle";

    public static readonly StringName Caption = "LogoCaption";

    public static readonly StringName SmallCaption = "SmallLogoCaption";

    private const int TitleFontSize = 116;

    private const int SmallTitleFontSize = 44;

    private const int CaptionFontSize = 16;

    private const int CaptionGlyphSpacing = 7;

    private const int SmallCaptionFontSize = 12;

    private const int SmallCaptionGlyphSpacing = 5;

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        var text = context.Get(ThemeRegistry.SceneTextPrimary);

        theme.SetTypeVariation(Title, LabelType);
        theme.SetColor("font_color", Title, text);
        theme.SetFont("font", Title, context.Get(ThemeRegistry.Display, FontWeight.ExtraBold));
        theme.SetFontSize("font_size", Title, TitleFontSize);
        SceneTextStyle.SetShadow(theme, context, Title);

        theme.SetTypeVariation(SmallTitle, Title);
        theme.SetFontSize("font_size", SmallTitle, SmallTitleFontSize);

        theme.SetTypeVariation(Caption, LabelType);
        theme.SetColor("font_color", Caption, text);
        theme.SetFont("font", Caption, context.Get(ThemeRegistry.Body, FontWeight.Bold, CaptionGlyphSpacing));
        theme.SetFontSize("font_size", Caption, CaptionFontSize);
        SceneTextStyle.SetShadow(theme, context, Caption);

        theme.SetTypeVariation(SmallCaption, Caption);
        theme.SetFont("font", SmallCaption,
            context.Get(ThemeRegistry.Body, FontWeight.Bold, SmallCaptionGlyphSpacing));
        theme.SetFontSize("font_size", SmallCaption, SmallCaptionFontSize);
    }
}
