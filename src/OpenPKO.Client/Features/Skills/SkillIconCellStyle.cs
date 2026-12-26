using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Skills;

public static class SkillIconCellStyle
{
    public static readonly StringName Cell = "SkillIconCell";

    public static readonly StringName Mask = "SkillIconCellMask";

    public static readonly StringName Border = "SkillIconCellBorder";

    public static readonly StringName Cooldown = "SkillIconCellCooldown";

    public static readonly StringName IconDisabledColorName = "icon_disabled_color";

    public static readonly StringName FadedTintName = "faded_tint";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ItemCellRadius);
        var border = StyleBoxFactory.CreateBordered(Colors.Transparent, context.Get(ThemeRegistry.ItemCellBorder),
            context.Get(ThemeRegistry.BorderWidth), radius);

        border.DrawCenter = false;

        theme.SetTypeVariation(Cell, PanelType);
        theme.SetStylebox("panel", Cell, StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ItemCellBackground),
            radius));
        theme.SetColor(IconDisabledColorName, Cell, context.Get(ThemeRegistry.ItemCellIconDisabled));
        theme.SetColor(FadedTintName, Cell, context.Get(ThemeRegistry.ItemCellTintFaded));

        theme.SetTypeVariation(Mask, PanelType);
        theme.SetStylebox("panel", Mask, StyleBoxFactory.CreateFlat(Colors.White, radius));

        theme.SetTypeVariation(Cooldown, PanelType);
        theme.SetStylebox("panel", Cooldown, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.ItemCellCooldownBackground), StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(Border, PanelType);
        theme.SetStylebox("panel", Border, border);
    }
}
