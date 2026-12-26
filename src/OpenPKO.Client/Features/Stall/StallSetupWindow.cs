using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Stall;

public partial class StallSetupWindow : WindowFrame
{
    private readonly List<StallSlot> _slots = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private Localizer _localizer = null!;

    private StallSetup? _setup;

    private CharacterInventory? _inventory;

    private CharacterState? _player;

    private StallSlot? _hoveredSlot;

    private int? _draggedSlot;

    private Action<int, long>? _confirmItem;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void SetUpRequestedEventHandler(string name);

    [Signal]
    public delegate void OfflineModeRequestedEventHandler();

    [Signal]
    public delegate void ItemPutRequestedEventHandler(int slot, int bagSlot, int count, long price);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Label SellerNameLabel { get; set; } = null!;

    [Export] public LineEdit NameEdit { get; set; } = null!;

    [Export] public GridContainer SlotGrid { get; set; } = null!;

    [Export] public Button SetUpButton { get; set; } = null!;

    [Export] public Button OfflineModeButton { get; set; } = null!;

    [Export] public Button CloseStallButton { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public StallPricePopup PricePopup { get; set; } = null!;

    [Export] public MessagePopup MessagePopup { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public StallOfflinePopup OfflinePopup { get; set; } = null!;

    [Export] public PackedScene SlotScene { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        NameEdit.MaxLength = StallSetup.NameLengthLimit;
        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        CloseStallButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        SetUpButton.Pressed += () => EmitSignal(SignalName.SetUpRequested, NameEdit.Text);
        NameEdit.TextSubmitted += name => EmitSignal(SignalName.SetUpRequested, name);
        OfflineModeButton.Pressed += AskOfflineMode;
        ConfirmPopup.Confirmed += () => EmitSignal(SignalName.OfflineModeRequested);
        NameEdit.TextChanged += _ => ShowButtons();
        PricePopup.Confirmed += (count, price) => _confirmItem?.Invoke(count, price);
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
        PricePopup.Setup(textureCache);
        localizer.LanguageChanged += ShowTooltip;
        TreeExiting += () => localizer.LanguageChanged -= ShowTooltip;

        for (var index = 0; index < StallSetup.SlotsPerLevel * 3; index++)
        {
            var slot = SlotScene.Instantiate<StallSlot>();
            var slotIndex = index;

            SlotGrid.AddChild(slot);
            slot.Cell.Setup(textureCache);
            slot.Cell.MouseEntered += () => HoverSlot(slot);
            slot.Cell.MouseExited += () => LeaveSlot(slot);
            slot.Cell.SetDragForwarding(
                Callable.From<Vector2, Variant>(_ => DragItem(slotIndex)),
                Callable.From<Vector2, Variant, bool>((_, data) => CanDropOn(slotIndex, DragPayload.From(data))),
                Callable.From<Vector2, Variant>((_, data) => DropOn(slotIndex, DragPayload.From(data))));
            _slots.Add(slot);
        }
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        ShowTooltip();
    }

    public void ShowSetup(StallSetup setup, CharacterInventory inventory, string sellerName)
    {
        _setup = setup;
        _inventory = inventory;
        SellerNameLabel.Text = sellerName;
        NameEdit.Text = string.Empty;

        Refresh();
    }

    public void SetInventory(CharacterInventory inventory)
    {
        _inventory = inventory;
    }

    public void Refresh()
    {
        if (_setup is not { } setup)
        {
            return;
        }

        for (var index = 0; index < _slots.Count; index++)
        {
            var slot = _slots[index];
            var item = index < setup.Items.Count ? setup.Items[index] : null;

            slot.Visible = index < setup.Items.Count;
            ShowItem(slot, item);
            slot.Cell.SetLocked(setup.IsOpen);
        }

        Note = setup.IsOpen ? _localizer.Text("stall.setup.open-note") : string.Empty;
        NameEdit.Editable = !setup.IsOpen;

        if (setup.IsOpen)
        {
            PricePopup.Hide();
            _confirmItem = null;
        }

        ShowButtons();
        ShowTooltip();
    }

    public void ShowFailure(string text)
    {
        MessagePopup.Open(_localizer.Text("stall.setup.title"), text);
    }

    public void WaitForOfflineMode()
    {
        OfflinePopup.OpenWaiting(_localizer.Text("stall.offline.title"), _localizer.Text("stall.offline.waiting"),
            _localizer.Text("stall.offline.no-answer"));
    }

    public void ShowOfflineModeClosing()
    {
        OfflinePopup.ShowClosing(_localizer.Text("stall.offline.closing"));
    }

    private void AskOfflineMode()
    {
        ConfirmPopup.Open(_localizer.Text("stall.offline.title"), _localizer.Text("stall.offline.question"),
            _localizer.Text("stall.offline.confirm"), isDestructive: true);
    }

    private void ShowButtons()
    {
        var isOpen = _setup is { IsOpen: true };
        var hasItem = _setup?.UsedBagSlots.Count > 0;

        SetUpButton.Visible = !isOpen;
        SetUpButton.Disabled = !hasItem || string.IsNullOrWhiteSpace(NameEdit.Text);
        OfflineModeButton.Visible = isOpen;
        CloseStallButton.Visible = isOpen;
    }

    private void ShowItem(StallSlot slot, StallSetupItem? item)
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
            PricePopup.Hide();
            MessagePopup.Hide();
            ConfirmPopup.Hide();
            _confirmItem = null;
            _hoveredSlot = null;
        }

        ShowTooltip();
    }

    private bool CanDropOn(int slot, DragPayload? payload)
    {
        return payload is { Source: DragSource.Bag } && _setup is { } setup && _inventory is { } inventory
                                                     && payload.Slot >= 0 && payload.Slot < inventory.BagCapacity
                                                     && inventory.Bag[payload.Slot] is { } instance
                                                     && FindItem(instance.ItemId) is { } item
                                                     && setup.CanPut(slot, payload.Slot, instance, item);
    }

    private void DropOn(int slot, DragPayload? payload)
    {
        if (payload == null || !CanDropOn(slot, payload) || _inventory?.Bag[payload.Slot] is not { } instance
            || FindItem(instance.ItemId) is not { } item)
        {
            return;
        }

        var bagSlot = payload.Slot;

        _confirmItem = (count, price) =>
        {
            if (StallSetup.CheckItem(count, price) is { } failure)
            {
                MessagePopup.Open(_localizer.Text("stall.price.title"), _localizer.Text(failure));

                return;
            }

            PricePopup.Hide();
            _confirmItem = null;
            EmitSignal(SignalName.ItemPutRequested, slot, bagSlot, count, price);
        };

        PricePopup.Open(item, instance, ItemTooltipMapper.RarityOf(item, instance),
            _itemTooltipMapper.GemColorOf(item));
    }

    private Variant DragItem(int slot)
    {
        if (_setup is not { IsOpen: false } setup || slot >= setup.Items.Count || setup.Items[slot] == null)
        {
            return default;
        }

        var cell = _slots[slot].Cell;

        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);
        _draggedSlot = slot;

        return new DragPayload { Source = DragSource.Stall, Slot = slot };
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
            || _setup is not { } setup || index >= setup.Items.Count || setup.Items[index] is not { } item
            || FindItem(item.Item.ItemId) is not { } entry)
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
