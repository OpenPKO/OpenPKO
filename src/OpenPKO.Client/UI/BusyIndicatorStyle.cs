using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI;

public static class BusyIndicatorStyle
{
    public static readonly StringName Diamond = "PulsingDiamond";

    public static readonly StringName Glow = "PulsingDiamondGlow";

    private const int GlowSize = 52;

    private static readonly Vector2 GlowCentre = new(0.5f, 0.5f);

    private static readonly Vector2 GlowEdge = new(1f, 0.5f);

    private static readonly float[] GlowOffsets =
        [0f, 0.27f, 0.385f, 0.46f, 0.54f, 0.615f, 0.69f, 0.77f, 0.846f, 0.923f, 1f];

    private static readonly float[] GlowOpacities =
        [0.13f, 0.13f, 0.11f, 0.09f, 0.07f, 0.047f, 0.033f, 0.02f, 0.012f, 0.006f, 0f];

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var color = context.Get(ThemeRegistry.LoadingBarFill);

        theme.SetTypeVariation(Diamond, PanelType);
        theme.SetStylebox("panel", Diamond, StyleBoxFactory.CreateFlat(color, StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(Glow, PanelType);
        theme.SetStylebox("panel", Glow, new StyleBoxTexture
        {
            Texture = GradientFactory.CreateRadialTexture(GlowOffsets, GradientFactory.Fade(color, GlowOpacities),
                GlowSize, GlowCentre, GlowEdge)
        });
    }
}
