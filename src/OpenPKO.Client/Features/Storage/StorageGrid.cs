using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Storage;

public partial class StorageGrid : VBoxContainer
{
    public const int NoChosenSlot = -1;

    private readonly List<ItemCell> _cells = [];

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private Localizer _localizer = null!;

    private ItemStorage? _storage;

    private CharacterInventory? _inventory;

    private IStorageAccess? _access;

    private CharacterState? _player;

    private ItemCell? _hoveredCell;

    private ItemDrag? _drag;

    private MoveQuestion? _question;

    private int? _quickMoveSlot;

    private int _waitSeconds;

    private MenuSlot? _menuSlot;

    [Signal]
    public delegate void DepositRequestedEventHandler(int bagSlot, int count, int slot);

    [Signal]
    public delegate void WithdrawalRequestedEventHandler(int slot, int count, int bagSlot);

    [Signal]
    public delegate void RearrangeRequestedEventHandler(int source, int destination);

    [Export] public DragSource Source { get; set; }

    [Export] public string WithdrawalMessageKey { get; set; } = string.Empty;

    [Export] public GridContainer Slots { get; set; } = null!;

    [Export] public Label UsedSlots { get; set; } = null!;

    [Export] public Control Wait { get; set; } = null!;

    [Export] public Label WaitTime { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public QuantityPopup QuantityPopup { get; set; } = null!;

    [Export] public Control ItemMenu { get; set; } = null!;

    [Export] public Button MenuWithdrawButton { get; set; } = null!;

    [Export] public PackedScene ItemCellScene { get; set; } = null!;

    public override void _Ready()
    {
        QuantityPopup.Confirmed += ConfirmQuestion;
        VisibilityChanged += OnVisibilityChanged;
        ItemMenu.GuiInput += received => MenuClicks.Accept(ItemMenu, received);
        MenuWithdrawButton.Pressed += WithdrawMenuItem;
    }

    public override void _Input(InputEvent received)
    {
        if (ItemMenu.Visible && received is InputEventMouseButton { Pressed: true } click
                             && MenuClicks.HandleOutsideClick(ItemMenu, click))
        {
            CloseItemMenu();
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragBegin)
        {
            _quickMoveSlot = null;
        }

        if (what == NotificationDragEnd)
        {
            _drag?.Cell.SetDragged(false);
            _drag = null;
        }

        if (what is (int)NotificationDragBegin or (int)NotificationDragEnd)
        {
            ShowTooltip();
            ShowDropRing();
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

        for (var index = 0; index < ItemStorage.SlotCount; index++)
        {
            AddCell(index, textureCache);
        }
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        ShowTooltip();
    }

    public void ShowStorage(ItemStorage storage, CharacterInventory inventory, IStorageAccess access)
    {
        _storage = storage;
        _inventory = inventory;
        _access = access;

        for (var index = 0; index < _cells.Count; index++)
        {
            _cells[index].SetBlocked(!storage.IsUsableSlot(index));
            ShowItemIn(_cells[index], storage.Slots[index]);
        }

        UsedSlots.Text = string.Create(CultureInfo.InvariantCulture,
            $"{storage.UsedSlotCount} / {storage.Capacity}");

        StopImpossibleMoves();
        ShowItemMenuEntries();
        ShowTooltip();
        ShowDropRing();
    }

    public void ShowWait(TimeSpan left, TimeSpan length)
    {
        var seconds = (int)Math.Ceiling(left.TotalSeconds);

        if (seconds == 0 && _waitSeconds == 0)
        {
            return;
        }

        for (var index = 0; index < _cells.Count; index++)
        {
            _cells[index].ShowCooldown(_storage?.Slots[index] != null ? (float)(left / length) : 0f);
        }

        if (seconds == _waitSeconds)
        {
            return;
        }

        var isChanged = (seconds > 0) != (_waitSeconds > 0);

        _waitSeconds = seconds;
        WaitTime.Text = _localizer.Text("storage.wait-seconds",
            new Dictionary<string, object> { ["seconds"] = seconds });

        if (isChanged)
        {
            BlockSlots(seconds > 0);
        }
    }

    public void DropOnBag(int slot, int bagSlot)
    {
        RequestWithdrawal(slot, bagSlot, Input.IsKeyPressed(Key.Shift));
    }

    public void AskToDeposit(int bagSlot, Func<bool>? isAllowed = null)
    {
        RequestDeposit(bagSlot, null, true, isAllowed);
    }

    public void QuickDeposit(int bagSlot)
    {
        RequestDeposit(bagSlot, null, false);
    }

    private void BlockSlots(bool isBlocked)
    {
        Wait.Visible = isBlocked;

        foreach (var cell in _cells)
        {
            cell.SetLocked(isBlocked);
        }

        StopImpossibleMoves();
        ShowItemMenuEntries();
        ShowDropRing();
    }

    private void StopImpossibleMoves()
    {
        if (_question is { } question && (!question.IsAllowed() || !IsSameStack(question.CurrentItem(), question.Item)))
        {
            CloseQuestion();
        }

        if (_drag is { } drag && (_access is not { CanWithdraw: true }
                                  || !IsSameStack(_storage?.Slots[drag.Slot], drag.Item)))
        {
            GetViewport().GuiCancelDrag();
        }
    }

    private static bool IsSameStack(BagItem? held, BagItem moved)
    {
        return held?.ItemId == moved.ItemId && held.Count == moved.Count;
    }

    private void AddCell(int slot, TextureCache textureCache)
    {
        var cell = ItemCellScene.Instantiate<ItemCell>();

        cell.Setup(textureCache);
        cell.MouseEntered += () => HoverCell(cell);
        cell.MouseExited += () => LeaveCell(cell);
        cell.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => DragItem(slot)),
            Callable.From<Vector2, Variant, bool>((_, data) => CanDropOn(slot, DragPayload.From(data))),
            Callable.From<Vector2, Variant>((_, data) => DropOn(slot, DragPayload.From(data))));
        cell.GuiInput += received => ClickItem(slot, received);
        Slots.AddChild(cell);
        _cells.Add(cell);
    }

