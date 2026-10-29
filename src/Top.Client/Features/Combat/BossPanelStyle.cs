using Godot;
using Top.Client.Features.Hud;
using Top.Client.Features.Maps.Views;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Combat;

public static class BossPanelStyle
{
    public static readonly StringName Name = "BossPanelName";

    public static readonly StringName Level = "BossPanelLevel";

    public static readonly StringName Health = "BossPanelHealth";

    public static readonly StringName HealthBar = "BossPanelHealthBar";

    private const int NameFontSize = 22;

    private const int NameGlyphSpacing = 1;

    private const int LevelFontSize = 13;

    private const int LevelGlyphSpacing = 1;

    private const int HealthFontSize = 11;

    private const int OutlineSize = 3;

    private const int None = 0;

    public static void Build(Theme theme, ThemeContext context)
    {
        var low = context.Get(ThemeRegistry.HealthLow);

        LabelStyleFactory.AddVariant(theme, Name, HudTextStyle.World,
            font: context.Get(ThemeRegistry.Caps, FontWeight.Bold, NameGlyphSpacing), fontSize: NameFontSize);
        MapWindowStyle.SetLevelColors(theme, Name, context, context.Get(ThemeRegistry.HudText));
        LabelStyleFactory.AddVariant(theme, Level, HudTextStyle.World, context.Get(ThemeRegistry.HudLevelText),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, LevelGlyphSpacing), LevelFontSize);
        LabelStyleFactory.AddVariant(theme, Health, HudTextStyle.World, context.Get(ThemeRegistry.HudVitalsText),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), HealthFontSize);

        foreach (var label in new[] { Name, Level, Health })
        {
            theme.SetColor("font_outline_color", label, context.Get(ThemeRegistry.WorldTextOutline));
            theme.SetConstant("outline_size", label, OutlineSize);
        }

        theme.SetTypeVariation(HealthBar, HudBarStyle.HealthBar);
        theme.SetColor(HudBarStyle.HighName, HealthBar, low);
        theme.SetColor(HudBarStyle.MiddleName, HealthBar, low);
        theme.SetColor(HudBarStyle.LowName, HealthBar, low);
        theme.SetColor(HudBarStyle.TrackName, HealthBar, context.Get(ThemeRegistry.WorldBarBackground));
        theme.SetConstant(HudBarStyle.HighlightHeightName, HealthBar, None);
        theme.SetConstant(HudBarStyle.HoverMarginName, HealthBar, None);
    }
}
