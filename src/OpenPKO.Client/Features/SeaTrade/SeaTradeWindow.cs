using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.SeaTrade.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.SeaTrade;

public partial class SeaTradeWindow : WindowFrame
{
    private const int ColumnCount = 8;

    private const int ItemSlotCount = 16;

    private const int NoCargoSlot = -1;

    private readonly List<ItemCell> _itemCells = [];

    private readonly List<ItemCell> _cargoCells = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private SeaTradeSession? _trade;

    private ShipCargo? _cargo;

    private CommercePermit? _permit;

    private CharacterState? _player;

    private ItemCell? _hoveredCell;

    private ItemCell? _draggedCell;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void ItemDroppedEventHandler(int index, int cargoSlot, Rect2 anchor);

    [Signal]
    public delegate void ItemQuickBuyRequestedEventHandler(int index);

    [Signal]
    public delegate void CargoItemSaleRequestedEventHandler(int cargoSlot, Rect2 anchor);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Control ItemArea { get; set; } = null!;

    [Export] public GridContainer ItemGrid { get; set; } = null!;

    [Export] public Label CargoTitle { get; set; } = null!;

    [Export] public Label CargoCount { get; set; } = null!;

    [Export] public Control CargoArea { get; set; } = null!;

    [Export] public GridContainer CargoGrid { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public PackedScene ItemCellScene { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        VisibilityChanged += ShowTooltip;

        ItemArea.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => default),
            Callable.From<Vector2, Variant, bool>((_, data) => IsCargoItem(DragPayload.From(data))),
            Callable.From<Vector2, Variant>((_, data) => DropCargoItem(DragPayload.From(data), null)));
        CargoArea.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => default),
            Callable.From<Vector2, Variant, bool>((_, data) => IsSeaTradeItem(DragPayload.From(data))),
            Callable.From<Vector2, Variant>((_, data) => DropItem(DragPayload.From(data), null)));
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd)
        {
            _draggedCell?.SetDragged(false);
            _draggedCell = null;
        }

        if (what is (int)NotificationDragBegin or (int)NotificationDragEnd)
        {
            ShowTooltip();
        }
    }

    public void Setup(ItemTable itemTable, ItemTooltipMapper itemTooltipMapper, TextureCache textureCache,
        Localizer localizer)
    {
        _itemTable = itemTable;
        _itemTooltipMapper = itemTooltipMapper;
        _textureCache = textureCache;
        _localizer = localizer;

        Tooltip.Setup(localizer);
        localizer.Bind(TitleLabel, Label.PropertyName.Text, "sea-trade.title");
        localizer.LanguageChanged += UpdateCargoTitle;
        localizer.LanguageChanged += ShowTooltip;
        TreeExiting += () =>
        {
            localizer.LanguageChanged -= UpdateCargoTitle;
            localizer.LanguageChanged -= ShowTooltip;
        };
    }

    public void ShowTrade(SeaTradeSession trade, ShipCargo cargo, CommercePermit? permit)
    {
        _trade = trade;
        _cargo = cargo;
        _permit = permit;

        Note = trade.NpcName;

        ShowItems();
        ShowCargo();
        UpdateCargoTitle();
        ShowTooltip();
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        ShowTooltip();
    }

    private static bool IsSeaTradeItem(DragPayload? payload)
    {
        return payload is { Source: DragSource.SeaTrade };
    }

    private static bool IsCargoItem(DragPayload? payload)
    {
        return payload is { Source: DragSource.SeaTradeCargo };
    }

    private void ShowItems()
    {
        var count = _trade?.Items.Count ?? 0;
        var slotCount = Math.Max(ItemSlotCount, (count + ColumnCount - 1) / ColumnCount * ColumnCount);

        while (_itemCells.Count < slotCount)
        {
            _itemCells.Add(AddItemCell(_itemCells.Count));
        }

        for (var index = 0; index < _itemCells.Count; index++)
        {
            var cell = _itemCells[index];
            var item = FindItem(index);

            cell.Visible = index < slotCount;
            cell.ShowItem(item?.Item, 0, false);
            cell.SetFaded(item != null && !_trade!.CanBuyLevelOf(item.Entry, _permit));
            cell.SetMark(item != null ? ItemTooltipMapper.RarityOf(item.Item, ItemTooltipMapper.CreateBagItem(
                item.Item, 1)) : null, item != null ? _itemTooltipMapper.GemColorOf(item.Item) : null);
        }
    }

    private void ShowCargo()
    {
        var capacity = _cargo?.Capacity ?? 0;

        while (_cargoCells.Count < capacity)
        {
            _cargoCells.Add(AddCargoCell(_cargoCells.Count));
        }

        for (var slot = 0; slot < _cargoCells.Count; slot++)
        {
            var cell = _cargoCells[slot];
            var instance = _cargo?.ItemAt(slot);
            var item = instance != null && _itemTable.TryGetById(instance.ItemId, out var entry) ? entry : null;

            cell.Visible = slot < capacity;
            cell.ShowItem(item, instance?.Count ?? 0, false);
            cell.SetFaded(instance != null && _trade != null && !_trade.Buys(instance.ItemId));
            cell.SetMark(item != null && instance != null ? ItemTooltipMapper.RarityOf(item, instance) : null,
                item != null ? _itemTooltipMapper.GemColorOf(item) : null);
        }

        CargoCount.Text = string.Create(CultureInfo.InvariantCulture,
            $"{_cargo?.UsedCount ?? 0} / {capacity}");
    }

    private void UpdateCargoTitle()
    {
        CargoTitle.Text = _localizer.Text("sea-trade.cargo",
            new Dictionary<string, object> { ["ship"] = _trade?.ShipName ?? string.Empty });
    }

    private ItemCell AddItemCell(int index)
    {
        var cell = AddCell(ItemGrid);

        cell.GuiInput += received => ClickItemCell(index, received);
        cell.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => DragItem(index)),
            Callable.From<Vector2, Variant, bool>((_, data) => IsCargoItem(DragPayload.From(data))),
            Callable.From<Vector2, Variant>((_, data) => DropCargoItem(DragPayload.From(data), cell)));

        return cell;
    }

    private ItemCell AddCargoCell(int slot)
    {
        var cell = AddCell(CargoGrid);

        cell.GuiInput += received => ClickCargoCell(slot, received);
        cell.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => DragCargoItem(slot)),
            Callable.From<Vector2, Variant, bool>((_, data) => IsSeaTradeItem(DragPayload.From(data))),
            Callable.From<Vector2, Variant>((_, data) => DropItem(DragPayload.From(data), slot)));

        return cell;
    }

    private ItemCell AddCell(GridContainer grid)
    {
        var cell = ItemCellScene.Instantiate<ItemCell>();

        cell.Setup(_textureCache);
        cell.MouseEntered += () => HoverCell(cell);
        cell.MouseExited += () => LeaveCell(cell);
        grid.AddChild(cell);

        return cell;
    }

    private ShownItem? FindItem(int index)
    {
        return _trade?.ItemAt(index) is { } trade && _itemTable.TryGetById(trade.ItemId, out var item)
            ? new ShownItem(trade, item)
            : null;
    }

    private void ClickItemCell(int index, InputEvent received)
    {
        if (received is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right }
            && FindItem(index) != null)
        {
            _itemCells[index].AcceptEvent();
            EmitSignal(SignalName.ItemQuickBuyRequested, index);
        }
    }

    private void ClickCargoCell(int slot, InputEvent received)
    {
        if (received is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right }
            && _cargo?.ItemAt(slot) != null)
        {
            _cargoCells[slot].AcceptEvent();
            EmitSignal(SignalName.CargoItemSaleRequested, slot, _cargoCells[slot].GetGlobalRect());
        }
    }

    private Variant DragItem(int index)
    {
        if (FindItem(index) is not { } item)
        {
            return default;
        }

        return StartDrag(_itemCells[index], new DragPayload
            { Source = DragSource.SeaTrade, Slot = index, ItemId = item.Item.Id });
    }

    private Variant DragCargoItem(int slot)
    {
        if (_cargo == null || !_cargo.CanMoveItemFrom(slot))
        {
            return default;
        }

        return StartDrag(_cargoCells[slot], new DragPayload
            { Source = DragSource.SeaTradeCargo, Slot = slot, ItemId = _cargo.ItemAt(slot)!.ItemId });
    }

    private Variant StartDrag(ItemCell cell, DragPayload payload)
    {
        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);
        _draggedCell = cell;

        return payload;
    }

    private void DropItem(DragPayload? payload, int? cargoSlot)
    {
        if (!IsSeaTradeItem(payload))
        {
            return;
        }

        var anchor = cargoSlot is { } slot
            ? _cargoCells[slot].GetGlobalRect()
            : new Rect2(GetGlobalMousePosition(), Vector2.Zero);

        EmitSignal(SignalName.ItemDropped, payload!.Slot, cargoSlot ?? NoCargoSlot, anchor);
    }

    private void DropCargoItem(DragPayload? payload, ItemCell? cell)
    {
        if (!IsCargoItem(payload))
        {
            return;
        }

        var anchor = cell?.GetGlobalRect() ?? new Rect2(GetGlobalMousePosition(), Vector2.Zero);

        EmitSignal(SignalName.CargoItemSaleRequested, payload!.Slot, anchor);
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
        if (_hoveredCell == null || !IsVisibleInTree() || _player == null || _trade == null
            || GetViewport().GuiIsDragging() || DescribeHoveredCell(_hoveredCell, _player, _trade) is not { } text)
        {
            Tooltip.Hide();

            return;
        }

        Tooltip.ShowItem(text, [], _hoveredCell.GetGlobalRect());
    }

    private ItemDescription? DescribeHoveredCell(ItemCell cell, CharacterState player, SeaTradeSession trade)
    {
        var now = DateTimeOffset.UtcNow;

        if (_itemCells.IndexOf(cell) is var index and >= 0)
        {
            return FindItem(index) is { } shown
                ? DescribeItem(_itemTooltipMapper.Map(shown.Item, ItemTooltipMapper.CreateBagItem(shown.Item, 1),
                    ItemPlace.NpcShop, player, now), shown.Entry, trade)
                : null;
        }

        var slot = _cargoCells.IndexOf(cell);

        if (_cargo?.ItemAt(slot) is not { } instance || !_itemTable.TryGetById(instance.ItemId, out var item))
        {
            return null;
        }

        var description = _itemTooltipMapper.Map(item, instance, ItemPlace.Bag, player, now);

        return trade.SellPriceOf(instance.ItemId, _permit) is { } price
            ? description with { TradeValue = price }
            : description with
            {
                TradeValue = null,
                Rows = [.. description.Rows, new ItemRow(new LocalizedText("sea-trade.row.not-bought"),
                    string.Empty, ItemRowKind.UnmetRequirement)],
            };
    }

    private ItemDescription DescribeItem(ItemDescription description, SeaTradeItem item, SeaTradeSession trade)
    {
        var rows = new List<ItemRow>(description.Rows)
        {
            new(new LocalizedText("sea-trade.row.stock"), item.Stock.ToString("N0", CultureInfo.InvariantCulture),
                ItemRowKind.Stat),
        };

        if (item.Level > 0)
        {
            rows.Add(trade.CanBuyLevelOf(item, _permit)
                ? new ItemRow(new LocalizedText("sea-trade.row.permit-level"),
                    item.Level.ToString(CultureInfo.InvariantCulture), ItemRowKind.Requirement)
                : new ItemRow(new LocalizedText("sea-trade.row.needs-permit",
                        new Dictionary<string, object> { ["level"] = item.Level }), string.Empty,
                    ItemRowKind.UnmetRequirement));
        }

        return description with { Stack = null, TradeValue = item.Price, Rows = rows };
    }

    private record ShownItem(SeaTradeItem Entry, ItemEntry Item);
}
