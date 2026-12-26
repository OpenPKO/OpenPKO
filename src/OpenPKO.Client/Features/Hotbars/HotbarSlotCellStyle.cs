using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hotbars;

public static class HotbarSlotCellStyle
{
    public static readonly StringName Slot = "HotbarSlotCell";

    public static readonly StringName Border = "HotbarSlotCellBorder";

    public static readonly StringName ArmedBorder = "ArmedHotbarSlotCellBorder";

    public static readonly StringName IconDisabledColorName = "icon_disabled_color";

    public static readonly StringName IconLowSpColorName = "icon_low_sp_color";

    public static readonly StringName IconArmedColorName = "icon_armed_color";

    public static readonly StringName KeyPlate = "HotbarSlotCellKeyPlate";

    public static readonly StringName Key = "HotbarSlotCellKey";

    private const int KeyFontSize = 12;

    private const int KeyPlateMargin = 3;

    private const int KeyPlateCornerRadius = 4;

    private const int ArmedRingWidth = 1;

    private const int ArmedGlowSize = 10;

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ItemCellRadius);
        var border = StyleBoxFactory.CreateBordered(Colors.Transparent, context.Get(ThemeRegistry.HotbarSlotCellBorder),
            context.Get(ThemeRegistry.BorderWidth), radius);
        var armedLight = context.Get(ThemeRegistry.HotbarSlotCellHighlightArmed);

        border.DrawCenter = false;

        theme.SetTypeVariation(Slot, PanelType);
        theme.SetStylebox("panel", Slot, StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.HotbarSlotCellBackground),
            radius));

        theme.SetColor(IconDisabledColorName, Slot, context.Get(ThemeRegistry.ItemCellIconDisabled));
        theme.SetColor(IconLowSpColorName, Slot, context.Get(ThemeRegistry.HotbarSlotCellTintLowSp));
        theme.SetColor(IconArmedColorName, Slot,
            new Color(1f + armedLight.R, 1f + armedLight.G, 1f + armedLight.B));

        theme.SetTypeVariation(Border, PanelType);
        theme.SetStylebox("panel", Border, border);

        theme.SetTypeVariation(ArmedBorder, PanelType);
        theme.SetStylebox("panel", ArmedBorder, BuildArmedBorder(context, radius));

        var plate = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.HotbarSlotCellKeyBackground),
            StyleBoxFactory.SquareCorner, KeyPlateMargin);

        plate.CornerRadiusTopLeft = radius;
        plate.CornerRadiusBottomRight = KeyPlateCornerRadius;

        theme.SetTypeVariation(KeyPlate, PanelContainerType);
        theme.SetStylebox("panel", KeyPlate, plate);

        var shadow = context.Get(ThemeRegistry.ItemCellCountShadow);

        LabelStyleFactory.Add(theme, Key, context.Get(ThemeRegistry.SceneTextPrimary),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold), KeyFontSize);
        theme.SetColor("font_shadow_color", Key, context.Get(ThemeRegistry.ItemCellCountShadowColor));
        theme.SetConstant("shadow_offset_x", Key, (int)shadow.Offset.X);
        theme.SetConstant("shadow_offset_y", Key, (int)shadow.Offset.Y);
        theme.SetConstant("shadow_outline_size", Key, shadow.Size);
    }

    private static StyleBoxFlat BuildArmedBorder(ThemeContext context, int radius)
    {
        var border = StyleBoxFactory.CreateBordered(Colors.Transparent,
            context.Get(ThemeRegistry.HotbarSlotCellBorderArmed),
            context.Get(ThemeRegistry.BorderWidth) + ArmedRingWidth, radius + ArmedRingWidth);

        border.DrawCenter = false;
        border.SetExpandMarginAll(ArmedRingWidth);
        border.ShadowColor = context.Get(ThemeRegistry.HotbarSlotCellGlowArmed);
        border.ShadowSize = ArmedGlowSize;

        return border;
    }
}
