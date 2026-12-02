using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Textures;
using Top.Client.UI;
using Top.Client.UI.Buttons;
using Top.Client.UI.Localization;
using Top.Client.UI.Popups;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.Trade;

public partial class TradeWindow : WindowFrame
{
    private const int ShipDeedTypeId = 43;

    private const string HiddenGold = "—";

    private readonly List<ItemCell> _ownCells = [];

    private readonly List<ItemCell> _partnerCells = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private Localizer _localizer = null!;

    private TradeSession? _session;

    private CharacterInventory? _inventory;

    private CharacterState? _player;

    private ItemCell? _hoveredCell;

    private int? _draggedSlot;

    private Action<int>? _confirmQuantity;

    [Signal]
    public delegate void CancelRequestedEventHandler();

    [Signal]
    public delegate void ItemPutRequestedEventHandler(int tradeSlot, int bagSlot, int count);

    [Signal]
    public delegate void GoldSetRequestedEventHandler(long gold);

    [Signal]
    public delegate void LockRequestedEventHandler();

    [Signal]
    public delegate void ConfirmRequestedEventHandler();

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Label PartnerName { get; set; } = null!;

    [Export] public CheckBox PartnerLocked { get; set; } = null!;

    [Export] public CheckBox PartnerConfirmed { get; set; } = null!;

    [Export] public GridContainer PartnerGrid { get; set; } = null!;

    [Export] public Label PartnerGold { get; set; } = null!;

    [Export] public Label OwnName { get; set; } = null!;

    [Export] public CheckBox OwnLocked { get; set; } = null!;

    [Export] public CheckBox OwnConfirmed { get; set; } = null!;

    [Export] public GridContainer OwnGrid { get; set; } = null!;

    [Export] public Label OwnGold { get; set; } = null!;

