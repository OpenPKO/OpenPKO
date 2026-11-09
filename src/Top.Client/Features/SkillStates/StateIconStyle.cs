using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.SkillStates;

public static class StateIconStyle
{
    public static readonly StringName Icon = "StateIcon";

    public static readonly StringName Border = "StateIconBorder";

    public static readonly StringName HarmfulBorder = "HarmfulStateIconBorder";

    public static readonly StringName HoveredBorder = "HoveredStateIconBorder";

    private const int HarmfulBorderWidth = 2;

    private const int HoverGlowSize = 6;

    private static readonly StringName PanelType = "Panel";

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
