using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Stall.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Stall;

public partial class StallWindow : WindowFrame
{
    private readonly List<StallSlot> _slots = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private Localizer _localizer = null!;

    private StallView? _view;

    private CharacterInventory? _inventory;

    private CharacterState? _player;

    private StallSlot? _hoveredSlot;

    private int? _draggedSlot;

    private int? _buySlot;

    private int _buyBagSlot;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void BuyRequestedEventHandler(int slot, int count, int bagSlot);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Label SellerNameLabel { get; set; } = null!;

    [Export] public GridContainer SlotGrid { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public StallBuyPopup BuyPopup { get; set; } = null!;

    [Export] public MessagePopup MessagePopup { get; set; } = null!;

    [Export] public PackedScene SlotScene { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        BuyPopup.Confirmed += ConfirmBuy;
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
        BuyPopup.Setup(textureCache, localizer);
        localizer.LanguageChanged += ShowTooltip;
        TreeExiting += () => localizer.LanguageChanged -= ShowTooltip;

        for (var index = 0; index < StallView.SlotCount; index++)
        {
            var slot = SlotScene.Instantiate<StallSlot>();
            var slotIndex = index;

            SlotGrid.AddChild(slot);
            slot.Cell.Setup(textureCache);
            slot.Cell.MouseEntered += () => HoverSlot(slot);
            slot.Cell.MouseExited += () => LeaveSlot(slot);
            slot.Cell.GuiInput += received => ClickSlot(slotIndex, received);
            slot.Cell.SetDragForwarding(
                Callable.From<Vector2, Variant>(_ => DragItem(slotIndex)),
                Callable.From<Vector2, Variant, bool>((_, _) => false),
                Callable.From<Vector2, Variant>((_, _) => { }));
            _slots.Add(slot);
        }
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        ShowTooltip();
    }

    public void ShowStall(StallView view, CharacterInventory inventory, string sellerName)
    {
        _view = view;
        _inventory = inventory;
        SellerNameLabel.Text = sellerName;

        Refresh();
    }

    public void SetInventory(CharacterInventory inventory)
    {
        _inventory = inventory;
    }

    public void Refresh()
    {
        if (_view is not { } view)
        {
            return;
        }

        Title = view.Name;

        for (var index = 0; index < _slots.Count; index++)
        {
            ShowItem(_slots[index], view.Items[index]);
        }

        ShowTooltip();
    }

    public void OpenBuy(int slot, int bagSlot)
    {
        if (_view is not { } view || slot < 0 || slot >= StallView.SlotCount || view.Items[slot] is not { } item
            || FindItem(item.Item.ItemId) is not { } entry)
        {
            return;
        }

        _buySlot = slot;
        _buyBagSlot = bagSlot;

        BuyPopup.Open(entry, item, ItemTooltipMapper.RarityOf(entry, item.Item), _itemTooltipMapper.GemColorOf(entry));
    }

    private void ConfirmBuy(int count)
    {
        if (_view is not { } view || _buySlot is not { } slot)
        {
            return;
        }

        var step = view.Buy(slot, count, _buyBagSlot);

        if (step.Failure is { } failure)
        {
            if (view.Items[slot] == null)
            {
                BuyPopup.Hide();
                _buySlot = null;
            }

            MessagePopup.Open(_localizer.Text("stall.buy.title"), _localizer.Text(failure));

            return;
        }

        BuyPopup.Hide();
        _buySlot = null;
        EmitSignal(SignalName.BuyRequested, slot, count, _buyBagSlot);
    }

    private void ShowItem(StallSlot slot, StallItem? item)
    {
        var entry = item != null ? FindItem(item.Item.ItemId) : null;

        slot.Cell.ShowItem(entry, item?.Count ?? 0, false);
        slot.Cell.SetMark(entry != null ? ItemTooltipMapper.RarityOf(entry, item!.Item) : null,
            entry != null ? _itemTooltipMapper.GemColorOf(entry) : null);
        slot.ShowPrice(item?.Price);
    }

    private void OnVisibilityChanged()
    {
        if (!Visible)
        {
            BuyPopup.Hide();
            MessagePopup.Hide();
            _buySlot = null;
            _hoveredSlot = null;
        }

        ShowTooltip();
    }

    private void ClickSlot(int slot, InputEvent received)
    {
        if (received is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }
            || _view?.Items[slot] == null)
        {
            return;
        }

        _slots[slot].Cell.AcceptEvent();
        OpenBuy(slot, FindFreeBagSlot());
    }

    private int FindFreeBagSlot()
    {
        return _inventory is { } inventory
            ? Enumerable.Range(0, inventory.BagCapacity).FirstOrDefault(bagSlot => inventory.Bag[bagSlot] == null, 0)
            : 0;
    }

    private Variant DragItem(int slot)
    {
        if (_view?.Items[slot] is not { } item)
        {
            return default;
        }

        var cell = _slots[slot].Cell;

        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);
        _draggedSlot = slot;

        return new DragPayload { Source = DragSource.Stall, Slot = slot, ItemId = item.Item.ItemId };
    }

    private void EndDrag()
    {
        if (_draggedSlot is not { } slot)
        {
            return;
        }

        _slots[slot].Cell.SetDragged(false);
        _draggedSlot = null;
    }

    private void HoverSlot(StallSlot slot)
    {
        _hoveredSlot = slot;

        ShowTooltip();
    }

    private void LeaveSlot(StallSlot slot)
    {
        if (_hoveredSlot != slot)
        {
            return;
        }

        _hoveredSlot = null;

        ShowTooltip();
    }

    private void ShowTooltip()
    {
        var index = _hoveredSlot != null ? _slots.IndexOf(_hoveredSlot) : -1;

        if (index < 0 || !IsVisibleInTree() || _player is not { } player || GetViewport().GuiIsDragging()
            || _view?.Items[index] is not { } item || FindItem(item.Item.ItemId) is not { } entry)
        {
            Tooltip.Hide();

            return;
        }

        Tooltip.ShowItem(_itemTooltipMapper.Map(entry, item.Item, ItemPlace.Bag, player, DateTimeOffset.UtcNow), [],
            _hoveredSlot!.Cell.GetGlobalRect());
    }

    private ItemEntry? FindItem(int itemId)
    {
        return _itemTable.TryGetById(itemId, out var item) ? item : null;
    }
}
