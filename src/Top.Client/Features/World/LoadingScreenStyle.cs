using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.World;

public static class LoadingScreenStyle
{
    public static readonly StringName Background = "LoadingBackground";

    public static readonly StringName Bar = "LoadingBar";

    public static readonly StringName FailedBar = "LoadingBarFailed";

    public static readonly StringName Title = "LoadingTitle";

    public static readonly StringName StageWord = "LoadingStageWord";

    public static readonly StringName Percent = "LoadingPercent";

    public static readonly StringName Tip = "LoadingTip";

    public static readonly StringName ZoneWord = "LoadingZoneWord";

    public static readonly StringName SafeZoneWord = "LoadingZoneSafe";

    public static readonly StringName BattleZoneWord = "LoadingZoneBattle";

    public static readonly StringName CityZoneWord = "LoadingZoneCity";

    public static readonly StringName FieldZoneWord = "LoadingZoneField";

    private const int TitleFontSize = 44;

    private const int StageWordFontSize = 13;

    private const int StageWordGlyphSpacing = 1;

    private const int TipFontSize = 17;

    private const int TipLineSpacing = 4;

    private const int ZoneWordFontSize = 14;

    private const int ZoneWordGlyphSpacing = 3;

    private static readonly StringName LabelType = "Label";

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName ProgressBarType = "ProgressBar";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Background, PanelType);
        theme.SetStylebox("panel", Background,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBackground), StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(Bar, ProgressBarType);
        theme.SetStylebox("background", Bar,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarTrack), StyleBoxFactory.SquareCorner));
        theme.SetStylebox("fill", Bar,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarFill), StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(FailedBar, Bar);
        theme.SetStylebox("fill", FailedBar,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarFillFailed),
                StyleBoxFactory.SquareCorner));

        LabelStyleFactory.Add(theme, Title, context.Get(ThemeRegistry.SceneTextPrimary),
            context.Get(ThemeRegistry.Display, FontWeight.Bold), TitleFontSize);
        LabelStyleFactory.Add(theme, StageWord, context.Get(ThemeRegistry.LoadingTextStage),
            context.Get(ThemeRegistry.Mono, FontWeight.Regular, StageWordGlyphSpacing), StageWordFontSize);
        LabelStyleFactory.AddVariant(theme, Percent, StageWord, context.Get(ThemeRegistry.SceneTextPrimary));

        LabelStyleFactory.Add(theme, Tip, context.Get(ThemeRegistry.SceneTextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), TipFontSize);
        theme.SetConstant("line_spacing", Tip, TipLineSpacing);

        LabelStyleFactory.Add(theme, ZoneWord, context.Get(ThemeRegistry.LoadingTextZone),
            context.Get(ThemeRegistry.Caps, FontWeight.SemiBold, ZoneWordGlyphSpacing), ZoneWordFontSize);
        LabelStyleFactory.AddVariant(theme, SafeZoneWord, ZoneWord, context.Get(ThemeRegistry.ZoneSafe));
        LabelStyleFactory.AddVariant(theme, BattleZoneWord, ZoneWord, context.Get(ThemeRegistry.ZoneBattle));
        LabelStyleFactory.AddVariant(theme, CityZoneWord, ZoneWord, context.Get(ThemeRegistry.ZoneCity));
        LabelStyleFactory.AddVariant(theme, FieldZoneWord, ZoneWord, context.Get(ThemeRegistry.ZoneField));
    }
}
