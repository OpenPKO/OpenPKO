using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Blacksmith;

public static class BlacksmithSlotStyle
{
    public static readonly StringName Caption = "BlacksmithSlotCaption";

    public static readonly StringName PrimaryCaption = "PrimaryBlacksmithSlotCaption";

    public static readonly StringName DisabledCaption = "DisabledBlacksmithSlotCaption";

    private const int CaptionFontSize = 12;

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Caption, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), CaptionFontSize);
        LabelStyleFactory.AddVariant(theme, PrimaryCaption, Caption, context.Get(ThemeRegistry.TextPrimary));
        LabelStyleFactory.AddVariant(theme, DisabledCaption, Caption, context.Get(ThemeRegistry.TextDisabled));
    }
}
