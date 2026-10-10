using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Hud;

public static class HudFrameBackgroundStyle
{
    public static readonly StringName FrameBackground = "HudFrameBackground";

    public static readonly StringName PlayerFrameBackground = "HudPlayerFrameBackground";

    public static readonly StringName PartyFrameBackground = "HudPartyFrameBackground";

    public static readonly StringName FairyFrameBackground = "HudFairyFrameBackground";

    public static readonly StringName FairyFrameBackgroundFullGrowth = "HudFairyFrameBackgroundFullGrowth";

    private const int PlayerBottomPercent = 92;

    private const int PartyBottomPercent = 93;

    private const int FullGrowthEdgeWidth = 3;

    private static readonly float[] BackgroundOffsets = [0f, 0.7f, 1f];

    private static readonly float[] PlayerBackgroundOpacities = [0.8f, 0.58f, 0f];

    private static readonly float[] FairyBackgroundOpacities = [0.78f, 0.5f, 0f];

    private static readonly float[] FullGrowthOffsets = [0f, 0.8f];

    private static readonly float[] FullGrowthOpacities = [0.35f, 0f];

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        var background = context.Get(ThemeRegistry.HudFrameBackground);
        var fullGrowth = context.Get(ThemeRegistry.FairyGrowthFull);

        theme.SetTypeVariation(FrameBackground, ControlType);
        theme.SetConstant("bottom_percent", FrameBackground, PlayerBottomPercent);

        theme.SetTypeVariation(PlayerFrameBackground, FrameBackground);
        theme.SetIcon("gradient", PlayerFrameBackground,
            CreateGradient(background, BackgroundOffsets, PlayerBackgroundOpacities));

        theme.SetTypeVariation(PartyFrameBackground, PlayerFrameBackground);
        theme.SetConstant("bottom_percent", PartyFrameBackground, PartyBottomPercent);

        theme.SetTypeVariation(FairyFrameBackground, FrameBackground);
        theme.SetIcon("gradient", FairyFrameBackground,
            CreateGradient(background, BackgroundOffsets, FairyBackgroundOpacities));

        theme.SetTypeVariation(FairyFrameBackgroundFullGrowth, FrameBackground);
        theme.SetIcon("gradient", FairyFrameBackgroundFullGrowth,
            CreateGradient(fullGrowth, FullGrowthOffsets, FullGrowthOpacities));
        theme.SetColor("edge", FairyFrameBackgroundFullGrowth, fullGrowth);
        theme.SetConstant("edge_width", FairyFrameBackgroundFullGrowth, FullGrowthEdgeWidth);
    }

    private static GradientTexture1D CreateGradient(Color color, float[] offsets, float[] opacities)
    {
        var colors = GradientFactory.Fade(color, opacities);

        return new GradientTexture1D { Gradient = new Gradient { Offsets = offsets, Colors = colors } };
    }
}
