using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Storage;

public static class StorageGridStyle
{
    public static readonly StringName Label = "StorageGridLabel";

    public static readonly StringName Count = "StorageGridCount";

    public static readonly StringName WaitCount = "WaitStorageGridCount";

    private const int LabelFontSize = 11;

    private const int LabelGlyphSpacing = 2;

    private const int CountFontSize = 13;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Label, context.Get(ThemeRegistry.TextLabel),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, LabelGlyphSpacing), LabelFontSize);
        LabelStyleFactory.Add(theme, Count, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), CountFontSize);
        LabelStyleFactory.AddVariant(theme, WaitCount, Count, context.Get(ThemeRegistry.StatusWarning));
    }
}
