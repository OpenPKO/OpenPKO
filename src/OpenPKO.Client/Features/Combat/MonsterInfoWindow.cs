using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Combat;

public partial class MonsterInfoWindow : WindowFrame
{
    private const string LevelKey = "monster-info.level";

    private const string ChanceKey = "monster-info.chance";

    private const float PercentPerFraction = 100f;

    private const float CellColumnWidth = 58f;

    private const int CellGap = 4;

    private const int RowGap = 12;

    private static readonly StringName SeparationName = "separation";

    private readonly List<LootCheck> _lootChecks = [];

    private Localizer _localizer = null!;

    private ItemTable _items = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private TextureCache _textures = null!;

    private IReadOnlySet<int> _filteredItemIds = new HashSet<int>();

    private CharacterState? _player;

    private MonsterInfo? _info;

    private float _dropRate = 1f;

    private float _experienceRate = 1f;

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Container StatRows { get; set; } = null!;

    [Export] public Container BehaviourRows { get; set; } = null!;

    [Export] public Container LootCells { get; set; } = null!;

    [Export] public Control QuestLootSection { get; set; } = null!;

    [Export] public Container QuestLootCells { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public PackedScene ItemCellScene { get; set; } = null!;

    [Signal]
    public delegate void LootFilterChangedEventHandler(int itemId, bool isShown);

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Hide;
        VisibilityChanged += () => Tooltip.Hide();
    }

    public void Setup(Localizer localizer, ItemTable items, ItemTooltipMapper itemTooltipMapper,
        TextureCache textures, IReadOnlySet<int> filteredItemIds)
    {
        _localizer = localizer;
        _items = items;
        _itemTooltipMapper = itemTooltipMapper;
        _textures = textures;
        _filteredItemIds = filteredItemIds;

        Tooltip.Setup(localizer);
    }

    public void Open(CharacterEntry monster)
    {
        Title = monster.Name;
        Note = _localizer.Text(LevelKey, new Dictionary<string, object> { ["level"] = monster.Level });

        SetInfo(new MonsterInfo(monster, _items, _player?.Level ?? monster.Level, _dropRate, _experienceRate));
        Show();
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        if (_info != null && _info.PlayerLevel != player.Level)
        {
            SetInfo(_info with { PlayerLevel = player.Level });
        }
    }

    public void SetDropRate(float rate)
    {
        _dropRate = rate;

        if (_info != null)
        {
            SetInfo(_info with { DropRate = rate });
        }
    }

    public void SetExperienceRate(float rate)
    {
        _experienceRate = rate;

        if (_info != null)
        {
            SetInfo(_info with { ExperienceRate = rate });
        }
    }

    private void SetInfo(MonsterInfo info)
    {
        var questLoot = info.QuestLoot;

        _info = info;

        Tooltip.Hide();
        AddRows(StatRows, info.Stats);
        AddRows(BehaviourRows, info.Behaviour);
        _lootChecks.Clear();
        SetCells(LootCells, info.Loot);
        SetCells(QuestLootCells, questLoot);
        ApplyLootFilter();

        QuestLootSection.Visible = questLoot.Count > 0;
    }

    private void AddRows(Container rows, IReadOnlyList<MonsterInfoRow> infoRows)
    {
        while (rows.GetChildCount() < infoRows.Count)
        {
            rows.AddChild(CreateRow());
        }

        for (var index = 0; index < infoRows.Count; index++)
        {
            var row = rows.GetChild(index);

            row.GetChild<Label>(0).Text = _localizer.Text(infoRows[index].Label);
            row.GetChild<Label>(1).Text = _localizer.Text(infoRows[index].Value);
        }
    }

    private static HBoxContainer CreateRow()
    {
        var row = new HBoxContainer();

        row.AddThemeConstantOverride(SeparationName, RowGap);
        row.AddChild(new Label
        {
            ThemeTypeVariation = MonsterInfoWindowStyle.StatName, SizeFlagsHorizontal = SizeFlags.ExpandFill,
        });
        row.AddChild(new Label
        {
            ThemeTypeVariation = MonsterInfoWindowStyle.StatValue, HorizontalAlignment = HorizontalAlignment.Right,
        });

        return row;
    }

    private void SetCells(Container cells, IReadOnlyList<MonsterLoot> loot)
    {
        foreach (var child in cells.GetChildren())
        {
            cells.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var lootItem in loot)
        {
            var item = lootItem.Item;
            var column = new VBoxContainer { CustomMinimumSize = new Vector2(CellColumnWidth, 0f) };
            var cell = ItemCellScene.Instantiate<ItemCell>();
            var chance = new CheckBox
            {
                ThemeTypeVariation = MonsterInfoWindowStyle.LootCheckBox,
                FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                Text = _localizer.Text(ChanceKey,
                    new Dictionary<string, object> { ["percent"] = lootItem.Chance * PercentPerFraction }),
            };

            cell.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            column.AddThemeConstantOverride(SeparationName, CellGap);
            column.AddChild(cell);
            column.AddChild(chance);
            cells.AddChild(column);

            cell.Setup(_textures);
            cell.ShowItem(item, 0, false);
            cell.SetMark(null, _itemTooltipMapper.GemColorOf(item));
            cell.MouseEntered += () => ShowTooltip(item, cell);
            cell.MouseExited += Tooltip.Hide;
            cell.GuiInput += received => ToggleByClick(cell, chance, received);
            chance.Toggled += isShown => ChangeLootFilter(item.Id, isShown);
            _lootChecks.Add(new LootCheck(item.Id, cell, chance));
        }
    }

    private static void ToggleByClick(ItemCell cell, CheckBox check, InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            cell.AcceptEvent();

            check.ButtonPressed = !check.ButtonPressed;
        }
    }

    private void ChangeLootFilter(int itemId, bool isShown)
    {
        EmitSignal(SignalName.LootFilterChanged, itemId, isShown);
        ApplyLootFilter();
    }

    private void ApplyLootFilter()
    {
        foreach (var check in _lootChecks)
        {
            var isShown = !_filteredItemIds.Contains(check.ItemId);

            check.CheckBox.SetPressedNoSignal(isShown);
            check.Cell.SetFaded(!isShown);
        }
    }

    private void ShowTooltip(ItemEntry item, Control cell)
    {
        if (_player == null)
        {
            return;
        }

        Tooltip.ShowItem(_itemTooltipMapper.Map(item, _player, DateTimeOffset.UtcNow), [], cell.GetGlobalRect());
    }

    private record LootCheck(int ItemId, ItemCell Cell, CheckBox CheckBox);
}
