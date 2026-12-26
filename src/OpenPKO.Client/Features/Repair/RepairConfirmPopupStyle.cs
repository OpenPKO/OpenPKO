using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Repair;

public static class RepairConfirmPopupStyle
{
    public static readonly StringName Price = "RepairConfirmPopupPrice";

    private const int PriceFontSize = 14;

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Price, LabelType);
        theme.SetColor("font_color", Price, context.Get(ThemeRegistry.TextPrimary));
        theme.SetFont("font", Price, context.Get(ThemeRegistry.Mono, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Price, PriceFontSize);
    }
}
