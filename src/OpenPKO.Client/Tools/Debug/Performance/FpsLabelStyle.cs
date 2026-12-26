using Godot;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Tools.Debug.Performance;

public static class FpsLabelStyle
{
    public static readonly StringName Label = "FpsLabel";

    private const int FontSize = 16;

    private const int OutlineSize = 4;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.AddVariant(theme, Label, HudTextStyle.World,
            font: context.Get(ThemeRegistry.Mono, FontWeight.Bold), fontSize: FontSize);
        theme.SetColor("font_outline_color", Label, context.Get(ThemeRegistry.DebugFpsOutline));
        theme.SetConstant("outline_size", Label, OutlineSize);
    }
}
