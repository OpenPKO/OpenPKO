using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Craft;

public static class CraftGamePanelStyle
{
    public static readonly StringName Panel = "CraftGamePanel";

    public static readonly StringName Title = "CraftGamePanelTitle";

    public static readonly StringName Time = "CraftGamePanelTime";

    public static readonly StringName Result = "CraftGamePanelResult";

    public static readonly StringName FailedResult = "FailedCraftGamePanelResult";

    public static readonly StringName ProgressLine = "CraftGamePanelProgressLine";

    private const int PanelPadding = Spacing.Space12;

    private const int HeadingFontSize = 12;

    private const int TitleGlyphSpacing = 2;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName ProgressBarType = "ProgressBar";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Panel, PanelContainerType);
        theme.SetStylebox("panel", Panel, StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.FieldBackground),
            context.Get(ThemeRegistry.BorderFaint), context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.ControlRadius), PanelPadding, PanelPadding));

        LabelStyleFactory.Add(theme, Title, context.Get(ThemeRegistry.TextLabel),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, TitleGlyphSpacing), HeadingFontSize);
        LabelStyleFactory.Add(theme, Time, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), HeadingFontSize);
        LabelStyleFactory.Add(theme, Result, context.Get(ThemeRegistry.StatusSuccess),
            context.Get(ThemeRegistry.Body, FontWeight.Bold), HeadingFontSize);
        LabelStyleFactory.AddVariant(theme, FailedResult, Result, context.Get(ThemeRegistry.StatusError));

        theme.SetTypeVariation(ProgressLine, ProgressBarType);
        theme.SetStylebox("background", ProgressLine,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarTrack), StyleBoxFactory.SquareCorner));
        theme.SetStylebox("fill", ProgressLine,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarFill), StyleBoxFactory.SquareCorner));
    }
}
