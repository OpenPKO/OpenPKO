using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.SkillStates;

public static class StateIconStyle
{
    public static readonly StringName Icon = "StateIcon";

    public static readonly StringName Border = "StateIconBorder";

    public static readonly StringName HarmfulBorder = "HarmfulStateIconBorder";

    public static readonly StringName HoveredBorder = "HoveredStateIconBorder";

    public static readonly StringName TimePlate = "StateIconTimePlate";

    private const int HarmfulBorderWidth = 2;

    private const int HoverGlowSize = 6;

    private const int TimePlateMargin = 3;

    private const int TimePlateCornerRadius = 4;

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ItemCellRadius);
        var borderWidth = context.Get(ThemeRegistry.BorderWidth);

        theme.SetTypeVariation(Icon, PanelType);
        theme.SetStylebox("panel", Icon, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.HotbarSlotCellBackground), radius));

        AddBorder(theme, Border, context.Get(ThemeRegistry.HotbarSlotCellBorder), borderWidth, radius);
        AddBorder(theme, HarmfulBorder, context.Get(ThemeRegistry.StateIconBorderHarmful), HarmfulBorderWidth, radius);

        var hovered = AddBorder(theme, HoveredBorder, context.Get(ThemeRegistry.StateIconBorderHover), borderWidth,
            radius);

        hovered.ShadowColor = context.Get(ThemeRegistry.StateIconGlowHover);
        hovered.ShadowSize = HoverGlowSize;

        var timePlate = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.HotbarSlotCellKeyBackground),
            StyleBoxFactory.SquareCorner, TimePlateMargin);

        timePlate.CornerRadiusTopLeft = TimePlateCornerRadius;
        timePlate.CornerRadiusBottomRight = radius;

        theme.SetTypeVariation(TimePlate, PanelContainerType);
        theme.SetStylebox("panel", TimePlate, timePlate);
    }

    private static StyleBoxFlat AddBorder(Theme theme, StringName name, Color color, int width, int radius)
    {
        var border = StyleBoxFactory.CreateBordered(Colors.Transparent, color, width, radius);

        border.DrawCenter = false;

        theme.SetTypeVariation(name, PanelType);
        theme.SetStylebox("panel", name, border);

        return border;
    }
}
