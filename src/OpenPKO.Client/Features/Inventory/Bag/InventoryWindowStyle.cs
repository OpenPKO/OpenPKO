using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Inventory.Bag;

public static class InventoryWindowStyle
{
    public static readonly StringName Tab = "InventoryTab";

    public static readonly StringName CharacterPreview = "InventoryCharacterPreview";

    public static readonly StringName CurrencyRow = "InventoryCurrencyRow";

    public static readonly StringName CurrencyAmount = "InventoryCurrencyAmount";

    public static readonly StringName Divider = "InventoryDivider";

    public static readonly StringName SectionLabel = "InventorySectionLabel";

    public static readonly StringName SlotCount = "InventorySlotCount";

    public static readonly StringName SortIcon = "InventorySortIcon";

    private const int TabFontSize = 13;

    private const int TabVerticalContentMargin = Spacing.Space4;

    private const int TabIndicatorWidth = 2;

    private const int CurrencyRowTopContentMargin = Spacing.Space12;

    private const int CurrencyAmountFontSize = 14;

    private const int SectionLabelFontSize = 11;

    private const int SectionLabelGlyphSpacing = 2;

    private const int SlotCountFontSize = 11;

    private const int SortIconFontSize = 17;

    private static readonly StringName ButtonType = "Button";

    private static readonly StringName PanelType = "Panel";

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        BuildTab(theme, context);

        theme.SetTypeVariation(CharacterPreview, PanelType);
        theme.SetStylebox("panel", CharacterPreview, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.InventoryCharacterPreviewBackground),
            context.Get(ThemeRegistry.WindowRadius)));

        theme.SetTypeVariation(CurrencyRow, PanelContainerType);
        theme.SetStylebox("panel", CurrencyRow, StyleBoxFactory.CreateTopDivider(
            context.Get(ThemeRegistry.InventoryDivider),
            context.Get(ThemeRegistry.BorderWidth),
            CurrencyRowTopContentMargin));

        theme.SetTypeVariation(Divider, PanelType);
        theme.SetStylebox("panel", Divider,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.InventoryDivider), StyleBoxFactory.SquareCorner));

        theme.SetTypeVariation(CurrencyAmount, LabelType);
        theme.SetColor("font_color", CurrencyAmount, context.Get(ThemeRegistry.TextPrimary));
        theme.SetFont("font", CurrencyAmount, context.Get(ThemeRegistry.Mono, FontWeight.SemiBold));
        theme.SetFontSize("font_size", CurrencyAmount, CurrencyAmountFontSize);

        theme.SetTypeVariation(SectionLabel, LabelType);
        theme.SetColor("font_color", SectionLabel, context.Get(ThemeRegistry.TextLabel));
        theme.SetFont("font", SectionLabel,
            context.Get(ThemeRegistry.Caps, FontWeight.Bold, SectionLabelGlyphSpacing));
        theme.SetFontSize("font_size", SectionLabel, SectionLabelFontSize);

        theme.SetTypeVariation(SlotCount, LabelType);
        theme.SetColor("font_color", SlotCount, context.Get(ThemeRegistry.TextTertiary));
        theme.SetFont("font", SlotCount, context.Get(ThemeRegistry.Mono, FontWeight.Medium));
        theme.SetFontSize("font_size", SlotCount, SlotCountFontSize);

        theme.SetTypeVariation(SortIcon, IconStyle.Icon);
        theme.SetFontSize("font_size", SortIcon, SortIconFontSize);
    }

    private static void BuildTab(Theme theme, ThemeContext context)
    {
        var rest = StyleBoxFactory.CreateEmpty(verticalMargin: TabVerticalContentMargin);
        var selected = StyleBoxFactory.CreateFlat(Colors.Transparent, StyleBoxFactory.SquareCorner,
            verticalMargin: TabVerticalContentMargin);
        var text = context.Get(ThemeRegistry.TextTertiary);
        var selectedText = context.Get(ThemeRegistry.TextPrimary);

        selected.DrawCenter = false;
        selected.BorderColor = context.Get(ThemeRegistry.InventoryTabIndicator);
        selected.BorderWidthBottom = TabIndicatorWidth;

        theme.SetTypeVariation(Tab, ButtonType);
        theme.SetColor("font_color", Tab, text);
        theme.SetColor("font_focus_color", Tab, text);
        theme.SetColor("font_hover_color", Tab, text);
        theme.SetColor("font_pressed_color", Tab, selectedText);
        theme.SetColor("font_hover_pressed_color", Tab, selectedText);
        theme.SetColor("font_disabled_color", Tab, context.Get(ThemeRegistry.TextDisabled));
        theme.SetStylebox("normal", Tab, rest);
        theme.SetStylebox("hover", Tab, rest);
        theme.SetStylebox("disabled", Tab, rest);
        theme.SetStylebox("pressed", Tab, selected);
        theme.SetStylebox("hover_pressed", Tab, selected);
        theme.SetStylebox("focus", Tab, StyleBoxFactory.CreateEmpty());
        theme.SetFont("font", Tab, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Tab, TabFontSize);
    }
}
