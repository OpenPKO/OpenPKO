using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Hud;

public static class ZoneBannerStyle
{
    public static readonly StringName Background = "ZoneBannerBackground";

    public static readonly StringName Line = "ZoneBannerLine";

    public static readonly StringName SafeLine = "SafeZoneBannerLine";

    public static readonly StringName BattleLine = "BattleZoneBannerLine";

    public static readonly StringName PlayerKillingLine = "PlayerKillingZoneBannerLine";

    public static readonly StringName LevelUpLine = "LevelUpZoneBannerLine";

    public static readonly StringName Title = "ZoneBannerTitle";

    private const int TitleFontSize = 32;

    private const int TitleGlyphSpacing = 4;

    private static readonly float[] BackgroundOffsets = [0.12f, 0.34f, 0.66f, 0.88f];

    private static readonly float[] BackgroundOpacities = [0f, 1f, 1f, 0f];

    private static readonly float[] LineOffsets = [0.22f, 0.5f, 0.78f];

    private static readonly float[] LineOpacities = [0f, 1f, 0f];

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Background, PanelType);
        theme.SetStylebox("panel", Background, CreateGradient(context.Get(ThemeRegistry.ZoneBannerBackground),
            BackgroundOffsets, BackgroundOpacities));

        theme.SetTypeVariation(Line, PanelType);
        theme.SetStylebox("panel", Line,
            CreateGradient(context.Get(ThemeRegistry.SceneTextSecondary), LineOffsets, LineOpacities));
        AddLine(theme, SafeLine, context.Get(ThemeRegistry.ZoneSafe));
        AddLine(theme, BattleLine, context.Get(ThemeRegistry.ZoneBattle));
        AddLine(theme, PlayerKillingLine, context.Get(ThemeRegistry.SceneDestructiveText));
        AddLine(theme, LevelUpLine, context.Get(ThemeRegistry.Experience));

        LabelStyleFactory.Add(theme, Title, context.Get(ThemeRegistry.SceneTextPrimary),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, TitleGlyphSpacing), TitleFontSize);
        SceneTextStyle.SetShadow(theme, context, Title);
    }

    private static void AddLine(Theme theme, StringName name, Color color)
    {
        theme.SetTypeVariation(name, Line);
        theme.SetStylebox("panel", name, CreateGradient(color, LineOffsets, LineOpacities));
    }

    private static StyleBoxTexture CreateGradient(Color color, float[] offsets, float[] opacities)
    {
        return new StyleBoxTexture
        {
            Texture = new GradientTexture1D
            {
                Gradient = new Gradient { Offsets = offsets, Colors = GradientFactory.Fade(color, opacities) }
            }
        };
    }
}
