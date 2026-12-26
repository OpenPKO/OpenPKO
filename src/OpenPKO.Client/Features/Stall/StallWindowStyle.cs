using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Stall;

public static class StallWindowStyle
{
    public static readonly StringName Label = "StallWindowLabel";

    public static readonly StringName SellerName = "StallWindowSellerName";

    public static readonly StringName ItemName = "StallWindowItemName";

    public static readonly StringName Price = "StallWindowPrice";

    public static readonly StringName Total = "StallWindowTotal";

    public static readonly StringName Question = "StallWindowQuestion";

    public static readonly StringName UnitPriceLabel = "StallWindowUnitPriceLabel";

    public static readonly StringName TotalRow = "StallWindowTotalRow";

    public static readonly StringName ProgressLine = "StallWindowProgressLine";

    private const int LabelFontSize = 11;

    private const int LabelGlyphSpacing = 2;

    private const int SellerNameFontSize = 14;

    private const int ItemNameFontSize = 15;

    private const int PriceFontSize = 12;

    private const int TotalFontSize = 14;

    private const int QuestionFontSize = 16;

    private const int UnitPriceLabelFontSize = 13;

    private const int TotalRowTopMargin = 12;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName ProgressBarType = "ProgressBar";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(TotalRow, PanelContainerType);
        theme.SetStylebox("panel", TotalRow, StyleBoxFactory.CreateTopDivider(
            context.Get(ThemeRegistry.WindowDivider), context.Get(ThemeRegistry.BorderWidth), TotalRowTopMargin));

        LabelStyleFactory.Add(theme, Label, context.Get(ThemeRegistry.TextLabel),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, LabelGlyphSpacing), LabelFontSize);
        LabelStyleFactory.Add(theme, SellerName, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), SellerNameFontSize);
        LabelStyleFactory.Add(theme, ItemName, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), ItemNameFontSize);
        LabelStyleFactory.Add(theme, Price, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), PriceFontSize);
        LabelStyleFactory.Add(theme, Total, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), TotalFontSize);
        LabelStyleFactory.Add(theme, Question, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), QuestionFontSize);
        LabelStyleFactory.Add(theme, UnitPriceLabel, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), UnitPriceLabelFontSize);

        theme.SetTypeVariation(ProgressLine, ProgressBarType);
        theme.SetStylebox("background", ProgressLine,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarTrack), StyleBoxFactory.SquareCorner));
        theme.SetStylebox("fill", ProgressLine,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarFill), StyleBoxFactory.SquareCorner));
    }
}
