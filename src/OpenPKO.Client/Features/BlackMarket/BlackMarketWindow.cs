using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.BlackMarket.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.BlackMarket;

public partial class BlackMarketWindow : WindowFrame
{
    private const int ColumnCount = 8;

    private const int ExchangeSlotCount = 16;

    private const int ReceivedSlotCount = 8;

    private readonly List<ItemCell> _exchangeCells = [];

    private readonly List<ItemCell> _receivedCells = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private BlackMarketSession? _market;

    private CharacterInventory? _inventory;

    private CharacterState? _player;

    private ItemCell? _hoveredCell;

    private ItemCell? _draggedCell;

    private int? _askedIndex;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void ExchangeRequestedEventHandler(int index);

    [Signal]
    public delegate void ExchangeConfirmedEventHandler(int index);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public GridContainer ExchangeGrid { get; set; } = null!;

    [Export] public Control ReceivedArea { get; set; } = null!;

    [Export] public GridContainer ReceivedGrid { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public PackedScene ItemCellScene { get; set; } = null!;

    public bool IsOpen => Visible;

    public bool IsConfirming => ConfirmPopup.Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        VisibilityChanged += OnVisibilityChanged;
        ConfirmPopup.Confirmed += ConfirmExchange;
        ConfirmPopup.Closed += () => _askedIndex = null;

        ReceivedArea.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => default),
            Callable.From<Vector2, Variant, bool>((_, data) => IsExchange(DragPayload.From(data))),
            Callable.From<Vector2, Variant>((_, data) => DropExchange(DragPayload.From(data))));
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
        localizer.Bind(TitleLabel, Label.PropertyName.Text, "black-market.title");
        localizer.LanguageChanged += ShowTooltip;
        TreeExiting += () => localizer.LanguageChanged -= ShowTooltip;
    }

    public void ShowMarket(BlackMarketSession market, CharacterInventory inventory)
    {
        _market = market;
        _inventory = inventory;

        Note = market.NpcName;

        ShowExchanges();
        ShowReceived();
        ShowTooltip();
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        ShowTooltip();
    }

    public void RequestExchange(int index)
    {
        if (_market?.ExchangeAt(index) is not { } exchange)
        {
            return;
        }

        _askedIndex = index;

        ConfirmPopup.Open(_localizer.Text("black-market.confirm.title"),
            _localizer.Text("black-market.confirm.question", new Dictionary<string, object>
            {
                ["give-count"] = exchange.GiveCount,
                ["give"] = NameOf(exchange.GiveItemId),
                ["receive-count"] = exchange.ReceiveCount,
                ["receive"] = NameOf(exchange.ReceiveItemId),
            }), _localizer.Text("black-market.confirm.action"), false);
    }

    public void CancelConfirm()
    {
        ConfirmPopup.Hide();
        _askedIndex = null;
    }

    private static bool IsExchange(DragPayload? payload)
    {
        return payload is { Source: DragSource.BlackMarket };
    }

    private string NameOf(int itemId)
    {
        return _itemTable.TryGetById(itemId, out var item) ? item.Name : itemId.ToString(CultureInfo.InvariantCulture);
    }

    private void ShowExchanges()
    {
        var exchanges = _market?.Exchanges ?? [];
        var slotCount = Math.Max(ExchangeSlotCount, (exchanges.Count + ColumnCount - 1) / ColumnCount * ColumnCount);

        while (_exchangeCells.Count < slotCount)
        {
            _exchangeCells.Add(AddExchangeCell(_exchangeCells.Count));
        }

        for (var index = 0; index < _exchangeCells.Count; index++)
        {
            var exchange = index < exchanges.Count ? exchanges[index] : null;

            _exchangeCells[index].Visible = index < slotCount;
            SetReceiveItem(_exchangeCells[index], exchange);
            _exchangeCells[index].SetFaded(exchange != null && _inventory != null
                                           && !_market!.CanPay(index, _inventory));
        }
    }

    private void ShowReceived()
    {
        var received = _market?.Received ?? [];
        var slotCount = Math.Max(ReceivedSlotCount, (received.Count + ColumnCount - 1) / ColumnCount * ColumnCount);

        while (_receivedCells.Count < slotCount)
        {
            _receivedCells.Add(AddCell(ReceivedGrid));
        }

        for (var index = 0; index < _receivedCells.Count; index++)
        {
            _receivedCells[index].Visible = index < slotCount;
            SetReceiveItem(_receivedCells[index], index < received.Count ? received[index] : null);
        }
    }

    private void SetReceiveItem(ItemCell cell, BlackMarketExchange? exchange)
    {
        var item = exchange != null && _itemTable.TryGetById(exchange.ReceiveItemId, out var entry) ? entry : null;

        cell.ShowItem(item, exchange?.ReceiveCount ?? 0, false);
        cell.SetMark(item != null ? ItemTooltipMapper.RarityOf(item, ItemTooltipMapper.CreateBagItem(item, 1)) : null,
            item != null ? _itemTooltipMapper.GemColorOf(item) : null);
    }

    private ItemCell AddExchangeCell(int index)
    {
        var cell = AddCell(ExchangeGrid);

        cell.GuiInput += received => ClickExchangeCell(index, received);
        cell.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => DragExchange(index)),
            Callable.From<Vector2, Variant, bool>((_, _) => false),
            Callable.From<Vector2, Variant>((_, _) => { }));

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

    private void ClickExchangeCell(int index, InputEvent received)
    {
        if (received is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right }
            && _market?.ExchangeAt(index) != null)
        {
            _exchangeCells[index].AcceptEvent();
            EmitSignal(SignalName.ExchangeRequested, index);
        }
    }

    private Variant DragExchange(int index)
    {
        if (_market?.ExchangeAt(index) is not { } exchange)
        {
            return default;
        }

        var cell = _exchangeCells[index];

        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);
        _draggedCell = cell;

        return new DragPayload { Source = DragSource.BlackMarket, Slot = index, ItemId = exchange.ReceiveItemId };
    }

    private void DropExchange(DragPayload? payload)
    {
        if (IsExchange(payload))
        {
            EmitSignal(SignalName.ExchangeRequested, payload!.Slot);
        }
    }

    private void ConfirmExchange()
    {
        if (_askedIndex is { } index)
        {
            _askedIndex = null;
            EmitSignal(SignalName.ExchangeConfirmed, index);
        }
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
        if (_hoveredCell == null || !IsVisibleInTree() || _player == null || _market == null
            || GetViewport().GuiIsDragging() || DescribeHoveredCell(_hoveredCell, _player, _market) is not { } text)
        {
            Tooltip.Hide();

            return;
        }

        Tooltip.ShowItem(text, [], _hoveredCell.GetGlobalRect());
    }

    private ItemDescription? DescribeHoveredCell(ItemCell cell, CharacterState player, BlackMarketSession market)
    {
        var exchangeIndex = _exchangeCells.IndexOf(cell);
        var exchange = exchangeIndex >= 0
            ? market.ExchangeAt(exchangeIndex)
            : _receivedCells.IndexOf(cell) is var index and >= 0 && index < market.Received.Count
                ? market.Received[index]
                : null;

        if (exchange == null || !_itemTable.TryGetById(exchange.ReceiveItemId, out var item))
        {
            return null;
        }

        var description = _itemTooltipMapper.Map(item, ItemTooltipMapper.CreateBagItem(item, exchange.ReceiveCount),
            ItemPlace.Bag, player, DateTimeOffset.UtcNow) with { TradeValue = null };

        if (exchangeIndex < 0)
        {
            return description;
        }

        var canPay = _inventory != null && market.CanPay(exchangeIndex, _inventory);
        var cost = _localizer.Text("black-market.cost-amount", new Dictionary<string, object>
        {
            ["count"] = exchange.GiveCount,
            ["item"] = NameOf(exchange.GiveItemId),
        });

        return description with
        {
            Rows =
            [
                .. description.Rows,
                new ItemRow(new LocalizedText("black-market.row.cost"), cost,
                    canPay ? ItemRowKind.Requirement : ItemRowKind.UnmetRequirement),
            ],
        };
    }

    private void OnVisibilityChanged()
    {
        if (!Visible)
        {
            CancelConfirm();
            _hoveredCell = null;
        }

        ShowTooltip();
    }
}
