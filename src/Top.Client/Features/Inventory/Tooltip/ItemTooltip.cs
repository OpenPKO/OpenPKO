using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Top.Client.UI;

namespace Top.Client.Features.Inventory.Tooltip;

public partial class ItemTooltip : PanelContainer
{
    private const float SectionGap = Spacing.Space8;

    private const float FirstRowGap = Spacing.Space4;

    private const float NoteGap = Spacing.Space4;

    private const float SocketSize = 11f;

    private const int SocketRingWidth = 2;

    private const float ItemTypeRowGap = Spacing.Space4;

    private const float GemLevelListGap = Spacing.Space4;

    private const string BlockedSlotName = "Locked slot";

    private const string BlockedSlotTypeLine = "Bag";

    private const string BlockedSlotText = "Use an inventory expansion item to unlock 4 more slots.";

    private static readonly (ItemRestrictions Restriction, string Text)[] RestrictionTexts =
    [
        (ItemRestrictions.Trade, "Can't trade"),
        (ItemRestrictions.Throw, "Can't throw"),
        (ItemRestrictions.Delete, "Can't delete"),
    ];

    private readonly List<Control> _sections = [];

    private Action? _contentBuilder;

    [Export] public Container Lines { get; set; } = null!;

    [Export] public Control EquippedChip { get; set; } = null!;

    [Export] public Label EquippedLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Control LevelChip { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label TypeLine { get; set; } = null!;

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

    public void ShowEquippedItem(ItemDescription description, string slotName)
    {
        _contentBuilder = () => ShowEquippedItem(description, slotName);

        EquippedLabel.Text = $"Equipped · {slotName}";
        EquippedChip.Show();
        ShowDescription(description);
    }

    public void ShowBlockedSlot()
    {
        _contentBuilder = ShowBlockedSlot;

        ClearSections();

        EquippedChip.Hide();
        NameLabel.Text = BlockedSlotName;
        ShowNameStyle(ItemTooltipStyle.Name, Colors.White);
        LevelChip.Hide();
        ShowTypeLine(BlockedSlotTypeLine);
        AddText(BlockedSlotText);
        Show();
    }

    private void ShowDescription(ItemDescription description)
    {
        ClearSections();

        NameLabel.Text = description.Name;
        ShowNameStyle(NameVariationOf(description), description.GemColor ?? Colors.White);
        LevelChip.Visible = description.Level != null;
        LevelLabel.Text = string.Create(CultureInfo.InvariantCulture, $"Lv {description.Level}");
        ShowTypeLine(description.TypeLine);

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
            AddLabel(description.Expiry.Text, ExpiryVariationOf(description.Expiry.Stage));
        }

        if (description.IsLocked)
        {
            AddGap(NoteGap);
            AddLabel("Locked", ItemTooltipStyle.LockedText);
        }

        Show();
    }

    private void ShowNameStyle(StringName variation, Color contentColor)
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
        var width = ItemTooltipStyle.TextWidth;
        var font = label.GetThemeFont("font");
        var fontSize = label.GetThemeFontSize("font_size");

