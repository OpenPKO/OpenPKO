using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Hud;

public static class HudTipStyle
{
    public static readonly StringName Tip = "HudTip";

    public static readonly StringName Text = "HudTipText";

    public static readonly StringName Key = "HudTipKey";

    public static readonly StringName FairyHeader = "HudFairyTipHeader";

    public static readonly StringName FairyStaminaKey = "HudFairyStaminaKey";

    public static readonly StringName FairyGrowthKey = "HudFairyGrowthKey";

    private const int CornerRadius = 4;

    private const int ExpandMargin = 1;

    private const int HorizontalContentMargin = Spacing.Space8;

    private const int VerticalContentMargin = Spacing.Space4;

    private const int FontSize = 13;

    private const int KeyGlyphSpacing = 1;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var box = StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.HudTipBackground),
            context.Get(ThemeRegistry.HudBorder),
            (int)context.Get(ThemeRegistry.BorderWidth),
            CornerRadius,
            HorizontalContentMargin,
            VerticalContentMargin);

        box.SetExpandMarginAll(ExpandMargin);

        theme.SetTypeVariation(Tip, PanelContainerType);
        theme.SetStylebox("panel", Tip, box);

        LabelStyleFactory.Add(theme, Text, context.Get(ThemeRegistry.HudText),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold), FontSize);
        LabelStyleFactory.AddVariant(theme, Key, Text, context.Get(ThemeRegistry.HudTipKeyText),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, KeyGlyphSpacing));
        LabelStyleFactory.AddVariant(theme, FairyHeader, Text, context.Get(ThemeRegistry.HudAccent),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold));
        LabelStyleFactory.AddVariant(theme, FairyStaminaKey, Key, context.Get(ThemeRegistry.HudStamina));
        LabelStyleFactory.AddVariant(theme, FairyGrowthKey, Key, context.Get(ThemeRegistry.HudGrowth));
    }
}
