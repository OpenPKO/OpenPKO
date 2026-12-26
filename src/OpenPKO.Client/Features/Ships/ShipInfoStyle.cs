using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Ships;

public static class ShipInfoStyle
{
    public static readonly StringName Preview = "ShipInfoPreview";

    public static readonly StringName LevelBadge = "ShipInfoLevelBadge";

    public static readonly StringName LevelBadgeText = "ShipInfoLevelBadgeText";

    public static readonly StringName StatKey = "ShipInfoStatKey";

    public static readonly StringName StatValue = "ShipInfoStatValue";

    private const int LevelBadgeFontSize = 13;

    private const int LevelBadgeGlyphSpacing = 1;

    private const int LevelBadgeHorizontalMargin = Spacing.Space8;

    private const int LevelBadgeVerticalMargin = Spacing.Space2;

    private const int StatFontSize = 13;

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Preview, PanelType);
        theme.SetStylebox("panel", Preview, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.InventoryCharacterPreviewBackground),
            context.Get(ThemeRegistry.WindowRadius)));

        theme.SetTypeVariation(LevelBadge, PanelContainerType);
        theme.SetStylebox("panel", LevelBadge, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.WindowHeaderBackground), context.Get(ThemeRegistry.ControlRadius),
            LevelBadgeHorizontalMargin, LevelBadgeVerticalMargin));

        LabelStyleFactory.Add(theme, LevelBadgeText, context.Get(ThemeRegistry.TextLabel),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, LevelBadgeGlyphSpacing), LevelBadgeFontSize);
        LabelStyleFactory.Add(theme, StatKey, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), StatFontSize);
        LabelStyleFactory.Add(theme, StatValue, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), StatFontSize);
    }
}
