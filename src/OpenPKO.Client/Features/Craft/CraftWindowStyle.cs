using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Craft;

public static class CraftWindowStyle
{
    public static readonly StringName SlotCaption = "CraftWindowSlotCaption";

    public static readonly StringName PrimarySlotCaption = "PrimaryCraftWindowSlotCaption";

    public static readonly StringName DisabledSlotCaption = "DisabledCraftWindowSlotCaption";

    public static readonly StringName SlotCounter = "CraftWindowSlotCounter";

    public static readonly StringName ShortSlotCounter = "ShortCraftWindowSlotCounter";

    public static readonly StringName EmptySlotCounter = "EmptyCraftWindowSlotCounter";

    public static readonly StringName Plus = "CraftWindowPlus";

    public static readonly StringName MaterialSection = "CraftWindowMaterialSection";

    public static readonly StringName ProductArrow = "CraftWindowProductArrow";

    public static readonly StringName ProductName = "CraftWindowProductName";

    public static readonly StringName MadeProductName = "MadeCraftWindowProductName";

    public static readonly StringName RepeatLabel = "CraftWindowRepeatLabel";

    public static readonly StringName RepeatCount = "CraftWindowRepeatCount";

    public static readonly StringName ReadOnlyRepeatCount = "ReadOnlyCraftWindowRepeatCount";

    public static readonly StringName RepeatCountText = "CraftWindowRepeatCountText";

    public static readonly StringName DisabledRepeatCountText = "DisabledCraftWindowRepeatCountText";

    private const int CaptionFontSize = 12;

    private const int PlusFontSize = 16;

    private const int ProductArrowFontSize = 16;

    private const int ProductNameFontSize = 14;

    private const int RepeatFontSize = 13;

    private const int MaterialSectionTopMargin = Spacing.Space12;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, SlotCaption, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), CaptionFontSize);
        LabelStyleFactory.AddVariant(theme, PrimarySlotCaption, SlotCaption, context.Get(ThemeRegistry.TextPrimary));
        LabelStyleFactory.AddVariant(theme, DisabledSlotCaption, SlotCaption, context.Get(ThemeRegistry.TextDisabled));

        LabelStyleFactory.AddVariant(theme, SlotCounter, ItemCellStyle.Count);
        LabelStyleFactory.AddVariant(theme, ShortSlotCounter, ItemCellStyle.Count,
            context.Get(ThemeRegistry.StatusWarning));
        LabelStyleFactory.AddVariant(theme, EmptySlotCounter, ItemCellStyle.Count,
            context.Get(ThemeRegistry.TextTertiary));

        LabelStyleFactory.Add(theme, Plus, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), PlusFontSize);

        theme.SetTypeVariation(MaterialSection, PanelContainerType);
        theme.SetStylebox("panel", MaterialSection, StyleBoxFactory.CreateTopDivider(
            context.Get(ThemeRegistry.WindowDivider), context.Get(ThemeRegistry.BorderWidth),
            MaterialSectionTopMargin));

        LabelStyleFactory.AddVariant(theme, ProductArrow, IconStyle.Icon, context.Get(ThemeRegistry.TextTertiary),
            fontSize: ProductArrowFontSize);
        LabelStyleFactory.Add(theme, ProductName, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), ProductNameFontSize);
        LabelStyleFactory.AddVariant(theme, MadeProductName, ProductName, context.Get(ThemeRegistry.RarityWhite));

        BuildRepeatCount(theme, context);
    }

    private static void BuildRepeatCount(Theme theme, ThemeContext context)
    {
        var borderWidth = context.Get(ThemeRegistry.BorderWidth);
        var radius = context.Get(ThemeRegistry.ControlRadius);

        LabelStyleFactory.Add(theme, RepeatLabel, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), RepeatFontSize);

        theme.SetTypeVariation(RepeatCount, PanelContainerType);
        theme.SetStylebox("panel", RepeatCount, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.FieldBackground), context.Get(ThemeRegistry.FieldBorder), borderWidth, radius));
        theme.SetTypeVariation(ReadOnlyRepeatCount, RepeatCount);
        theme.SetStylebox("panel", ReadOnlyRepeatCount, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.FieldBackgroundReadOnly), context.Get(ThemeRegistry.FieldBorderReadOnly),
            borderWidth, radius));

        LabelStyleFactory.Add(theme, RepeatCountText, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), RepeatFontSize);
        LabelStyleFactory.AddVariant(theme, DisabledRepeatCountText, RepeatCountText,
            context.Get(ThemeRegistry.TextDisabled));
    }
}
