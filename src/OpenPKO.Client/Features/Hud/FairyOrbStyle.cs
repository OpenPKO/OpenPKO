using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hud;

public static class FairyOrbStyle
{
    public static readonly StringName Orb = "HudFairyOrb";

    public static readonly StringName Background = "HudFairyOrbBackground";

    public static readonly StringName Ring = "HudFairyOrbRing";

    private const int OrbRadius = 14;

    private const int RingRadius = 16;

    private const int BackgroundSize = 112;

    private static readonly Vector2 BackgroundCentre = new(0.4f, 0.35f);

    private static readonly Vector2 BackgroundEdge = new(1.2846f, 0.35f);

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var ring = context.Get(ThemeRegistry.HudFairyOrbRing);

        theme.SetTypeVariation(Orb, PanelType);
        theme.SetStylebox("panel", Orb, CreateDisc(Colors.White, OrbRadius));

        theme.SetTypeVariation(Background, PanelType);
        theme.SetStylebox("panel", Background, new StyleBoxTexture
        {
            Texture = GradientFactory.CreateRadialTexture(
                [0f, 1f],
                [context.Get(ThemeRegistry.HudFairyOrbInner), context.Get(ThemeRegistry.HudFairyOrbOuter)],
                BackgroundSize, BackgroundCentre, BackgroundEdge)
        });

        theme.SetTypeVariation(Ring, PanelType);
        theme.SetStylebox("panel", Ring, CreateDisc(ring, RingRadius));
    }

    private static StyleBoxFlat CreateDisc(Color color, int radius)
    {
        var box = new StyleBoxFlat { BgColor = color, CornerDetail = StyleBoxFactory.CornerDetail };

        box.SetCornerRadiusAll(radius);

        return box;
    }
}
