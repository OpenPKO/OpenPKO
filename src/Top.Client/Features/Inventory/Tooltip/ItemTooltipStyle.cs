using System.Collections.Generic;
using Godot;
using Top.Client.UI;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Inventory.Tooltip;

public static class ItemTooltipStyle
{
    public static readonly StringName Tooltip = "ItemTooltip";

    public static readonly StringName Lines = "ItemTooltipLines";

    public static readonly StringName Row = "ItemTooltipRow";

    public static readonly StringName LevelChip = "ItemTooltipLevelChip";

    public static readonly StringName EquippedChip = "ItemTooltipEquippedChip";

    public static readonly StringName ItemTypeChip = "ItemTooltipItemTypeChip";

    public static readonly StringName RestrictionChip = "ItemTooltipRestrictionChip";

    public static readonly StringName Footer = "ItemTooltipFooter";

    public static readonly StringName GemLevel = "ItemTooltipGemLevel";

    public static readonly StringName CurrentGemLevel = "CurrentItemTooltipGemLevel";

    public static readonly StringName Name = "ItemTooltipName";

    public static readonly StringName GreyName = "GreyItemTooltipName";

    public static readonly StringName GreenName = "GreenItemTooltipName";

    public static readonly StringName PurpleName = "PurpleItemTooltipName";

    public static readonly StringName RedOrangeName = "RedOrangeItemTooltipName";

    public static readonly StringName GoldName = "GoldItemTooltipName";

    public static readonly StringName QuestName = "QuestItemTooltipName";

    public static readonly StringName GemName = "GemItemTooltipName";

    public static readonly IReadOnlyDictionary<ColorKey, StringName> RarityNames = new Dictionary<ColorKey, StringName>
    {
        [ThemeRegistry.RarityWhite] = Name,
        [ThemeRegistry.RarityGrey] = GreyName,
        [ThemeRegistry.RarityGreen] = GreenName,
        [ThemeRegistry.RarityPurple] = PurpleName,
        [ThemeRegistry.RarityRedOrange] = RedOrangeName,
        [ThemeRegistry.RarityGold] = GoldName
    };

    public static readonly StringName TypeLine = "ItemTooltipTypeLine";

    public static readonly StringName LevelChipText = "ItemTooltipLevelChipText";

    public static readonly StringName EquippedChipText = "ItemTooltipEquippedChipText";

    public static readonly StringName ItemTypeChipText = "ItemTooltipItemTypeChipText";

    public static readonly StringName RestrictionChipText = "ItemTooltipRestrictionChipText";

    public static readonly StringName Text = "ItemTooltipText";

    public static readonly StringName DescriptionText = "DescriptionItemTooltipText";

    public static readonly StringName LabelText = "LabelItemTooltipText";

    public static readonly StringName ItemTypesHeadingText = "ItemTypesHeadingItemTooltipText";

    public static readonly StringName GemLevelText = "GemLevelItemTooltipText";

    public static readonly StringName CurrentGemLevelText = "CurrentGemLevelItemTooltipText";

    public static readonly StringName WornStatText = "WornStatItemTooltipText";

    public static readonly StringName RequirementText = "RequirementItemTooltipText";

    public static readonly StringName UnmetRequirementText = "UnmetRequirementItemTooltipText";

    public static readonly StringName BonusText = "BonusItemTooltipText";

    public static readonly StringName StaminaText = "StaminaItemTooltipText";

    public static readonly StringName GrowthText = "GrowthItemTooltipText";

    public static readonly StringName FullGrowthText = "FullGrowthItemTooltipText";

    public static readonly StringName EmptySocketText = "EmptySocketItemTooltipText";

    public static readonly StringName SocketGemText = "SocketGemItemTooltipText";

    public static readonly StringName SocketBonusText = "SocketBonusItemTooltipText";

    public static readonly StringName LockedText = "LockedItemTooltipText";

    public static readonly StringName ExpiryText = "ExpiryItemTooltipText";

    public static readonly StringName LastDayExpiryText = "LastDayExpiryItemTooltipText";

    public static readonly StringName ExpiredExpiryText = "ExpiredExpiryItemTooltipText";

    public static readonly StringName SocketRingColorName = "socket_ring_color";

    public const int TextWidth = 266;

    public const int LineGap = Spacing.Space2;

    private const int NameFontSize = 16;

    private const int TextFontSize = 14;

    private const int SmallTextFontSize = 13;

    private const int TypeLineFontSize = 12;

    private const int ChipFontSize = 12;

    private const int EquippedChipFontSize = 11;

    private const int EquippedChipGlyphSpacing = 1;

    private const int ContentMargin = Spacing.Space12;

    private const int ChipHorizontalContentMargin = Spacing.Space8;

    private const int ChipVerticalContentMargin = Spacing.Space2;

    private const int FooterTopContentMargin = Spacing.Space8;

    private const int GemLevelVerticalContentMargin = Spacing.Space2;

