using System.Collections.Generic;
using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Inventory;

public static class ItemCellStyle
{
    public static readonly StringName Cell = "ItemCell";

    public static readonly StringName Cooldown = "ItemCellCooldown";

    public static readonly StringName Count = "ItemCellCount";

    public static readonly StringName DropRing = "ItemCellDropRing";

    public static readonly StringName BlockedOverlayColorName = "blocked_overlay_color";

    public static readonly StringName BlockedOverlayLineWidthName = "blocked_overlay_line_width";

    public static readonly StringName BlockedOverlayLinePeriodName = "blocked_overlay_line_period";

    public static readonly StringName SlotIconColorName = "slot_icon_color";

    public static readonly StringName FadedTintName = "faded_tint";

    public static readonly StringName IconExpiredColorName = "icon_expired_color";

    public static readonly IReadOnlyDictionary<ColorKey, StringName> MarkColorNames =
        new Dictionary<ColorKey, StringName>
        {
            [ThemeRegistry.RarityGreen] = "mark_green_color",
            [ThemeRegistry.RarityPurple] = "mark_purple_color",
            [ThemeRegistry.RarityRedOrange] = "mark_red_orange_color",
            [ThemeRegistry.RarityGold] = "mark_gold_color"
        };

    public static readonly StringName MarkBorderName = "mark_border";

    public static readonly StringName MarkGlowName = "mark_glow";

    private const int CountFontSize = 12;

    private const int BlockedOverlayLineWidth = 4;

    private const int BlockedOverlayLinePeriod = 9;

    private const int MarkGlowWidth = 8;

    private const float MarkBorderAlpha = 0.733f;

    private const float MarkGlowAlpha = 0.125f;

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = (int)context.Get(ThemeRegistry.ItemCellRadius);
        var borderWidth = (int)context.Get(ThemeRegistry.BorderWidth);

        theme.SetTypeVariation(Cell, PanelType);
        theme.SetStylebox("panel", Cell, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.ItemCellBackground),
            context.Get(ThemeRegistry.ItemCellBorder),
            borderWidth,
            radius));
        theme.SetStylebox(MarkBorderName, Cell, CreateMarkStyleBox(MarkBorderAlpha, borderWidth, radius));
        theme.SetStylebox(MarkGlowName, Cell, CreateMarkGlowStyleBox(radius));
        theme.SetColor(BlockedOverlayColorName, Cell, context.Get(ThemeRegistry.ItemCellOverlayBlocked));
        theme.SetConstant(BlockedOverlayLineWidthName, Cell, BlockedOverlayLineWidth);
        theme.SetConstant(BlockedOverlayLinePeriodName, Cell, BlockedOverlayLinePeriod);
        theme.SetColor(SlotIconColorName, Cell, context.Get(ThemeRegistry.ItemCellSlotIcon));
        theme.SetColor(FadedTintName, Cell, context.Get(ThemeRegistry.ItemCellTintFaded));
        theme.SetColor(IconExpiredColorName, Cell, context.Get(ThemeRegistry.ItemCellIconExpired));

        foreach (var (key, name) in MarkColorNames)
        {
            theme.SetColor(name, Cell, context.Get(key));
        }

        var cooldown = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ItemCellCooldownBackground),
            StyleBoxFactory.SquareCorner);

        cooldown.CornerRadiusBottomLeft = radius - borderWidth;
        cooldown.CornerRadiusBottomRight = radius - borderWidth;

        theme.SetTypeVariation(Cooldown, PanelType);
        theme.SetStylebox("panel", Cooldown, cooldown);

        var countShadow = context.Get(ThemeRegistry.ItemCellCountShadow);

        theme.SetTypeVariation(Count, LabelType);
        theme.SetColor("font_color", Count, context.Get(ThemeRegistry.ItemCellCountText));
        theme.SetColor("font_shadow_color", Count, context.Get(ThemeRegistry.ItemCellCountShadowColor));
        theme.SetConstant("shadow_offset_x", Count, (int)countShadow.Offset.X);
        theme.SetConstant("shadow_offset_y", Count, (int)countShadow.Offset.Y);
        theme.SetConstant("shadow_outline_size", Count, countShadow.Size);
        theme.SetFont("font", Count, context.Get(ThemeRegistry.Caps, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Count, CountFontSize);

        var ringWidth = (int)context.Get(ThemeRegistry.FocusRingWidth);
        var ring = FocusStyle.Create(context, radius + ringWidth);

        ring.SetExpandMarginAll(ringWidth);

        theme.SetTypeVariation(DropRing, PanelType);
        theme.SetStylebox("panel", DropRing, ring);
    }

    private static StyleBoxFlat CreateMarkStyleBox(float alpha, int width, int radius)
    {
        var box = new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = new Color(Colors.White, alpha)
        };

        box.SetBorderWidthAll(width);
        box.SetCornerRadiusAll(radius);
        box.SetContentMarginAll(0);

        return box;
    }

    private static StyleBoxFlat CreateMarkGlowStyleBox(int radius)
    {
        var box = CreateMarkStyleBox(MarkGlowAlpha, MarkGlowWidth, radius);

        box.BorderBlend = true;

        return box;
    }
}
