using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Trade;

public static class TradeWindowStyle
{
    public static readonly StringName Side = "TradeWindowSide";

    public static readonly StringName PlayerName = "TradeWindowPlayerName";

    public static readonly StringName GoldLabel = "TradeWindowGoldLabel";

    public static readonly StringName GoldAmount = "TradeWindowGoldAmount";

    public static readonly StringName TertiaryGoldAmount = "TertiaryTradeWindowGoldAmount";

    private const int PlayerNameFontSize = 14;

    private const int GoldLabelFontSize = 11;

    private const int GoldLabelGlyphSpacing = 2;

    private const int GoldAmountFontSize = 14;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Side, PanelContainerType);
        theme.SetStylebox("panel", Side, StyleBoxFactory.CreateTopDivider(context.Get(ThemeRegistry.WindowDivider),
            context.Get(ThemeRegistry.BorderWidth), 0));

        LabelStyleFactory.Add(theme, PlayerName, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), PlayerNameFontSize);
        LabelStyleFactory.Add(theme, GoldLabel, context.Get(ThemeRegistry.TextLabel),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, GoldLabelGlyphSpacing), GoldLabelFontSize);
        LabelStyleFactory.Add(theme, GoldAmount, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), GoldAmountFontSize);
        LabelStyleFactory.AddVariant(theme, TertiaryGoldAmount, GoldAmount,
            color: context.Get(ThemeRegistry.TextTertiary));
    }
}