    private const int GemLevelOverhang = 6;

    private const float CurrentGemLevelFillAlpha = 0.22f;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName VBoxType = "VBoxContainer";

    private static readonly StringName HBoxType = "HBoxContainer";

    private static readonly StringName LabelType = "Label";

    public static void Build(Theme theme, ThemeContext context)
    {
        BuildPanels(theme, context);
        BuildChips(theme, context);
        BuildNames(theme, context);
        BuildTexts(theme, context);

        theme.SetTypeVariation(Lines, VBoxType);
        theme.SetConstant("separation", Lines, LineGap);

        theme.SetTypeVariation(Row, HBoxType);
        theme.SetConstant("separation", Row, Spacing.Space20);
    }

    private static void BuildPanels(Theme theme, ThemeContext context)
    {
        var shadow = context.Get(ThemeRegistry.ItemTooltipShadow);
        var panel = StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.ItemTooltipBackground),
            context.Get(ThemeRegistry.ItemTooltipBorder),
            (int)context.Get(ThemeRegistry.BorderWidth),
            (int)context.Get(ThemeRegistry.ItemTooltipRadius),
            ContentMargin,
            ContentMargin);

        panel.ShadowColor = context.Get(ThemeRegistry.ItemTooltipShadowColor);
        panel.ShadowSize = shadow.Size;
        panel.ShadowOffset = shadow.Offset;

        theme.SetTypeVariation(Tooltip, PanelContainerType);
        theme.SetStylebox("panel", Tooltip, panel);
        theme.SetColor(SocketRingColorName, Tooltip, context.Get(ThemeRegistry.ItemTooltipSocketRing));

        theme.SetTypeVariation(Footer, PanelContainerType);
        theme.SetStylebox("panel", Footer, StyleBoxFactory.CreateTopDivider(
            context.Get(ThemeRegistry.ItemTooltipDivider),
            (int)context.Get(ThemeRegistry.BorderWidth),
            FooterTopContentMargin));

        var currentGemLevel = StyleBoxFactory.CreateFlat(
            new Color(Colors.White, CurrentGemLevelFillAlpha),
            (int)context.Get(ThemeRegistry.ItemTooltipChipRadius),
            verticalMargin: GemLevelVerticalContentMargin);

        currentGemLevel.ExpandMarginLeft = GemLevelOverhang;
        currentGemLevel.ExpandMarginRight = GemLevelOverhang;

        theme.SetTypeVariation(GemLevel, PanelContainerType);
        theme.SetStylebox("panel", GemLevel,
            StyleBoxFactory.CreateEmpty(verticalMargin: GemLevelVerticalContentMargin));

        theme.SetTypeVariation(CurrentGemLevel, GemLevel);
        theme.SetStylebox("panel", CurrentGemLevel, currentGemLevel);
    }

    private static void BuildChips(Theme theme, ThemeContext context)
    {
        var radius = (int)context.Get(ThemeRegistry.ItemTooltipChipRadius);

        theme.SetTypeVariation(LevelChip, PanelContainerType);
        theme.SetStylebox("panel", LevelChip, CreateOutlinedChip(context, ThemeRegistry.ItemTooltipLevelChipBorder));

        theme.SetTypeVariation(ItemTypeChip, PanelContainerType);
        theme.SetStylebox("panel", ItemTypeChip,
            CreateOutlinedChip(context, ThemeRegistry.ItemTooltipItemTypeChipBorder));

        theme.SetTypeVariation(EquippedChip, PanelContainerType);
        theme.SetStylebox("panel", EquippedChip, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.ItemTooltipEquippedChipBackground), radius, ChipHorizontalContentMargin,
            ChipVerticalContentMargin));

        theme.SetTypeVariation(RestrictionChip, PanelContainerType);
        theme.SetStylebox("panel", RestrictionChip, StyleBoxFactory.CreateFlat(
            context.Get(ThemeRegistry.ItemTooltipRestrictionChipBackground), radius, ChipHorizontalContentMargin));

        SetChipText(theme, context, LevelChipText, ThemeRegistry.ItemTooltipTextPrimary);
        SetChipText(theme, context, ItemTypeChipText, ThemeRegistry.ItemTooltipTextSecondary);
        SetChipText(theme, context, RestrictionChipText, ThemeRegistry.ItemTooltipTextError);
        SetLabel(theme, EquippedChipText, context.Get(ThemeRegistry.ItemTooltipEquippedChipText),
            context.Get(ThemeRegistry.Body, FontWeight.Bold, EquippedChipGlyphSpacing), EquippedChipFontSize);
    }

    private static void BuildNames(Theme theme, ThemeContext context)
    {
        SetLabel(theme, Name, context.Get(ThemeRegistry.RarityWhite),
            context.Get(ThemeRegistry.Body, FontWeight.Bold), NameFontSize);

        foreach (var (key, variation) in RarityNames)
        {
            if (key != ThemeRegistry.RarityWhite)
            {
                SetDerivedLabel(theme, variation, Name, context.Get(key));
            }
        }

        SetDerivedLabel(theme, QuestName, Name, context.Get(ThemeRegistry.QuestItem));
        SetDerivedLabel(theme, GemName, Name, Colors.White);

        SetLabel(theme, TypeLine, context.Get(ThemeRegistry.ItemTooltipTextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), TypeLineFontSize);
    }

    private static void BuildTexts(Theme theme, ThemeContext context)
    {
        SetLabel(theme, Text, context.Get(ThemeRegistry.ItemTooltipTextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), TextFontSize);

        SetDerivedLabel(theme, DescriptionText, Text, context.Get(ThemeRegistry.ItemTooltipTextSecondary));
        SetDerivedLabel(theme, LabelText, Text, context.Get(ThemeRegistry.ItemTooltipTextLabel));
        SetDerivedLabel(theme, WornStatText, Text, context.Get(ThemeRegistry.ItemTooltipTextWarning));
        SetDerivedLabel(theme, RequirementText, Text, context.Get(ThemeRegistry.ItemTooltipTextSecondary));
        SetDerivedLabel(theme, UnmetRequirementText, Text, context.Get(ThemeRegistry.ItemTooltipTextError));
        SetDerivedLabel(theme, BonusText, Text, context.Get(ThemeRegistry.ItemTooltipTextBonus));
        SetDerivedLabel(theme, StaminaText, Text, context.Get(ThemeRegistry.FairyStamina));
        SetDerivedLabel(theme, GrowthText, Text, context.Get(ThemeRegistry.FairyGrowth));
        SetDerivedLabel(theme, FullGrowthText, Text, context.Get(ThemeRegistry.FairyGrowthFull));
        SetDerivedLabel(theme, EmptySocketText, Text, context.Get(ThemeRegistry.ItemTooltipTextTertiary));
        SetDerivedLabel(theme, SocketGemText, Text, Colors.White);
        SetDerivedLabel(theme, SocketBonusText, Text, context.Get(ThemeRegistry.ItemTooltipSocketBonus));

        SetDerivedLabel(theme, ItemTypesHeadingText, Text, context.Get(ThemeRegistry.ItemTooltipTextSecondary));
        theme.SetFontSize("font_size", ItemTypesHeadingText, SmallTextFontSize);

        SetDerivedLabel(theme, GemLevelText, Text, context.Get(ThemeRegistry.ItemTooltipTextTertiary));
        theme.SetFontSize("font_size", GemLevelText, SmallTextFontSize);

        SetDerivedLabel(theme, CurrentGemLevelText, GemLevelText,
            context.Get(ThemeRegistry.ItemTooltipGemLevelTextCurrent));
        theme.SetFont("font", CurrentGemLevelText, context.Get(ThemeRegistry.Body, FontWeight.Bold));

        SetDerivedLabel(theme, LockedText, Text, context.Get(ThemeRegistry.ItemTooltipTextLocked));
        theme.SetFont("font", LockedText, context.Get(ThemeRegistry.Body, FontWeight.Bold));

        SetDerivedLabel(theme, ExpiryText, Text, context.Get(ThemeRegistry.ItemTooltipTextSuccess));
        theme.SetFont("font", ExpiryText, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        SetDerivedLabel(theme, LastDayExpiryText, ExpiryText, context.Get(ThemeRegistry.ItemTooltipTextWarning));
        SetDerivedLabel(theme, ExpiredExpiryText, ExpiryText, context.Get(ThemeRegistry.ItemTooltipTextError));
    }

    private static StyleBoxFlat CreateOutlinedChip(ThemeContext context, ColorKey border)
    {
        var chip = StyleBoxFactory.CreateBordered(
            Colors.Transparent,
            context.Get(border),
            (int)context.Get(ThemeRegistry.BorderWidth),
            (int)context.Get(ThemeRegistry.ItemTooltipChipRadius),
            ChipHorizontalContentMargin,
            ChipVerticalContentMargin);

        chip.DrawCenter = false;

        return chip;
    }

    private static void SetChipText(Theme theme, ThemeContext context, StringName type, ColorKey color)
    {
        SetLabel(theme, type, context.Get(color), context.Get(ThemeRegistry.Body, FontWeight.SemiBold), ChipFontSize);
    }

    private static void SetLabel(Theme theme, StringName type, Color color, Font font, int fontSize)
    {
        theme.SetTypeVariation(type, LabelType);
        theme.SetColor("font_color", type, color);
        theme.SetFont("font", type, font);
        theme.SetFontSize("font_size", type, fontSize);
    }

    private static void SetDerivedLabel(Theme theme, StringName type, StringName baseType, Color color)
    {
        theme.SetTypeVariation(type, baseType);
        theme.SetColor("font_color", type, color);
    }
}
