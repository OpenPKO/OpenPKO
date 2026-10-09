using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Hud;

public static class FairyOrbStyle
{
    public static readonly StringName Orb = "HudFairyOrb";

    public static readonly StringName Background = "HudFairyOrbBackground";

    public static readonly StringName Ring = "HudFairyOrbRing";

    public static readonly StringName Glow = "HudFairyOrbGlow";

    public static readonly StringName GlowFullGrowth = "HudFairyOrbGlowFullGrowth";

    private const int OrbRadius = 14;

    private const int RingRadius = 16;

    private const int BackgroundSize = 112;

    private const int GlowSize = 128;

    private static readonly Vector2 BackgroundCentre = new(0.4f, 0.35f);

    private static readonly Vector2 BackgroundEdge = new(1.2846f, 0.35f);

    private static readonly Vector2 GlowCentre = new(0.5f, 0.5f);

    private static readonly Vector2 GlowEdge = new(1f, 0.5f);

    private static readonly float[] GlowOffsets =
        [0f, 0.375f, 0.4375f, 0.5f, 0.5625f, 0.625f, 0.6875f, 0.75f, 0.8125f, 1f];

    private static readonly float[] GlowOpacities =
        [0.49f, 0.285f, 0.209f, 0.138f, 0.081f, 0.042f, 0.019f, 0.008f, 0.003f, 0f];

    private static readonly float[] FullGrowthGlowOffsets =
        [0f, 0.375f, 0.4375f, 0.5f, 0.5625f, 0.625f, 0.6875f, 0.75f, 0.8125f, 0.875f, 0.9375f, 1f];

    private static readonly float[] FullGrowthGlowOpacities =
        [0.778f, 0.444f, 0.351f, 0.263f, 0.186f, 0.124f, 0.078f, 0.045f, 0.025f, 0.013f, 0.006f, 0f];

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var ring = context.Get(ThemeRegistry.HudFairyOrbRing);

        theme.SetTypeVariation(Orb, PanelType);
        theme.SetStylebox("panel", Orb, CreateDisc(Colors.White, OrbRadius));

        theme.SetTypeVariation(Background, PanelType);
        theme.SetStylebox("panel", Background, new StyleBoxTexture
        {
            Texture = CreateRadialTexture(
                [0f, 1f],
                [context.Get(ThemeRegistry.HudFairyOrbInner), context.Get(ThemeRegistry.HudFairyOrbOuter)],
                BackgroundSize, BackgroundCentre, BackgroundEdge)
        });

        theme.SetTypeVariation(Ring, PanelType);
        theme.SetStylebox("panel", Ring, CreateDisc(ring, RingRadius));

        AddGlow(theme, Glow, context.Get(ThemeRegistry.HudAccent), GlowOffsets, GlowOpacities);
        AddGlow(theme, GlowFullGrowth, context.Get(ThemeRegistry.HudGrowthFull), FullGrowthGlowOffsets,
            FullGrowthGlowOpacities);
    }

    private static void AddGlow(Theme theme, StringName name, Color color, float[] offsets, float[] opacities)
    {
        var colors = GradientFactory.Fade(color, opacities);

        theme.SetTypeVariation(name, PanelType);
        theme.SetStylebox("panel", name,
            new StyleBoxTexture { Texture = CreateRadialTexture(offsets, colors, GlowSize, GlowCentre, GlowEdge) });
    }

    private static GradientTexture2D CreateRadialTexture(float[] offsets, Color[] colors, int size, Vector2 from,
        Vector2 to)
    {
        return new GradientTexture2D
        {
            Gradient = new Gradient { Offsets = offsets, Colors = colors },
            Width = size,
            Height = size,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = from,
            FillTo = to
        };
    }

    private static StyleBoxFlat CreateDisc(Color color, int radius)
    {
        var box = new StyleBoxFlat { BgColor = color, CornerDetail = StyleBoxFactory.CornerDetail };

        box.SetCornerRadiusAll(radius);

        return box;
    }
}
