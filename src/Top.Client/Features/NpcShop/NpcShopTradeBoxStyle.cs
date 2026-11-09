using System.Collections.Generic;
using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.NpcShop;

public static class NpcShopTradeBoxStyle
{
    public static readonly StringName Verb = "NpcShopTradeBoxVerb";

    public static readonly StringName Name = "NpcShopTradeBoxName";

    public static readonly StringName GreyName = "GreyNpcShopTradeBoxName";

    public static readonly StringName GreenName = "GreenNpcShopTradeBoxName";

    public static readonly StringName PurpleName = "PurpleNpcShopTradeBoxName";

    public static readonly StringName RedOrangeName = "RedOrangeNpcShopTradeBoxName";

    public static readonly StringName GoldName = "GoldNpcShopTradeBoxName";

    public static readonly IReadOnlyDictionary<ColorKey, StringName> RarityNames = new Dictionary<ColorKey, StringName>
    {
        [ThemeRegistry.RarityWhite] = Name,
        [ThemeRegistry.RarityGrey] = GreyName,
        [ThemeRegistry.RarityGreen] = GreenName,
        [ThemeRegistry.RarityPurple] = PurpleName,
        [ThemeRegistry.RarityRedOrange] = RedOrangeName,
        [ThemeRegistry.RarityGold] = GoldName,
    };

    public static readonly StringName Count = "NpcShopTradeBoxCount";

    public static readonly StringName CountText = "NpcShopTradeBoxCountText";

    public static readonly StringName CountArrow = "NpcShopTradeBoxCountArrow";

    public static readonly StringName PricePerItem = "NpcShopTradeBoxPricePerItem";

    public static readonly StringName PriceLabel = "NpcShopTradeBoxPriceLabel";

    public static readonly StringName Total = "NpcShopTradeBoxTotal";

    public static readonly StringName ShortTotal = "ShortNpcShopTradeBoxTotal";

    public static readonly StringName Shortfall = "NpcShopTradeBoxShortfall";

    private const int VerbFontSize = 11;

    private const int VerbGlyphSpacing = 2;

    private const int NameFontSize = 14;

    private const int CountFontSize = 13;

    private const int CountTextHorizontalMargin = 6;

    private const int CountArrowFontSize = 14;

    private const int PricePerItemFontSize = 12;

    private const int PriceLabelFontSize = 13;

    private const int TotalFontSize = 14;

    private const int ShortfallFontSize = 12;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName LineEditType = "LineEdit";

    private static readonly StringName ButtonType = "Button";

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Verb, context.Get(ThemeRegistry.TextLabel),
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, VerbGlyphSpacing), VerbFontSize);

        LabelStyleFactory.Add(theme, Name, context.Get(ThemeRegistry.RarityWhite),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), NameFontSize);

        foreach (var (key, variation) in RarityNames)
        {
            if (key != ThemeRegistry.RarityWhite)
            {
                LabelStyleFactory.AddVariant(theme, variation, Name, context.Get(key));
            }
        }

        BuildCount(theme, context);

        LabelStyleFactory.Add(theme, PricePerItem, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Mono, FontWeight.Medium), PricePerItemFontSize);
        LabelStyleFactory.Add(theme, PriceLabel, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), PriceLabelFontSize);
        LabelStyleFactory.Add(theme, Total, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), TotalFontSize);
        LabelStyleFactory.AddVariant(theme, ShortTotal, Total, context.Get(ThemeRegistry.StatusError));
        LabelStyleFactory.Add(theme, Shortfall, context.Get(ThemeRegistry.StatusError),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), ShortfallFontSize);
    }

    private static void BuildCount(Theme theme, ThemeContext context)
    {
        var frame = StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.FieldBackground),
            context.Get(ThemeRegistry.FieldBorder),
            context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.ControlRadius));

        theme.SetTypeVariation(Count, PanelContainerType);
        theme.SetStylebox("panel", Count, frame);

        var text = context.Get(ThemeRegistry.TextPrimary);
        var empty = StyleBoxFactory.CreateEmpty(CountTextHorizontalMargin);

        theme.SetTypeVariation(CountText, LineEditType);
        theme.SetStylebox("normal", CountText, empty);
        theme.SetStylebox("focus", CountText, StyleBoxFactory.CreateEmpty());
        theme.SetStylebox("read_only", CountText, empty);
        theme.SetColor("font_color", CountText, text);
        theme.SetColor("caret_color", CountText, text);
        theme.SetFont("font", CountText, context.Get(ThemeRegistry.Mono, FontWeight.SemiBold));
        theme.SetFontSize("font_size", CountText, CountFontSize);

        var arrowBox = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(CountArrow, ButtonType);
        ButtonStates.SetTextColors(theme, CountArrow, rest: context.Get(ThemeRegistry.ControlIcon),
            hover: context.Get(ThemeRegistry.TextPrimary), disabled: context.Get(ThemeRegistry.TextDisabled));
        ButtonStates.SetBoxes(theme, CountArrow, rest: arrowBox, hover: arrowBox, focus: arrowBox);
        theme.SetFont("font", CountArrow, IconStyle.Font);
        theme.SetFontSize("font_size", CountArrow, CountArrowFontSize);
    }
}
