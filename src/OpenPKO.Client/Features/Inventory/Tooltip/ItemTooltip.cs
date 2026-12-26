using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Inventory.Tooltip;

public partial class ItemTooltip : PanelContainer
{
    private const float SectionGap = Spacing.Space8;

    private const float FirstRowGap = Spacing.Space4;

    private const float NoteGap = Spacing.Space4;

    private const float SocketSize = 11f;

    private const int SocketRingWidth = 2;

    private const float ItemTypeRowGap = Spacing.Space4;

    private const float GemLevelListGap = Spacing.Space4;

    private const int TextWidth = 266;

    private const int ChipSeparation = Spacing.Space4;

    private const int SocketSeparation = Spacing.Space8;

    private const int RowSeparation = Spacing.Space20;

    private const int FooterRowSeparation = Spacing.Space24;

    private const int GoldIconSeparation = 6;

    private const float GoldIconSize = 12f;

    private const string DigitSample = "0";

    private static readonly StringName FontName = "font";

    private static readonly StringName FontSizeName = "font_size";

    private static readonly StringName FontRidKey = "font_rid";

    private static readonly StringName IndexKey = "index";

    private static readonly LocalizedText BlockedSlotName = new("inventory.tooltip.blocked-name");

    private static readonly LocalizedText BlockedSlotTypeLine = new("inventory.tooltip.blocked-type");

    private static readonly LocalizedText BlockedSlotText = new("inventory.tooltip.blocked-text");

    private static readonly RestrictionText[] RestrictionTexts =
    [
        new(ItemRestrictions.Trade, new LocalizedText("inventory.tooltip.restriction.trade")),
        new(ItemRestrictions.Throw, new LocalizedText("inventory.tooltip.restriction.throw")),
        new(ItemRestrictions.Delete, new LocalizedText("inventory.tooltip.restriction.delete")),
    ];

    private readonly List<Control> _sections = [];

    private Action? _contentBuilder;

    private Localizer _localizer = null!;

    [Export] public Container Lines { get; set; } = null!;

    [Export] public Control EquippedChip { get; set; } = null!;

