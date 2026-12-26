using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.NpcShop;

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

    public static readonly StringName Cancel = "NpcShopTradeBoxCancel";

    public static readonly StringName Confirm = "NpcShopTradeBoxConfirm";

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

    private const int ActionFontSize = 14;

    private const int ActionHorizontalContentMargin = Spacing.Space16;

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

        BuildCancel(theme, context);
        BuildConfirm(theme, context);
    }

    private static void BuildCancel(Theme theme, ThemeContext context)
    {
        var hover = CreateActionBox(context, context.Get(ThemeRegistry.ControlBackgroundHover),
            context.Get(ThemeRegistry.ControlBorderHover));

        AddAction(theme, Cancel, context.Get(ThemeRegistry.Body, FontWeight.SemiBold),
            rest: context.Get(ThemeRegistry.TextPrimary), disabled: context.Get(ThemeRegistry.TextDisabled));
        theme.SetStylebox("normal", Cancel,
            CreateActionBox(context, Colors.Transparent, context.Get(ThemeRegistry.ControlBorder)));
        theme.SetStylebox("hover", Cancel, hover);
        theme.SetStylebox("pressed", Cancel, hover);
        theme.SetStylebox("disabled", Cancel,
            CreateActionBox(context, Colors.Transparent, context.Get(ThemeRegistry.ControlBorderDisabled)));
    }

    private static void BuildConfirm(Theme theme, ThemeContext context)
    {
        var hover = CreateActionBox(context, context.Get(ThemeRegistry.AccentHover), Colors.Transparent);

        AddAction(theme, Confirm, context.Get(ThemeRegistry.Body, FontWeight.Bold),
            rest: context.Get(ThemeRegistry.TextOnAccent), disabled: context.Get(ThemeRegistry.TextOnAccentDisabled));
        theme.SetStylebox("normal", Confirm,
            CreateActionBox(context, context.Get(ThemeRegistry.AccentNormal), Colors.Transparent));
        theme.SetStylebox("hover", Confirm, hover);
        theme.SetStylebox("pressed", Confirm, hover);
        theme.SetStylebox("disabled", Confirm,
            CreateActionBox(context, context.Get(ThemeRegistry.AccentDisabled), Colors.Transparent));
    }

    private static void AddAction(Theme theme, StringName name, Font font, Color rest, Color disabled)
    {
        theme.SetTypeVariation(name, ButtonType);
        ButtonStates.SetTextColors(theme, name, rest: rest, hover: rest, disabled: disabled);
        theme.SetFont("font", name, font);
        theme.SetFontSize("font_size", name, ActionFontSize);
        theme.SetStylebox("focus", name, StyleBoxFactory.CreateEmpty());
    }

    private static RoundedRectStyleBox CreateActionBox(ThemeContext context, Color background, Color border)
    {
        return new RoundedRectStyleBox
        {
            BackgroundColor = background,
            BorderColor = border,
            BorderWidth = context.Get(ThemeRegistry.BorderWidth),
            CornerRadius = context.Get(ThemeRegistry.ButtonRadius),
            ContentMarginLeft = ActionHorizontalContentMargin,
            ContentMarginRight = ActionHorizontalContentMargin,
            ContentMarginTop = 0,
            ContentMarginBottom = 0
        };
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
