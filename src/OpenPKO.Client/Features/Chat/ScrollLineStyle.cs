using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Chat;

public static class ScrollLineStyle
{
    public static readonly StringName Plate = "ScrollLine";

    public static readonly StringName Text = "ScrollLineText";

    private const int FontSize = 15;

    private const int ShadowOffsetX = 0;

    private const int ShadowOffsetY = 1;

    private const int ShadowOutlineSize = 2;

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Plate, PanelType);
        theme.SetStylebox("panel", Plate, StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ScrollLineBackground),
            context.Get(ThemeRegistry.ControlRadius)));

        RichTextLabelStyleFactory.Add(theme, Text, context.Get(ThemeRegistry.ScrollLineText),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), FontSize);
        theme.SetColor("font_shadow_color", Text, context.Get(ThemeRegistry.WorldTextOutline));
        theme.SetConstant("shadow_offset_x", Text, ShadowOffsetX);
        theme.SetConstant("shadow_offset_y", Text, ShadowOffsetY);
        theme.SetConstant("shadow_outline_size", Text, ShadowOutlineSize);
    }
}
