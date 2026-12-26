using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Craft;

public static class AnalyzeGameStyle
{
    public static readonly StringName Caption = "AnalyzeGameCaption";

    public static readonly StringName Number = "AnalyzeGameNumber";

    public static readonly StringName IdleNumber = "IdleAnalyzeGameNumber";

    public static readonly StringName SuccessNumber = "SuccessAnalyzeGameNumber";

    public static readonly StringName FailedNumber = "FailedAnalyzeGameNumber";

    private const int CaptionFontSize = 11;

    private const int NumberFontSize = 28;

    private const int CaptionGlyphSpacing = 1;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Caption, context.Get(ThemeRegistry.TextLabel),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, CaptionGlyphSpacing), CaptionFontSize);

        LabelStyleFactory.Add(theme, Number, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), NumberFontSize);
        LabelStyleFactory.AddVariant(theme, IdleNumber, Number, context.Get(ThemeRegistry.TextDisabled));
        LabelStyleFactory.AddVariant(theme, SuccessNumber, Number, context.Get(ThemeRegistry.AccentText));
        LabelStyleFactory.AddVariant(theme, FailedNumber, Number, context.Get(ThemeRegistry.StatusError));
    }
}
