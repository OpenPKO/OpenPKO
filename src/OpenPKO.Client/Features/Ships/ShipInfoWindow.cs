using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;

namespace OpenPKO.Client.Features.Ships;

public partial class ShipInfoWindow : WindowFrame
{
    private const int ShipDeedTypeId = 43;

    private static readonly string[] StatKeys =
    [
        "ship-info.stat.attack", "ship-info.stat.defense", "ship-info.stat.range", "ship-info.stat.firing-speed",
        "ship-info.stat.speed", "ship-info.stat.capacity",
    ];

    private readonly List<Label> _statValues = [];

    private readonly List<ItemCell> _cargoCells = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private ShipInfo? _info;

    private ShipCargo? _cargo;

    private CharacterState? _ship;

    private CharacterState? _player;

    private ItemCell? _hoveredCell;

    private ItemCell? _draggedCell;

    private int? _draggedSlot;

    private Action<int>? _confirmQuantity;

    private Action? _confirmItemAction;

    [Signal] public delegate void CargoItemMoveRequestedEventHandler(int source, int destination);

    [Signal] public delegate void CargoItemSplitRequestedEventHandler(int source, int count, int destination);

    [Signal] public delegate void CargoItemThrowRequestedEventHandler(int source, int count);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public ShipPortrait Portrait { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label DurabilityLabel { get; set; } = null!;

    [Export] public HpBar DurabilityBar { get; set; } = null!;

    [Export] public Label FuelLabel { get; set; } = null!;

    [Export] public HudBar FuelBar { get; set; } = null!;

    [Export] public Control ExperienceRow { get; set; } = null!;

    [Export] public HudBar ExperienceLine { get; set; } = null!;

    [Export] public Label ExperienceLabel { get; set; } = null!;

    [Export] public Container Stats { get; set; } = null!;

    [Export] public Label CargoCount { get; set; } = null!;

    [Export] public GridContainer CargoGrid { get; set; } = null!;

    [Export] public PackedScene ItemCellScene { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public QuantityPopup QuantityPopup { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Close;
        VisibilityChanged += OnVisibilityChanged;
        QuantityPopup.Confirmed += count => _confirmQuantity?.Invoke(count);
        ConfirmPopup.Confirmed += () => _confirmItemAction?.Invoke();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd)
        {
            ThrowItemDraggedOut();
            EndItemDrag();
        }

        if (what is (int)NotificationDragBegin or (int)NotificationDragEnd)
        {
            ShowTooltip();
        }
    }

    public void Setup(CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable,
        ShipTable shipTable, ShipPartTable shipPartTable, ItemTable itemTable,
        ItemTooltipMapper itemTooltipMapper, TextureCache textureCache, Localizer localizer)
    {
        _itemTable = itemTable;
        _itemTooltipMapper = itemTooltipMapper;
        _textureCache = textureCache;
        _localizer = localizer;

        Portrait.Setup(characterTable, modelFactory, rigTable, shipTable, shipPartTable);
        Tooltip.Setup(localizer);
        AddStatRows();

        localizer.LanguageChanged += Refresh;
        TreeExiting += () => localizer.LanguageChanged -= Refresh;
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;
    }

    public void Open(ShipInfo info, CharacterState ship, ShipCargo cargo)
    {
        _info = info;
        _ship = ship;
        _cargo = cargo;

        cargo.UseCapacityIfUnknown(info.CargoCapacity);
        Refresh();
        Show();
    }

    public void Close()
    {
        Hide();
    }

    public void ShowShip(CharacterState ship)
    {
        _ship = ship;

        if (Visible)
        {
            Refresh();
        }
    }

    public void ShowCargo(ShipCargo cargo)
    {
        if (_cargo != cargo)
        {
            return;
        }

        if (Visible)
        {
            Refresh();
        }
    }

    private void AddStatRows()
    {
        foreach (var key in StatKeys)
        {
            var row = new HBoxContainer
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            var name = new Label
            {
                ThemeTypeVariation = ShipInfoStyle.StatKey,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            var value = new Label { ThemeTypeVariation = ShipInfoStyle.StatValue, MouseFilter = MouseFilterEnum.Ignore };

            _localizer.Bind(name, Label.PropertyName.Text, key);
            row.AddChild(name);
            row.AddChild(value);
            Stats.AddChild(row);
            _statValues.Add(value);
        }
    }

    private void Refresh()
    {
        if (_info == null || _ship == null || _cargo == null)
        {
            return;
        }

        Title = _ship.Name;
        Note = _info.ShipTypeName;

        ShowVitals(_ship);
        SetStats(_info, _cargo);
        ShowCargoCells(_cargo);
        ShowTooltip();
    }

    private void ShowVitals(CharacterState ship)
    {
        var maxDurability = Math.Max(ship.MaxHp, 0);
        var durability = Math.Clamp(ship.Hp, 0, maxDurability);
        var maxFuel = Math.Max(ship.MaxSp, 0);
        var fuel = Math.Clamp(ship.Sp, 0, maxFuel);

        LevelLabel.Text = _localizer.Text("hud.level",
            new Dictionary<string, object> { ["level"] = ship.Level });

        if (ship.ShipLook is { } shipLook)
        {
            Portrait.SetShip(ship.TypeId, shipLook);
        }

        Portrait.SetSunk(maxDurability > 0 && durability == 0);

        DurabilityLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{durability} / {maxDurability}");
        DurabilityBar.UpdateAmount(durability, maxDurability);
        FuelLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{fuel} / {maxFuel}");
        FuelBar.UpdateAmount(fuel, maxFuel);

        ExperienceRow.Visible = ship.NextLevelThreshold > ship.LevelThreshold;

        if (ExperienceRow.Visible)
        {
            ExperienceText.SetExperience(ExperienceLine, ExperienceLabel, _localizer, ship.Experience, ship.LevelThreshold,
                ship.NextLevelThreshold);
        }
    }

    private void SetStats(ShipInfo info, ShipCargo cargo)
    {
        var values = new[]
        {
            _localizer.Text("ship-info.attack",
                new Dictionary<string, object> { ["minimum"] = info.MinAttack, ["maximum"] = info.MaxAttack }),
            info.Defense.ToString(CultureInfo.InvariantCulture),
            info.AttackRange.ToString(CultureInfo.InvariantCulture),
            info.FiringSpeed.ToString(CultureInfo.InvariantCulture),
            info.Speed.ToString(CultureInfo.InvariantCulture),
            ToCountText(cargo),
        };

        for (var index = 0; index < values.Length; index++)
        {
            _statValues[index].Text = values[index];
        }
    }

    private void ShowCargoCells(ShipCargo cargo)
    {
        while (_cargoCells.Count < cargo.Capacity)
        {
            _cargoCells.Add(AddCargoCell(_cargoCells.Count));
        }

        for (var slot = 0; slot < _cargoCells.Count; slot++)
        {
            var cell = _cargoCells[slot];
            var instance = cargo.ItemAt(slot);
            var item = instance != null && _itemTable.TryGetById(instance.ItemId, out var entry) ? entry : null;

            cell.Visible = slot < cargo.Capacity;
            cell.ShowItem(item, instance?.Count ?? 0, IsExpired(instance));
            cell.SetMark(item != null && instance != null ? ItemTooltipMapper.RarityOf(item, instance) : null,
                item != null ? _itemTooltipMapper.GemColorOf(item) : null);
        }

        CargoCount.Text = ToCountText(cargo);
    }

    private static string ToCountText(ShipCargo cargo)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{cargo.UsedCount} / {cargo.Capacity}");
    }

    private static bool IsExpired(BagItem? item)
    {
        return item is { Expiration: not 0 } && item.Expiration <= DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    private ItemCell AddCargoCell(int slot)
    {
        var cell = ItemCellScene.Instantiate<ItemCell>();

        cell.Setup(_textureCache);
        cell.MouseEntered += () => HoverCell(cell);
        cell.MouseExited += () => LeaveCell(cell);
        cell.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => DragItem(cell, slot)),
            Callable.From<Vector2, Variant, bool>((_, _) => CanDropOnSlot(slot)),
            Callable.From<Vector2, Variant>((_, _) => DropOnSlot(slot)));
        CargoGrid.AddChild(cell);

        return cell;
    }