    [Export] public IconCaptionButton SetGoldButton { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    [Export] public Button LockButton { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public QuantityPopup QuantityPopup { get; set; } = null!;

    [Export] public MessagePopup MessagePopup { get; set; } = null!;

    [Export] public PackedScene ItemCellScene { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CancelRequested);
        CancelButton.Pressed += () => EmitSignal(SignalName.CancelRequested);
        LockButton.Pressed += () => EmitSignal(SignalName.LockRequested);
        ConfirmButton.Pressed += () => EmitSignal(SignalName.ConfirmRequested);
        SetGoldButton.Pressed += OpenGoldPopup;
        QuantityPopup.Confirmed += count => _confirmQuantity?.Invoke(count);
        VisibilityChanged += OnVisibilityChanged;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd)
        {
            EndDrag();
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
        _localizer = localizer;

        Tooltip.Setup(localizer);
        localizer.LanguageChanged += ShowTooltip;
        TreeExiting += () => localizer.LanguageChanged -= ShowTooltip;

        AddCells(OwnGrid, _ownCells, textureCache);
        AddCells(PartnerGrid, _partnerCells, textureCache);

        for (var index = 0; index < _ownCells.Count; index++)
        {
            var slot = index;

            _ownCells[index].SetDragForwarding(
                Callable.From<Vector2, Variant>(_ => DragOwnItem(slot)),
                Callable.From<Vector2, Variant, bool>((_, data) => CanDropOn(slot, DragPayload.From(data))),
                Callable.From<Vector2, Variant>((_, data) => DropOn(slot, DragPayload.From(data))));
        }
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        ShowTooltip();
    }

    public void ShowTrade(TradeSession session, CharacterInventory inventory, string ownName, string partnerName)
    {
        _session = session;
        _inventory = inventory;
        OwnName.Text = ownName;
        PartnerName.Text = partnerName;

        Refresh();
    }

    public void Refresh()
    {
        if (_session is not { } session)
        {
            return;
        }

        var isPartnerShown = session.IsPartnerShown;

        for (var index = 0; index < TradeSession.SlotCount; index++)
        {
            ShowSlot(_ownCells[index], session.Own.Items[index]);
            _ownCells[index].SetLocked(!session.CanChangeOwnSide);
            ShowSlot(_partnerCells[index], isPartnerShown ? session.Partner.Items[index] : null);
            _partnerCells[index].SetBlocked(!isPartnerShown);
        }

        OwnGold.Text = FormatGold(session.Own.Gold);
        PartnerGold.Text = isPartnerShown ? FormatGold(session.Partner.Gold) : HiddenGold;
        PartnerGold.ThemeTypeVariation = isPartnerShown
            ? TradeWindowStyle.GoldAmount
            : TradeWindowStyle.TertiaryGoldAmount;

        OwnLocked.ButtonPressed = session.Own.IsLocked;
        OwnConfirmed.ButtonPressed = session.Own.IsConfirmed;
        PartnerLocked.ButtonPressed = session.Partner.IsLocked;
        PartnerConfirmed.ButtonPressed = session.Partner.IsConfirmed;

        SetGoldButton.Disabled = !session.CanChangeOwnSide;
        LockButton.Disabled = !session.CanLock;
        ConfirmButton.Disabled = !session.CanConfirm;

        if (!session.CanChangeOwnSide)
        {
            QuantityPopup.Hide();
            _confirmQuantity = null;
        }

        ShowTooltip();
    }

    private static string FormatGold(long gold)
    {
        return gold.ToString("N0", CultureInfo.InvariantCulture);
    }

    private void AddCells(GridContainer grid, List<ItemCell> cells, TextureCache textureCache)
    {
        for (var index = 0; index < TradeSession.SlotCount; index++)
        {
            var cell = ItemCellScene.Instantiate<ItemCell>();

            cell.Setup(textureCache);
            cell.MouseEntered += () => HoverCell(cell);
            cell.MouseExited += () => LeaveCell(cell);
            grid.AddChild(cell);
            cells.Add(cell);
        }
    }

    private void ShowSlot(ItemCell cell, TradeItem? tradeItem)
    {
        var item = tradeItem != null ? FindItem(tradeItem.Item.ItemId) : null;

        cell.ShowItem(item, tradeItem?.Item.Count ?? 0, false);

        if (item != null)
        {
            cell.SetMark(ItemTooltipMapper.RarityOf(item, tradeItem!.Item), _itemTooltipMapper.GemColorOf(item));
        }
        else
        {
            cell.SetMark(null, null);
        }
    }

    private void OnVisibilityChanged()
    {
        if (!Visible)
        {
            QuantityPopup.Hide();
            MessagePopup.Hide();
            _confirmQuantity = null;
            _hoveredCell = null;
        }

        ShowTooltip();
    }

    private void OpenGoldPopup()
    {
        if (_session is not { CanChangeOwnSide: true } session || _player == null)
        {
            return;
        }

        var maximum = (int)Math.Clamp(_player.Gold, 0, int.MaxValue);

        _confirmQuantity = gold => EmitSignal(SignalName.GoldSetRequested, (long)gold);

        QuantityPopup.Open(_localizer.Text("trade.gold.title"), _localizer.Text("trade.gold.message"),
            _localizer.Text("trade.gold.confirm"), (int)Math.Min(session.Own.Gold, maximum), maximum, false, 0);
    }

    private bool CanDropOn(int slot, DragPayload? payload)
    {
        return payload is { Source: DragSource.Bag } && _session is { } session && _inventory is { } inventory
                                                     && payload.Slot >= 0 && payload.Slot < inventory.BagCapacity
                                                     && inventory.Bag[payload.Slot] != null
                                                     && session.CanPut(slot, payload.Slot);
    }

    private void DropOn(int slot, DragPayload? payload)
    {
        if (payload == null || !CanDropOn(slot, payload) || _inventory?.Bag[payload.Slot] is not { } instance)
        {
            return;
        }

        var bagSlot = payload.Slot;

        if (FindItem(instance.ItemId) is { TypeId: ShipDeedTypeId })
        {
            MessagePopup.Open(_localizer.Text("trade.window.title"), _localizer.Text("trade.ship-deed.warning"));
        }

        if (instance.Count <= 1)
        {
            EmitSignal(SignalName.ItemPutRequested, slot, bagSlot, Math.Max(instance.Count, 1));

            return;
        }

        _confirmQuantity = count => EmitSignal(SignalName.ItemPutRequested, slot, bagSlot, count);

        QuantityPopup.Open(_localizer.Text("trade.quantity.title"),
            _localizer.Text("trade.quantity.message",
                new Dictionary<string, object> { ["maximum"] = instance.Count }),
            _localizer.Text("trade.quantity.confirm"), instance.Count, instance.Count, false);
    }

    private Variant DragOwnItem(int slot)
    {
        if (_session is not { CanChangeOwnSide: true } session || session.Own.Items[slot] == null)
        {
            return default;
        }

        var cell = _ownCells[slot];

        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);
        _draggedSlot = slot;

        return new DragPayload { Source = DragSource.Trade, Slot = slot };
    }

    private void EndDrag()
    {
        if (_draggedSlot is not { } slot)
        {
            return;
        }

        _ownCells[slot].SetDragged(false);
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
        if (_hoveredCell is not { } cell || !IsVisibleInTree() || _player is not { } player
            || GetViewport().GuiIsDragging() || FindHoveredItem(cell) is not { } tradeItem
            || FindItem(tradeItem.Item.ItemId) is not { } item)
        {
            Tooltip.Hide();

            return;
        }

        Tooltip.ShowItem(_itemTooltipMapper.Map(item, tradeItem.Item, ItemPlace.Bag, player, DateTimeOffset.UtcNow),
            [], cell.GetGlobalRect());
    }

    private TradeItem? FindHoveredItem(ItemCell cell)
    {
        if (_session is not { } session)
        {
            return null;
        }

        var ownSlot = _ownCells.IndexOf(cell);

        if (ownSlot >= 0)
        {
            return session.Own.Items[ownSlot];
        }

        var partnerSlot = _partnerCells.IndexOf(cell);

        return partnerSlot >= 0 && session.IsPartnerShown ? session.Partner.Items[partnerSlot] : null;
    }

    private ItemEntry? FindItem(int itemId)
    {
        return _itemTable.TryGetById(itemId, out var item) ? item : null;
    }
}
