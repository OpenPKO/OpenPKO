using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class SceneTextStyle
{
    public static readonly StringName Text = "SceneText";

    public static readonly StringName TitleText = "TitleSceneText";

    public static readonly StringName SecondaryText = "SecondarySceneText";

    public static readonly StringName MonoSecondaryText = "MonoSecondarySceneText";

    public static readonly StringName ErrorText = "ErrorSceneText";

    private const int FontSize = 24;

    private const int TitleFontSize = 60;

    private const int SecondaryFontSize = 18;

    private const int MonoSecondaryFontSize = 15;

    private const int ErrorFontSize = 17;

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Text, LabelType);
        theme.SetColor("font_color", Text, context.Get(ThemeRegistry.SceneTextPrimary));
        theme.SetFont("font", Text, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Text, FontSize);
        SetShadow(theme, context, Text);

        theme.SetTypeVariation(TitleText, Text);
        theme.SetFont("font", TitleText, context.Get(ThemeRegistry.Display, FontWeight.ExtraBold));
        theme.SetFontSize("font_size", TitleText, TitleFontSize);

        theme.SetTypeVariation(SecondaryText, Text);
        theme.SetColor("font_color", SecondaryText, context.Get(ThemeRegistry.SceneTextSecondary));
        theme.SetFontSize("font_size", SecondaryText, SecondaryFontSize);

        theme.SetTypeVariation(MonoSecondaryText, SecondaryText);
        theme.SetFont("font", MonoSecondaryText, context.Get(ThemeRegistry.Mono, FontWeight.Medium));
        theme.SetFontSize("font_size", MonoSecondaryText, MonoSecondaryFontSize);

        theme.SetTypeVariation(ErrorText, Text);
        theme.SetColor("font_color", ErrorText, context.Get(ThemeRegistry.SceneTextError));
        theme.SetFontSize("font_size", ErrorText, ErrorFontSize);
        SetSmallShadow(theme, context, ErrorText);
    }

    public static void SetShadow(Theme theme, ThemeContext context, StringName type)
    {
        SetShadow(theme, type, context.Get(ThemeRegistry.SceneTextShadowColor),
            context.Get(ThemeRegistry.SceneTextShadow));
    }

    public static void SetSmallShadow(Theme theme, ThemeContext context, StringName type)
    {
        SetShadow(theme, type, context.Get(ThemeRegistry.SceneTextSmallShadowColor),
            context.Get(ThemeRegistry.SceneTextSmallShadow));
    }

    private static void SetShadow(Theme theme, StringName type, Color color, ThemeShadow shadow)
    {
        theme.SetColor("font_shadow_color", type, color);
        theme.SetConstant("shadow_offset_x", type, (int)shadow.Offset.X);
        theme.SetConstant("shadow_offset_y", type, (int)shadow.Offset.Y);
        theme.SetConstant("shadow_outline_size", type, shadow.Size);
    }
}
