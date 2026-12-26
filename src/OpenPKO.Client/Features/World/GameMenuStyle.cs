using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.World;

public static class GameMenuStyle
{
    public static readonly StringName ConfirmTitle = "GameMenuConfirmTitle";

    public static readonly StringName ConfirmText = "GameMenuConfirmText";

    private const int TitleFontSize = 42;

    private const int TitleGlyphSpacing = 6;

    private const int TextFontSize = 20;

    private const int TextLineSpacing = 6;

    private const int ShadowOffsetX = 0;

    private const int ShadowOffsetY = 1;

    private const int ShadowOutlineSize = 2;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, ConfirmTitle, context.Get(ThemeRegistry.SceneTextPrimary),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, TitleGlyphSpacing), TitleFontSize);
        SetShadow(theme, context, ConfirmTitle);

        LabelStyleFactory.Add(theme, ConfirmText, context.Get(ThemeRegistry.SceneTextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), TextFontSize);
        theme.SetConstant("line_spacing", ConfirmText, TextLineSpacing);
        SetShadow(theme, context, ConfirmText);
    }

    private static void SetShadow(Theme theme, ThemeContext context, StringName type)
    {
        theme.SetColor("font_shadow_color", type, context.Get(ThemeRegistry.SceneTextShadowColor));
        theme.SetConstant("shadow_offset_x", type, ShadowOffsetX);
        theme.SetConstant("shadow_offset_y", type, ShadowOffsetY);
        theme.SetConstant("shadow_outline_size", type, ShadowOutlineSize);
    }
}
