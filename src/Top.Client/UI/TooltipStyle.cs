using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.UI;

public static class TooltipStyle
{
    public static readonly StringName Tooltip = "Tooltip";

    public static readonly StringName Title = "TooltipTitle";

    public static readonly StringName Text = "TooltipText";

    private const int HorizontalContentMargin = Spacing.Space8;

    private const int VerticalContentMargin = Spacing.Space4;

    private const int FontSize = 13;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Tooltip, PanelContainerType);
        theme.SetStylebox("panel", Tooltip, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.ItemTooltipBackground),
            context.Get(ThemeRegistry.ItemTooltipBorder),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.ItemTooltipRadius),
            HorizontalContentMargin,
            VerticalContentMargin));

        LabelStyleFactory.Add(theme, Title, context.Get(ThemeRegistry.HudAccent),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold), FontSize);
        LabelStyleFactory.Add(theme, Text, context.Get(ThemeRegistry.ItemTooltipTextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), FontSize);
    }
}