    private Variant DragItem(ItemCell cell, int slot)
    {
        if (_cargo == null || !_cargo.CanMoveItemFrom(slot))
        {
            return default;
        }

        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);

        _draggedCell = cell;
        _draggedSlot = slot;

        return slot;
    }

    private bool CanDropOnSlot(int slot)
    {
        return _cargo != null && _draggedSlot is { } source && _cargo.CanMoveItem(source, slot);
    }

    private void DropOnSlot(int slot)
    {
        if (_cargo == null || _draggedSlot is not { } source)
        {
            return;
        }

        if (Input.IsKeyPressed(Key.Shift) && _cargo.CanSplitItem(source, slot) && _cargo.ItemAt(source) is { } stack)
        {
            OpenQuantityPopup(stack.Count,
                count => EmitSignal(SignalName.CargoItemSplitRequested, source, count, slot));

            return;
        }

        EmitSignal(SignalName.CargoItemMoveRequested, source, slot);
    }

    private void ThrowItemDraggedOut()
    {
        var viewport = GetViewport();

        if (_draggedSlot is { } slot && !viewport.GuiIsDragSuccessful() && viewport.GuiGetHoveredControl() == null)
        {
            ConfirmThrow(slot);
        }
    }

    private void ConfirmThrow(int slot)
    {
        if (_cargo == null || !_cargo.CanThrowItem(slot, _itemTable) || _cargo.ItemAt(slot) is not { } instance
            || !_itemTable.TryGetById(instance.ItemId, out var item))
        {
            return;
        }

        var isDeed = item.TypeId == ShipDeedTypeId;

        if (isDeed || instance.Count == 1)
        {
            OpenConfirmPopup(_localizer.Text("inventory.throw.title"),
                isDeed
                    ? _localizer.Text("inventory.throw.deed")
                    : _localizer.Text("inventory.throw.question",
                        new Dictionary<string, object> { ["name"] = item.Name }),
                _localizer.Text("inventory.throw.confirm"),
                () => EmitSignal(SignalName.CargoItemThrowRequested, slot, 1));

            return;
        }

        _confirmQuantity = count => EmitSignal(SignalName.CargoItemThrowRequested, slot, count);

        QuantityPopup.Open(_localizer.Text("inventory.throw.title"),
            _localizer.Text("inventory.throw.quantity",
                new Dictionary<string, object> { ["name"] = item.Name, ["maximum"] = instance.Count }),
            _localizer.Text("inventory.throw.confirm"), instance.Count, instance.Count, true);
    }

    private void OpenConfirmPopup(string title, string question, string confirmText, Action confirm)
    {
        _confirmItemAction = confirm;

        ConfirmPopup.Open(title, question, confirmText, true);
    }

    private void OpenQuantityPopup(int stackCount, Action<int> confirmSplit)
    {
        _confirmQuantity = confirmSplit;

        QuantityPopup.Open(_localizer.Text("inventory.split.title"),
            _localizer.Text("inventory.split.message",
                new Dictionary<string, object> { ["maximum"] = stackCount - 1 }),
            _localizer.Text("inventory.split.confirm"), stackCount / 2, stackCount - 1, false);
    }

    private void EndItemDrag()
    {
        _draggedCell?.SetDragged(false);
        _draggedCell = null;
        _draggedSlot = null;
    }

    private void HoverCell(ItemCell cell)
    {
        _hoveredCell = cell;

        ShowTooltip();
    }

    private void LeaveCell(ItemCell cell)
    {
        if (_hoveredCell != cell)
        {
            return;
        }

        _hoveredCell = null;

        ShowTooltip();
    }

    private void ShowTooltip()
    {
        if (_hoveredCell == null || !IsVisibleInTree() || _player == null || _cargo == null
            || GetViewport().GuiIsDragging())
        {
            Tooltip.Hide();

            return;
        }

        var slot = _cargoCells.IndexOf(_hoveredCell);

        if (_cargo.ItemAt(slot) is { } instance && _itemTable.TryGetById(instance.ItemId, out var item))
        {
            Tooltip.ShowItem(_itemTooltipMapper.Map(item, instance, ItemPlace.Bag, _player, DateTimeOffset.UtcNow),
                [], _hoveredCell.GetGlobalRect());
        }
        else
        {
            Tooltip.Hide();
        }
    }

    private void OnVisibilityChanged()
    {
        if (Visible)
        {
            return;
        }

        QuantityPopup.Hide();
        ConfirmPopup.Hide();

        _confirmQuantity = null;
        _confirmItemAction = null;
        Tooltip.Hide();

        _hoveredCell = null;
        _info = null;
        _cargo = null;
    }
}
