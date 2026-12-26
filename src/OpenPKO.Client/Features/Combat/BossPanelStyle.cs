using Godot;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Combat;

public static class BossPanelStyle
{
    public static readonly StringName Name = "BossPanelName";

    public static readonly StringName Level = "BossPanelLevel";

    public static readonly StringName Hp = "BossPanelHp";

    public static readonly StringName HpBar = "BossPanelHpBar";

    private const int NameFontSize = 22;

    private const int NameGlyphSpacing = 1;

    private const int LevelFontSize = 13;

    private const int LevelGlyphSpacing = 1;

    private const int HpFontSize = 11;

    private const int OutlineSize = 3;

    private const int None = 0;

    public static void Build(Theme theme, ThemeContext context)
    {
        var low = context.Get(ThemeRegistry.HpLow);

        LabelStyleFactory.AddVariant(theme, Name, HudTextStyle.World,
            font: context.Get(ThemeRegistry.Caps, FontWeight.Bold, NameGlyphSpacing), fontSize: NameFontSize);
        MapWindowStyle.SetLevelColors(theme, Name, context, context.Get(ThemeRegistry.HudText));
        LabelStyleFactory.AddVariant(theme, Level, HudTextStyle.World, context.Get(ThemeRegistry.HudLevelText),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, LevelGlyphSpacing), LevelFontSize);
        LabelStyleFactory.AddVariant(theme, Hp, HudTextStyle.World, context.Get(ThemeRegistry.HudVitalsText),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), HpFontSize);

        foreach (var label in new[] { Name, Level, Hp })
        {
            theme.SetColor("font_outline_color", label, context.Get(ThemeRegistry.WorldTextOutline));
            theme.SetConstant("outline_size", label, OutlineSize);
        }

        theme.SetTypeVariation(HpBar, HudBarStyle.HpBar);
        theme.SetColor(HudBarStyle.HighName, HpBar, low);
        theme.SetColor(HudBarStyle.MiddleName, HpBar, low);
        theme.SetColor(HudBarStyle.LowName, HpBar, low);
        theme.SetColor(HudBarStyle.TrackName, HpBar, context.Get(ThemeRegistry.WorldBarBackground));
        theme.SetConstant(HudBarStyle.HighlightHeightName, HpBar, None);
        theme.SetConstant(HudBarStyle.HoverMarginName, HpBar, None);
    }
}
