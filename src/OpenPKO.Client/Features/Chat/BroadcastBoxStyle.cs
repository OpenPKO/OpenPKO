using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Chat;

public static class BroadcastBoxStyle
{
    public static readonly StringName Box = "BroadcastBox";

    public static readonly StringName Text = "BroadcastBoxText";

    public static readonly StringName TimerBar = "BroadcastBoxTimerBar";

    private const int FontSize = 15;

    private const int LineHeight = 21;

    private const int ShadowOffsetX = 0;

    private const int ShadowOffsetY = 1;

    private const int ShadowOutlineSize = 2;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.WindowRadius);
        var font = context.Get(ThemeRegistry.Body, FontWeight.Medium);
        var timerBar = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.BroadcastBoxTimer), StyleBoxFactory.SquareCorner);

        timerBar.CornerRadiusBottomLeft = radius;

        theme.SetTypeVariation(Box, PanelContainerType);
        theme.SetStylebox("panel", Box, StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.BroadcastBoxBackground),
            context.Get(ThemeRegistry.BroadcastBoxBorder), context.Get(ThemeRegistry.BorderWidth), radius));

        theme.SetTypeVariation(TimerBar, PanelType);
        theme.SetStylebox("panel", TimerBar, timerBar);

        RichTextLabelStyleFactory.Add(theme, Text, context.Get(ThemeRegistry.BroadcastBoxText), font, FontSize);
        theme.SetConstant("line_separation", Text,
            Mathf.Max(LineHeight - Mathf.RoundToInt(font.GetHeight(FontSize)), 0));
        theme.SetColor("font_shadow_color", Text, context.Get(ThemeRegistry.WorldTextOutline));
        theme.SetConstant("shadow_offset_x", Text, ShadowOffsetX);
        theme.SetConstant("shadow_offset_y", Text, ShadowOffsetY);
        theme.SetConstant("shadow_outline_size", Text, ShadowOutlineSize);
    }
}