    private void ShowItemIn(ItemCell cell, BagItem? instance)
    {
        var item = instance != null ? FindItem(instance.ItemId) : null;

        cell.ShowItem(item, instance?.Count ?? 0, CharacterInventory.IsDisabled(instance));

        if (item != null && instance != null)
        {
            cell.SetMark(ItemTooltipMapper.RarityOf(item, instance), _itemTooltipMapper.GemColorOf(item));
        }
        else
        {
            cell.SetMark(null, null);
        }
    }

    private Variant DragItem(int slot)
    {
        if (_storage == null || _inventory == null || _access is not { CanWithdraw: true }
            || !_storage.CanMoveFrom(slot, _inventory))
        {
            return default;
        }

        var cell = _cells[slot];

        _drag = new ItemDrag(cell, slot, _storage.Slots[slot]!);
        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);

        return new DragPayload { Source = Source, Slot = slot };
    }

    private bool CanDropOn(int slot, DragPayload? payload)
    {
        if (_storage == null || payload == null || _access is not { CanDeposit: true } access
            || !_storage.IsUsableSlot(slot))
        {
            return false;
        }

        return payload.Source == Source
            ? access.CanWithdraw && payload.Slot != slot
            : payload.Source == DragSource.Bag;
    }

    private void DropOn(int slot, DragPayload? payload)
    {
        if (payload == null || !CanDropOn(slot, payload))
        {
            return;
        }

        if (payload.Source == Source)
        {
            EmitSignal(SignalName.RearrangeRequested, payload.Slot, slot);
        }
        else
        {
            RequestDeposit(payload.Slot, slot, Input.IsKeyPressed(Key.Shift));
        }
    }

    private void ClickItem(int slot, InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            LeftClickItem(slot, button);
        }
        else if (received is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } click
                 && HasItem(slot) && _access is { CanWithdraw: true })
        {
            _cells[slot].AcceptEvent();
            OpenItemMenu(slot, click.GlobalPosition);
        }
    }

    private void LeftClickItem(int slot, InputEventMouseButton button)
    {
        if (!button.Pressed && _quickMoveSlot == slot)
        {
            RequestWithdrawal(slot, null, false);
        }

        _quickMoveSlot = button is { Pressed: true, ShiftPressed: true, DoubleClick: false } && HasItem(slot)
            ? slot
            : null;
    }

    private bool HasItem(int slot)
    {
        return _storage != null && _storage.IsUsableSlot(slot) && _storage.Slots[slot] != null;
    }

    private void OpenItemMenu(int slot, Vector2 position)
    {
        _menuSlot = new MenuSlot(slot, _storage!.Slots[slot]!.ItemId);

        ShowItemMenuEntries();
        ItemMenu.GlobalPosition = position.Clamp(Vector2.Zero, GetViewportRect().Size - ItemMenu.Size);
        ItemMenu.Show();
        ShowTooltip();
    }

    private void CloseItemMenu()
    {
        _menuSlot = null;

        ItemMenu.Hide();
        ShowTooltip();
    }

    private void ShowItemMenuEntries()
    {
        if (_menuSlot is not { } menu || _storage == null || _inventory == null)
        {
            return;
        }

        if (_storage.Slots[menu.Slot]?.ItemId != menu.ItemId || _access is not { CanWithdraw: true })
        {
            CloseItemMenu();

            return;
        }

        MenuWithdrawButton.Disabled = !_storage.CanMoveFrom(menu.Slot, _inventory);
        ItemMenu.ResetSize();
    }

    private void WithdrawMenuItem()
    {
        if (_menuSlot is not { } menu)
        {
            return;
        }

        CloseItemMenu();
        RequestWithdrawal(menu.Slot, null, true);
    }

    private void RequestWithdrawal(int slot, int? bagSlot, bool isCountAsked)
    {
        if (_storage is not { } storage || _inventory is not { } inventory
            || _access is not { CanWithdraw: true } access || storage.Slots[slot] is not { } stack)
        {
            return;
        }

        var isSendable = storage.Withdraw(slot, 1, bagSlot, inventory, _itemTable, out _) != null;

        RequestMove(new MoveQuestion("storage.withdraw", WithdrawalMessageKey, stack, () => storage.Slots[slot],
            () => access.CanWithdraw,
            count => EmitSignal(SignalName.WithdrawalRequested, slot, count, bagSlot ?? NoChosenSlot)),
            isCountAsked && isSendable);
    }

    private void RequestDeposit(int bagSlot, int? slot, bool isCountAsked, Func<bool>? isAllowed = null)
    {
        if (_storage is not { } storage || _inventory is not { } inventory
            || _access is not { } access || inventory.Bag[bagSlot] is not { } stack
            || (isCountAsked && !access.CanDeposit))
        {
            return;
        }

        var isSendable = access.Accepts(stack, _itemTable)
                         && storage.Deposit(bagSlot, 1, slot, inventory, _itemTable, out _) != null;

        RequestMove(new MoveQuestion("storage.deposit", "storage.deposit.message", stack,
            () => _inventory?.Bag[bagSlot], () => access.CanDeposit && isAllowed?.Invoke() != false,
            count => EmitSignal(SignalName.DepositRequested, bagSlot, count, slot ?? NoChosenSlot)),
            isCountAsked && isSendable);
    }

    private void RequestMove(MoveQuestion question, bool isCountAsked)
    {
        var count = question.Item.Count;

        if (!isCountAsked || count <= 1)
        {
            CloseQuestion();
            question.MoveRequest(count);

            return;
        }

        _question = question;

        QuantityPopup.Open(_localizer.Text($"{question.KeyPrefix}.title"),
            _localizer.Text(question.MessageKey, new Dictionary<string, object> { ["maximum"] = count }),
            _localizer.Text($"{question.KeyPrefix}.confirm"), count, count, false);
    }

    private void ConfirmQuestion(int count)
    {
        if (_question is { } question && question.IsAllowed())
        {
            question.MoveRequest(count);
        }
    }

    private void CloseQuestion()
    {
        QuantityPopup.Hide();
        _question = null;
    }

    private void OnVisibilityChanged()
    {
        if (!IsVisibleInTree())
        {
            CloseQuestion();
            CloseItemMenu();

            if (_drag != null)
            {
                GetViewport().GuiCancelDrag();
            }

            _hoveredCell = null;
            _quickMoveSlot = null;
        }

        ShowTooltip();
        ShowDropRing();
    }

    private void HoverCell(ItemCell cell)
    {
        _hoveredCell = cell;

        ShowTooltip();
        ShowDropRing();
    }

    private void LeaveCell(ItemCell cell)
    {
        if (_hoveredCell != cell)
        {
            return;
        }

        _hoveredCell = null;

        ShowTooltip();
        ShowDropRing();
    }

    private void ShowTooltip()
    {
        if (_hoveredCell is not { } cell || _storage == null || _player is not { } player || !IsVisibleInTree()
            || GetViewport().GuiIsDragging() || ItemMenu.Visible
            || _storage.Slots[_cells.IndexOf(cell)] is not { } instance
            || FindItem(instance.ItemId) is not { } item)
        {
            Tooltip.Hide();

            return;
        }

        Tooltip.ShowItem(_itemTooltipMapper.Map(item, instance, ItemPlace.Bag, player, DateTimeOffset.UtcNow), [],
            cell.GetGlobalRect());
    }

    private void ShowDropRing()
    {
        var payload = IsVisibleInTree() ? DragPayload.From(GetViewport().GuiGetDragData()) : null;

        for (var index = 0; index < _cells.Count; index++)
        {
            _cells[index].ShowDropRing(_cells[index] == _hoveredCell && CanDropOn(index, payload));
        }
    }

    private ItemEntry? FindItem(int itemId)
    {
        return _itemTable.TryGetById(itemId, out var item) ? item : null;
    }

    private record MenuSlot(int Slot, int ItemId);

    private record ItemDrag(ItemCell Cell, int Slot, BagItem Item);

    private record MoveQuestion(string KeyPrefix, string MessageKey, BagItem Item, Func<BagItem?> CurrentItem,
        Func<bool> IsAllowed, Action<int> MoveRequest);
}