    [Export] public Label EquippedLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Control LevelChip { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label TypeLine { get; set; } = null!;

    [Export] public Texture2D GoldIcon { get; set; } = null!;

    private int LineGap => Lines.GetThemeConstant("separation");

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged && Visible && _contentBuilder != null)
        {
            Callable.From(RebuildContent).CallDeferred();
        }
    }

    public void ShowItem(ItemDescription description)
    {
        _contentBuilder = () => ShowItem(description);

        EquippedChip.Hide();
        ShowDescription(description);
    }

    public void ShowEquippedItem(ItemDescription description, LocalizedText slotName)
    {
        _contentBuilder = () => ShowEquippedItem(description, slotName);

        EquippedLabel.Text = _localizer.Text("inventory.tooltip.equipped",
            new Dictionary<string, object> { ["slot"] = _localizer.Text(slotName) });
        EquippedChip.Show();
        ShowDescription(description);
    }

    public void ShowBlockedSlot()
    {
        _contentBuilder = ShowBlockedSlot;

        ClearSections();

        EquippedChip.Hide();
        NameLabel.Text = _localizer.Text(BlockedSlotName);
        SetNameStyle(ItemTooltipStyle.Name, Colors.White);
        LevelChip.Hide();
        ShowTypeLine(_localizer.Text(BlockedSlotTypeLine));
        AddText(_localizer.Text(BlockedSlotText));
        Show();
    }

    private void ShowDescription(ItemDescription description)
    {
        ClearSections();

        NameLabel.Text = description.Name;
        SetNameStyle(NameVariationOf(description), description.GemColor ?? Colors.White);
        LevelChip.Visible = description.Level != null;
        LevelLabel.Text = _localizer.Text("inventory.tooltip.level",
            new Dictionary<string, object> { ["level"] = description.Level ?? 0 });
        ShowTypeLine(description.ApparelSlotLine != null ? _localizer.Text(description.ApparelSlotLine) : description.TypeLine);

        if (description.Text != null)
        {
            AddText(description.Text);
        }

        AddItemTypes(description.ItemTypes);
        AddGemLevels(description.GemLevels, NameColor(), description.ItemTypes.Count > 0);
        AddRows(description.Rows);
        AddSockets(description.Sockets);
        AddRestrictions(description.Restrictions);
        AddFooter(description);

        if (description.Expiry != null)
        {
            AddGap(SectionGap);
            AddLabel(_localizer.Text(description.Expiry.Text), ExpiryVariationOf(description.Expiry.Stage));
        }

        if (description.IsLocked)
        {
            AddGap(NoteGap);
            AddLabel(_localizer.Text("inventory.tooltip.locked"), ItemTooltipStyle.LockedText);
        }

        Show();
    }

    private void SetNameStyle(StringName variation, Color contentColor)
    {
        NameLabel.ThemeTypeVariation = variation;
        NameLabel.SelfModulate = contentColor;
    }

    private static StringName NameVariationOf(ItemDescription description)
    {
        return description switch
        {
            { GemColor: not null } => ItemTooltipStyle.GemName,
            { IsQuestItem: true } => ItemTooltipStyle.QuestName,
            _ => ItemTooltipStyle.RarityNames[ItemRarityColors.KeyOf(description.Rarity)],
        };
    }

    private Color NameColor()
    {
        return NameLabel.GetThemeColor("font_color") * NameLabel.SelfModulate;
    }

    private static StringName RowVariationOf(ItemRowKind kind)
    {
        return kind switch
        {
            ItemRowKind.WornStat => ItemTooltipStyle.WornStatText,
            ItemRowKind.Requirement => ItemTooltipStyle.RequirementText,
            ItemRowKind.UnmetRequirement => ItemTooltipStyle.UnmetRequirementText,
            ItemRowKind.Bonus => ItemTooltipStyle.BonusText,
            ItemRowKind.Stamina => ItemTooltipStyle.StaminaText,
            ItemRowKind.Growth => ItemTooltipStyle.GrowthText,
            ItemRowKind.FullGrowth => ItemTooltipStyle.FullGrowthText,
            _ => ItemTooltipStyle.Text,
        };
    }

    private static StringName ExpiryVariationOf(ItemExpiryStage stage)
    {
        return stage switch
        {
            ItemExpiryStage.LastDay => ItemTooltipStyle.LastDayExpiryText,
            ItemExpiryStage.Expired => ItemTooltipStyle.ExpiredExpiryText,
            _ => ItemTooltipStyle.ExpiryText,
        };
    }

    private static ItemRowGroup GroupOf(ItemRowKind kind)
    {
        return kind switch
        {
            ItemRowKind.Requirement or ItemRowKind.UnmetRequirement => ItemRowGroup.Requirements,
            ItemRowKind.Bonus => ItemRowGroup.Bonuses,
            _ => ItemRowGroup.Stats,
        };
    }

    private void ShowTypeLine(string? typeLine)
    {
        TypeLine.Text = typeLine ?? string.Empty;
        TypeLine.Visible = typeLine != null;
    }

    private void AddText(string text)
    {
        AddGap(NoteGap);

        var label = AddLabel(text, ItemTooltipStyle.DescriptionText);
        var font = label.GetThemeFont("font");
        var fontSize = label.GetThemeFontSize("font_size");

        if (font.GetStringSize(text, fontSize: fontSize).X > TextWidth)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(TextWidth, 0f);
        }
    }

    private void AddItemTypes(IReadOnlyList<string> itemTypes)
    {
        if (itemTypes.Count == 0)
        {
            return;
        }

        AddGap(SectionGap);

        var chipMargin = GetThemeStylebox("panel", ItemTooltipStyle.ItemTypeChip).GetMinimumSize().X;
        var row = AddItemTypeRow();
        var fitsText = _localizer.Text("inventory.tooltip.fits");
        var rowWidth = MeasureText(fitsText, ItemTooltipStyle.ItemTypesHeadingText);

        row.AddChild(BuildCentredLabel(fitsText, ItemTooltipStyle.ItemTypesHeadingText));

        foreach (var itemType in itemTypes)
        {
            var chipWidth = MeasureText(itemType, ItemTooltipStyle.ItemTypeChipText) + chipMargin;

            if (rowWidth + ChipSeparation + chipWidth > TextWidth)
            {
                AddGap(ItemTypeRowGap + LineGap * 2f);
                row = AddItemTypeRow();
                rowWidth = chipWidth;
            }
            else
            {
                rowWidth += ChipSeparation + chipWidth;
            }

            var chip = new PanelContainer
            {
                ThemeTypeVariation = ItemTooltipStyle.ItemTypeChip,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore,
            };

            chip.AddChild(BuildLabel(itemType, ItemTooltipStyle.ItemTypeChipText));
            row.AddChild(chip);
        }
    }

    private HBoxContainer AddItemTypeRow()
    {
        var line = BuildRow(ChipSeparation);

        AddSection(line);

        return line;
    }

    private static Label BuildCentredLabel(string text, StringName variation)
    {
        var label = BuildLabel(text, variation);

        label.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        return label;
    }

    private float MeasureText(string text, StringName variation)
    {
        return GetThemeFont("font", variation).GetStringSize(text, fontSize: GetThemeFontSize("font_size", variation))
            .X;
    }

    private void AddGemLevels(IReadOnlyList<ItemGemLevel> gemLevels, Color gemColor, bool isAfterItemTypes)
    {
        if (gemLevels.Count == 0)
        {
            return;
        }

        AddGap(isAfterItemTypes ? GemLevelListGap : SectionGap);

        foreach (var gemLevel in gemLevels)
        {
            var variation = gemLevel.IsCurrent ? ItemTooltipStyle.CurrentGemLevelText : ItemTooltipStyle.GemLevelText;
            var row = new PanelContainer
            {
                ThemeTypeVariation = gemLevel.IsCurrent ? ItemTooltipStyle.CurrentGemLevel : ItemTooltipStyle.GemLevel,
                SelfModulate = gemColor,
                MouseFilter = MouseFilterEnum.Ignore,
            };

            row.AddChild(BuildPair(_localizer.Text("inventory.tooltip.level",
                    new Dictionary<string, object> { ["level"] = gemLevel.Level }),
                BonusText(gemLevel.Bonuses), variation, variation, RowSeparation));
            AddSection(row);
        }
    }

    private string BonusText(IReadOnlyList<ItemRow> bonuses)
    {
        return string.Join(", ", bonuses.Select(bonus => $"{_localizer.Text(bonus.Label)} {bonus.Value}"));
    }

    private void AddRows(IReadOnlyList<ItemRow> rows)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            if (index == 0)
            {
                AddGap(FirstRowGap);
            }
            else if (GroupOf(rows[index].Kind) != GroupOf(rows[index - 1].Kind))
            {
                AddGap(SectionGap);
            }

            var variation = RowVariationOf(rows[index].Kind);

            AddSection(BuildPair(_localizer.Text(rows[index].Label), rows[index].Value, variation, variation,
                RowSeparation));
        }
    }

    private void AddSockets(IReadOnlyList<ItemSocket?> sockets)
    {
        if (sockets.Count == 0)
        {
            return;
        }

        AddGap(SectionGap);

        foreach (var socket in sockets)
        {
            var row = BuildRow(SocketSeparation);
            var gemColor = socket?.Color ?? Colors.Transparent;

            row.AddChild(BuildSocketDot(gemColor, socket == null));
            row.AddChild(socket != null
                ? BuildLabel(_localizer.Text(socket.Name), ItemTooltipStyle.SocketGemText, gemColor, isExpanding: true)
                : BuildLabel(_localizer.Text("inventory.tooltip.empty-socket"), ItemTooltipStyle.EmptySocketText, isExpanding: true));

            if (socket is { Bonuses.Count: > 0 })
            {
                row.AddChild(BuildLabel(BonusText(socket.Bonuses), ItemTooltipStyle.SocketBonusText));
            }

            AddSection(row);
        }
    }

    private Control BuildSocketDot(Color gemColor, bool isEmpty)
    {
        var ringColor = GetThemeColor(ItemTooltipStyle.SocketRingColorName);
        var dot = new Control
        {
            CustomMinimumSize = new Vector2(SocketSize, SocketSize),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };

        dot.Draw += () =>
        {
            var centre = dot.Size / 2f;

            if (isEmpty)
            {
                dot.DrawCircle(centre, (SocketSize - SocketRingWidth) / 2f, ringColor, false, SocketRingWidth,
                    true);
            }
            else
            {
                dot.DrawCircle(centre, SocketSize / 2f, gemColor, true, -1f, true);
            }
        };

        return dot;
    }

    private void AddRestrictions(ItemRestrictions restrictions)
    {
        if (restrictions == ItemRestrictions.None)
        {
            return;
        }

        AddGap(SectionGap);

        var row = BuildRow(ChipSeparation);

        foreach (var (restriction, text) in RestrictionTexts)
        {
            if (restrictions.HasFlag(restriction))
            {
                var chip = new PanelContainer
                {
                    ThemeTypeVariation = ItemTooltipStyle.RestrictionChip, MouseFilter = MouseFilterEnum.Ignore,
                };

                chip.AddChild(BuildLabel(_localizer.Text(text), ItemTooltipStyle.RestrictionChipText));
                row.AddChild(chip);
            }
        }

        AddSection(row);
    }

    private void AddFooter(ItemDescription description)
    {
        var rows = new List<FooterRow>();

        if (description.Stack != null)
        {
            rows.Add(new FooterRow(_localizer.Text("inventory.tooltip.stack"), description.Stack, HasGoldIcon: false));
        }

        if (description.TradeValue != null)
        {
            rows.Add(new FooterRow(_localizer.Text("inventory.tooltip.trade-value"),
                _localizer.Text("inventory.tooltip.trade-value-amount",
                    new Dictionary<string, object> { ["amount"] = description.TradeValue.Value }), HasGoldIcon: true));
        }

        if (rows.Count == 0)
        {
            return;
        }

        AddGap(SectionGap);

        var footer = new PanelContainer
        {
            ThemeTypeVariation = ItemTooltipStyle.Footer, MouseFilter = MouseFilterEnum.Ignore,
        };
        var footerLines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };

        footerLines.AddThemeConstantOverride("separation", LineGap);

        foreach (var (key, value, hasGoldIcon) in rows)
        {
            var row = BuildRow(FooterRowSeparation);

            row.AddChild(BuildLabel(key, ItemTooltipStyle.LabelText, isExpanding: true));
            row.AddChild(hasGoldIcon ? BuildGoldAmount(value) : BuildLabel(value, ItemTooltipStyle.Text));
            footerLines.AddChild(row);
        }

        footer.AddChild(footerLines);
        AddSection(footer);
    }

    private static HBoxContainer BuildPair(string key, string value, StringName keyVariation,
        StringName valueVariation, int separation)
    {
        var row = BuildRow(separation);

        row.AddChild(BuildLabel(key, keyVariation, isExpanding: true));
        row.AddChild(BuildLabel(value, valueVariation));

        return row;
    }

    private HBoxContainer BuildGoldAmount(string value)
    {
        var amount = BuildRow(GoldIconSeparation);

        var slot = new Control
        {
            CustomMinimumSize = new Vector2(GoldIconSize, GoldIconSize),
            MouseFilter = MouseFilterEnum.Ignore,
        };

        slot.AddChild(new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Texture = GoldIcon,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            Position = new Vector2(0f, MeasureDigitCenter() - (GoldIconSize / 2f)),
            Size = new Vector2(GoldIconSize, GoldIconSize),
            MouseFilter = MouseFilterEnum.Ignore,
        });
        amount.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        amount.AddChild(slot);
        amount.AddChild(BuildLabel(value, ItemTooltipStyle.Text));

        return amount;
    }

    private float MeasureDigitCenter()
    {
        var font = GetThemeFont(FontName, ItemTooltipStyle.Text);
        var fontSize = GetThemeFontSize(FontSizeName, ItemTooltipStyle.Text);
        var textServer = TextServerManager.GetPrimaryInterface();
        var line = new TextLine();

        line.AddString(DigitSample, font, fontSize);

        var glyph = textServer.ShapedTextGetGlyphs(line.GetRid())[0];
        var fontRid = glyph[FontRidKey].AsRid();
        var size = new Vector2I(glyph[FontSizeName].AsInt32(), 0);
        var index = glyph[IndexKey].AsInt64();

        textServer.FontRenderGlyph(fontRid, size, index);

        return font.GetAscent(fontSize) + textServer.FontGetGlyphOffset(fontRid, size, index).Y +
               (textServer.FontGetGlyphSize(fontRid, size, index).Y / 2f);
    }

    private static HBoxContainer BuildRow(int separation)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };

        row.AddThemeConstantOverride("separation", separation);

        return row;
    }

    private static Label BuildLabel(string text, StringName variation, Color? contentColor = null,
        bool isExpanding = false)
    {
        return new Label
        {
            Text = text,
            ThemeTypeVariation = variation,
            SelfModulate = contentColor ?? Colors.White,
            MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = isExpanding ? SizeFlags.ExpandFill : SizeFlags.ShrinkEnd,
        };
    }

    private Label AddLabel(string text, StringName variation)
    {
        var label = BuildLabel(text, variation, isExpanding: true);

        AddSection(label);

        return label;
    }

    private void AddGap(float gap)
    {
        AddSection(new Control
        {
            CustomMinimumSize = new Vector2(0f, gap - LineGap * 2f),
            MouseFilter = MouseFilterEnum.Ignore,
        });
    }

    private void AddSection(Control section)
    {
        Lines.AddChild(section);
        _sections.Add(section);
    }

    private void RebuildContent()
    {
        if (Visible)
        {
            _contentBuilder?.Invoke();
        }
    }

    private void ClearSections()
    {
        foreach (var section in _sections)
        {
            Lines.RemoveChild(section);
            section.QueueFree();
        }

        _sections.Clear();
    }

    private record RestrictionText(ItemRestrictions Restriction, LocalizedText Text);

    private record FooterRow(string Key, string Value, bool HasGoldIcon);

    private enum ItemRowGroup
    {
        Stats,
        Requirements,
        Bonuses,
    }
}
