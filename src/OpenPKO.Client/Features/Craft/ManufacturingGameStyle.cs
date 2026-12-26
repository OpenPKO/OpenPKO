using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Craft;

public static class ManufacturingGameStyle
{
    public static readonly StringName QualityWord = "ManufacturingGameQualityWord";

    public static readonly StringName IdleQualityWord = "IdleManufacturingGameQualityWord";

    public static readonly StringName SuccessQualityWord = "SuccessManufacturingGameQualityWord";

    public static readonly StringName FailedQualityWord = "FailedManufacturingGameQualityWord";

    private const int QualityWordFontSize = 32;

    private const int QualityWordGlyphSpacing = 2;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, QualityWord, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, QualityWordGlyphSpacing), QualityWordFontSize);
        LabelStyleFactory.AddVariant(theme, IdleQualityWord, QualityWord, context.Get(ThemeRegistry.TextDisabled));
        LabelStyleFactory.AddVariant(theme, SuccessQualityWord, QualityWord, context.Get(ThemeRegistry.AccentText));
        LabelStyleFactory.AddVariant(theme, FailedQualityWord, QualityWord, context.Get(ThemeRegistry.StatusError));
    }
}
