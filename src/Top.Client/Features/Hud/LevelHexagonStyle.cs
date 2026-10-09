using Godot;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Hud;

public static class LevelHexagonStyle
{
    public static readonly StringName Hexagon = "HudLevelHexagon";

    private const int BorderWidth = 2;

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Hexagon, ControlType);
        theme.SetColor("border", Hexagon, context.Get(ThemeRegistry.HudPortraitBorder));
        theme.SetColor("fill", Hexagon, context.Get(ThemeRegistry.HudPortraitBackground));
        theme.SetConstant("border_width", Hexagon, BorderWidth);
    }
}
