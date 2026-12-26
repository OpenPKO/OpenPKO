using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class TooltipStyle
{
    public static readonly StringName Tooltip = "Tooltip";

    public static readonly StringName Title = "TooltipTitle";

    public static readonly StringName Text = "TooltipText";

    private const int HorizontalContentMargin = Spacing.Space8;

    private const int VerticalContentMargin = Spacing.Space4;

    private const int FontSize = 13;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName TooltipPanelType = "TooltipPanel";

    private static readonly StringName TooltipLabelType = "TooltipLabel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var panel = StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.ItemTooltipBackground),
            context.Get(ThemeRegistry.ItemTooltipBorder),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.ItemTooltipRadius),
            HorizontalContentMargin,
            VerticalContentMargin);
        var textColor = context.Get(ThemeRegistry.ItemTooltipTextPrimary);
        var textFont = context.Get(ThemeRegistry.Body, FontWeight.Medium);

        theme.SetTypeVariation(Tooltip, PanelContainerType);
        theme.SetStylebox("panel", Tooltip, panel);

        LabelStyleFactory.Add(theme, Title, context.Get(ThemeRegistry.HudAccent),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold), FontSize);
        LabelStyleFactory.Add(theme, Text, textColor, textFont, FontSize);

        theme.SetStylebox("panel", TooltipPanelType, panel);
        theme.SetColor("font_color", TooltipLabelType, textColor);
        theme.SetFont("font", TooltipLabelType, textFont);
        theme.SetFontSize("font_size", TooltipLabelType, FontSize);
    }
}
