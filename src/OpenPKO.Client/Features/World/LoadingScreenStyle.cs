using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.World;

public static class LoadingScreenStyle
{
    public static readonly StringName Background = "LoadingBackground";

    public static readonly StringName Bar = "LoadingBar";

    public static readonly StringName FailedBar = "LoadingBarFailed";

    public static readonly StringName Title = "LoadingTitle";

    public static readonly StringName StageWord = "LoadingStageWord";

    public static readonly StringName Percent = "LoadingPercent";

    public static readonly StringName Tip = "LoadingTip";

    private const int TitleFontSize = 44;

    private const int StageWordFontSize = 13;

    private const int StageWordGlyphSpacing = 1;

    private const int TipFontSize = 17;

    private const int TipLineSpacing = 4;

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
    }
}