        if (font.GetStringSize(text, fontSize: fontSize).X > width)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(width, 0f);
        }
    }

    private void AddItemTypes(IReadOnlyList<string> itemTypes)
    {
        if (itemTypes.Count == 0)
        {
            return;
        }

        AddGap(SectionGap);

        var width = ItemTooltipStyle.TextWidth;
        var chipMargin = GetThemeStylebox("panel", ItemTooltipStyle.ItemTypeChip).GetMinimumSize().X;
        var row = AddItemTypeRow();
        var gap = row.GetThemeConstant("separation");
        var rowWidth = MeasureText("Fits", ItemTooltipStyle.ItemTypesHeadingText);

        row.AddChild(BuildCentredLabel("Fits", ItemTooltipStyle.ItemTypesHeadingText));

        foreach (var itemType in itemTypes)
        {
            var chipWidth = MeasureText(itemType, ItemTooltipStyle.ItemTypeChipText) + chipMargin;

            if (rowWidth + gap + chipWidth > width)
            {
                AddGap(ItemTypeRowGap + ItemTooltipStyle.LineGap * 2f);
                row = AddItemTypeRow();
                rowWidth = chipWidth;
            }
            else
            {
                rowWidth += gap + chipWidth;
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
        var line = new HBoxContainer
        {
            ThemeTypeVariation = BaseControlStyle.HBoxGap4, MouseFilter = MouseFilterEnum.Ignore,
        };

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

            row.AddChild(BuildPair(string.Create(CultureInfo.InvariantCulture, $"Lv {gemLevel.Level}"),
                gemLevel.Bonus, variation, variation, ItemTooltipStyle.Row));
            AddSection(row);
        }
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

            AddSection(BuildPair(rows[index].Key, rows[index].Value, variation, variation, ItemTooltipStyle.Row));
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
            var row = new HBoxContainer
            {
                ThemeTypeVariation = BaseControlStyle.HBoxGap8, MouseFilter = MouseFilterEnum.Ignore,
            };
            var gemColor = socket?.Color ?? Colors.Transparent;

            row.AddChild(BuildSocketDot(gemColor, socket == null));
            row.AddChild(socket != null
                ? BuildLabel(socket.Name, ItemTooltipStyle.SocketGemText, gemColor, isExpanding: true)
                : BuildLabel("Empty socket", ItemTooltipStyle.EmptySocketText, isExpanding: true));

            if (socket?.Bonus != null)
            {
                row.AddChild(BuildLabel(socket.Bonus, ItemTooltipStyle.SocketBonusText));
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

        var row = new HBoxContainer
        {
            ThemeTypeVariation = BaseControlStyle.HBoxGap4, MouseFilter = MouseFilterEnum.Ignore,
        };

        foreach (var (restriction, text) in RestrictionTexts)
        {
            if (restrictions.HasFlag(restriction))
            {
                var chip = new PanelContainer
                {
                    ThemeTypeVariation = ItemTooltipStyle.RestrictionChip, MouseFilter = MouseFilterEnum.Ignore,
                };

                chip.AddChild(BuildLabel(text, ItemTooltipStyle.RestrictionChipText));
                row.AddChild(chip);
            }
        }

        AddSection(row);
    }

    private void AddFooter(ItemDescription description)
    {
        var rows = new List<(string Key, string Value)>();

        if (description.Stack != null)
        {
            rows.Add(("Stack", description.Stack));
        }

        if (description.TradeValue != null)
        {
            rows.Add(("Trade value", description.TradeValue.Value.ToString("N0", CultureInfo.InvariantCulture)));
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
        var footerLines = new VBoxContainer
        {
            ThemeTypeVariation = ItemTooltipStyle.Lines, MouseFilter = MouseFilterEnum.Ignore,
        };

        foreach (var (key, value) in rows)
        {
            footerLines.AddChild(BuildPair(key, value, ItemTooltipStyle.LabelText, ItemTooltipStyle.Text,
                BaseControlStyle.HBoxGap24));
        }

        footer.AddChild(footerLines);
        AddSection(footer);
    }

    private static HBoxContainer BuildPair(string key, string value, StringName keyVariation,
        StringName valueVariation, StringName rowVariation)
    {
        var row = new HBoxContainer { ThemeTypeVariation = rowVariation, MouseFilter = MouseFilterEnum.Ignore };

        row.AddChild(BuildLabel(key, keyVariation, isExpanding: true));
        row.AddChild(BuildLabel(value, valueVariation));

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
            CustomMinimumSize = new Vector2(0f, gap - ItemTooltipStyle.LineGap * 2f),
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

    private enum ItemRowGroup
    {
        Stats,
        Requirements,
        Bonuses,
    }
}
