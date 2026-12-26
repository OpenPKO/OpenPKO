using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Craft;

public static class CookingGameStyle
{
    public static readonly StringName Bar = "CookingGameBar";

    public static readonly StringName Mark = "CookingGameMark";

    public static readonly StringName MarkCaption = "CookingGameMarkCaption";

    private const int MarkCaptionFontSize = 11;

    private static readonly StringName ProgressBarType = "ProgressBar";

    private static readonly StringName PanelType = "Panel";

    public static void Build(Theme theme, ThemeContext context)
    {
        var radius = context.Get(ThemeRegistry.ControlRadius);

        theme.SetTypeVariation(Bar, ProgressBarType);
        theme.SetStylebox("background", Bar,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarTrack), radius));
        theme.SetStylebox("fill", Bar, StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarFill), radius));

        theme.SetTypeVariation(Mark, PanelType);
        theme.SetStylebox("panel", Mark,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.AccentText), StyleBoxFactory.SquareCorner));

        LabelStyleFactory.Add(theme, MarkCaption, context.Get(ThemeRegistry.AccentText),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), MarkCaptionFontSize);
    }
}
