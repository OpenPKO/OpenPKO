using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hud;

public static class LevelHexagonStyle
{
    public static readonly StringName Hexagon = "HudLevelHexagon";

    public static readonly StringName BorderName = "border";

    public static readonly StringName FillName = "fill";

    public static readonly StringName BorderWidthName = "border_width";

    private const int BorderWidth = 2;

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Hexagon, ControlType);
        theme.SetColor(BorderName, Hexagon, context.Get(ThemeRegistry.HudPortraitBorder));
        theme.SetColor(FillName, Hexagon, context.Get(ThemeRegistry.HudPortraitBackground));
        theme.SetConstant(BorderWidthName, Hexagon, BorderWidth);
    }
}
