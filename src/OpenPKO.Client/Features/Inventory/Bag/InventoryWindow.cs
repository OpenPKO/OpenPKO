using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Characters.Portrait;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Buttons;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Inventory.Bag;

public partial class InventoryWindow : WindowFrame
{
    private const string SlotIconFolder = "res://Features/Inventory/Assets/SlotGlyphs";

    private const int EquipmentColumnSlotCount = 7;

    private const int CompanionSlotCount = 4;

    private const double TimedTooltipRefreshSeconds = 1.0;

    private const int SortMenuGap = 6;

    private const int ShipDeedTypeId = 43;

    private const float TurnStepDegrees = 15f;

    private const double HeldTurnDelaySeconds = 0.4;

    private const float HeldTurnDegreesPerSecond = 180f;

    private const float DragTurnDegreesPerPixel = 0.6f;

    private static readonly Dictionary<int, PortraitCamera> FullBodyFramings = new()
    {
        [1] = new PortraitCamera { Angle = 0, Distance = 7.8f, Height = 1.3f },
        [2] = new PortraitCamera { Angle = 0, Distance = 8.4f, Height = 1.4f },
        [3] = new PortraitCamera { Angle = 0, Distance = 6.8f, Height = 1.12f },
        [4] = new PortraitCamera { Angle = 0, Distance = 5.1f, Height = 0.85f },
    };

    private static readonly EquipmentLayout GearLayout = new(
        [
            EquipmentSlot.Head, EquipmentSlot.Necklace, EquipmentSlot.Body, EquipmentSlot.Gloves, EquipmentSlot.Belt,
            EquipmentSlot.Shoes, EquipmentSlot.Cloak,
        ],
        [
            EquipmentSlot.RightHand, EquipmentSlot.LeftHand, EquipmentSlot.Handguard, EquipmentSlot.Ring1,
            EquipmentSlot.Ring2, EquipmentSlot.Bracelet1, EquipmentSlot.Bracelet2,
        ],
        [EquipmentSlot.Wings, EquipmentSlot.Fairy, EquipmentSlot.RearFairy, EquipmentSlot.Mount]);

    private static readonly EquipmentLayout ApparelLayout = new(
        [
            EquipmentSlot.HeadApparel, EquipmentSlot.FaceApparel, EquipmentSlot.BodyApparel,
            EquipmentSlot.GlovesApparel, EquipmentSlot.ShoesApparel, EquipmentSlot.FairyApparel,
            EquipmentSlot.GlowApparel,
        ],
        [
            EquipmentSlot.DaggerApparel, EquipmentSlot.SwordApparel, EquipmentSlot.GreatswordApparel,
            EquipmentSlot.OffHandSwordApparel, EquipmentSlot.ShieldApparel, EquipmentSlot.GunApparel,
            EquipmentSlot.BowApparel,
        ],
        [EquipmentSlot.StaffApparel]);

    private readonly List<ItemCell> _leftColumnCells = [];

    private readonly List<ItemCell> _rightColumnCells = [];

    private readonly List<ItemCell> _companionCells = [];

    private readonly List<ItemCell> _bagCells = [];

    private readonly List<ItemCell> _temporaryBagCells = [];

    private readonly Dictionary<ItemCell, Func<HoveredSlot>> _slotsByCell = [];

    private ItemTable _itemTable = null!;

    private SkillTable _skillTable = null!;

    private SkillBag _skillBag = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private Localizer _localizer = null!;

    private CharacterInventory? _inventory;

    private CharacterState? _player;

    private SkillStateList _skillStates = new(new SkillStateTable([]));

    private EquipmentLayout _equipmentLayout = GearLayout;

    private IReadOnlyList<BagItem?> _equipment = new BagItem?[CharacterInventory.EquipmentSlotCount];

    private IReadOnlyList<BagItem?> _bag = new BagItem?[CharacterInventory.BagSlotCount];

    private IReadOnlyList<BagItem?> _temporaryBag = new BagItem?[CharacterInventory.TemporaryBagSlotCount];

    private int _bagCapacity;

    private ItemCell? _hoveredCell;

    private bool _isHoveredItemTimed;

    private double _tooltipAge;

    private bool _isBagLocked;

    private ItemCell? _draggedCell;

    private DragPayload? _draggedPayload;

    private Action<int>? _confirmQuantity;

    private Action? _confirmItemAction;

    private bool _isRepairing;

    private IReadOnlyCollection<int> _usedBagSlots = [];

    private int? _menuBagSlot;

    private BagItemTarget? _menuTarget;

    private QuickMove? _quickMove;

    private BagItemTarget _shopTarget = null!;

    private BagItemTarget _bankTarget = null!;

    private BagItemTarget _vaultTarget = null!;

    private double _turnHoldSeconds;

    private bool _isTurningCharacter;

    [Signal]
    public delegate void BagLockRequestedEventHandler();

    [Signal]
    public delegate void BagUnlockRequestedEventHandler(string code);

    [Signal]
    public delegate void UnlockCodeRejectedEventHandler(string error);

    [Signal]
    public delegate void BagItemMoveRequestedEventHandler(int source, int destination);

    [Signal]
    public delegate void BagItemSplitRequestedEventHandler(int source, int count, int destination);

    [Signal]
    public delegate void BagSortRequestedEventHandler(int key);

    [Signal]
    public delegate void BagItemUseRequestedEventHandler(int source);

    [Signal]
    public delegate void BagItemEquipRequestedEventHandler(int source);

    [Signal]
    public delegate void BagItemEquipToSlotRequestedEventHandler(int source, int slot);

    [Signal]
    public delegate void ItemUnequipRequestedEventHandler(int slot, int destination);

    [Signal]
    public delegate void TemporaryBagItemTakeRequestedEventHandler(int source, int destination);

    [Signal]
    public delegate void TemporaryBagItemSplitRequestedEventHandler(int source, int count, int destination);

    [Signal]
    public delegate void TemporaryBagTakeAllRequestedEventHandler();

    [Signal]
    public delegate void BagItemDeleteRequestedEventHandler(int source);

    [Signal]
    public delegate void BagItemThrowRequestedEventHandler(int source, int count);

    [Signal]
    public delegate void BagItemSellRequestedEventHandler(int source, Rect2 cell);

    [Signal]
    public delegate void BagItemQuickSellRequestedEventHandler(int source);

    [Signal]
    public delegate void ShopItemDroppedEventHandler(int shopItemIndex, int destination, Rect2 cell);

    [Signal]
    public delegate void ItemRepairRequestedEventHandler(ItemPlace place, int slot);

    [Signal]
    public delegate void BlacksmithPutRequestedEventHandler(int bagSlot);

    [Signal]
    public delegate void CraftPutRequestedEventHandler(int bagSlot);

    [Signal]
    public delegate void TradeItemDroppedEventHandler(int tradeSlot);

    [Signal]
    public delegate void StallItemDroppedEventHandler(int stallSlot, int bagSlot);

    [Signal]
    public delegate void BankItemDroppedEventHandler(int bankSlot, int bagSlot);

    [Signal]
    public delegate void BagItemBankDepositRequestedEventHandler(int source);

    [Signal]
    public delegate void BagItemBankQuickDepositRequestedEventHandler(int source);

    [Signal]
    public delegate void VaultItemDroppedEventHandler(int vaultSlot, int bagSlot);

    [Signal]
    public delegate void BagItemVaultDepositRequestedEventHandler(int source);

    [Signal]
    public delegate void BagItemVaultQuickDepositRequestedEventHandler(int source);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Button GearTab { get; set; } = null!;

    [Export] public Button ApparelTab { get; set; } = null!;

    [Export] public Container LeftColumn { get; set; } = null!;

    [Export] public Container RightColumn { get; set; } = null!;

    [Export] public Container CompanionRow { get; set; } = null!;

    [Export] public GridContainer BagGrid { get; set; } = null!;

    [Export] public Label BagCount { get; set; } = null!;

    [Export] public GridContainer TemporaryBagGrid { get; set; } = null!;

    [Export] public Label TemporaryBagCount { get; set; } = null!;

    [Export] public Label GoldAmount { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public PackedScene ItemCellScene { get; set; } = null!;

    [Export] public IconCaptionButton LockButton { get; set; } = null!;

    [Export] public BagUnlockForm UnlockForm { get; set; } = null!;

    [Export] public QuantityPopup QuantityPopup { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public Control DropRing { get; set; } = null!;

    [Export] public Button TakeAllButton { get; set; } = null!;

    [Export] public Button SortButton { get; set; } = null!;

    [Export] public Control SortMenu { get; set; } = null!;

    [Export] public Button SortByTypeButton { get; set; } = null!;

    [Export] public Button SortByRarityButton { get; set; } = null!;

    [Export] public Button SortByNameButton { get; set; } = null!;

    [Export] public Control ItemMenu { get; set; } = null!;

    [Export] public Button MenuTargetButton { get; set; } = null!;

    [Export] public Button MenuUseButton { get; set; } = null!;

    [Export] public Button MenuEquipButton { get; set; } = null!;

    [Export] public Button MenuDeleteButton { get; set; } = null!;

    [Export] public Button MenuThrowButton { get; set; } = null!;

    [Export] public Button MenuLockButton { get; set; } = null!;

    [Export] public Button MenuUnlockButton { get; set; } = null!;

    [Export] public Control CharacterPreview { get; set; } = null!;

    [Export] public CharacterPortrait CharacterPortrait { get; set; } = null!;

    [Export] public BaseButton TurnLeftButton { get; set; } = null!;

    [Export] public BaseButton TurnRightButton { get; set; } = null!;

    public bool IsSellingToShop { get; set; }

    public bool IsBankOpen { get; set; }

    public Func<IStorageAccess?> VaultAccess { get; set; } = () => null;

    public bool IsBlacksmithOpen { get; set; }

    public bool IsCraftOpen { get; set; }

    public bool IsRepairing
    {
        get => _isRepairing;
        set
        {
            _isRepairing = value;
            ShowTooltip();
        }
    }

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Hide;
        GearTab.Pressed += () => ShowEquipmentLayout(GearLayout);
        ApparelTab.Pressed += () => ShowEquipmentLayout(ApparelLayout);
        VisibilityChanged += ShowTooltip;
        VisibilityChanged += SortMenu.Hide;
        VisibilityChanged += CloseItemMenu;
        SortMenu.GuiInput += received => MenuClicks.Accept(SortMenu, received);
        ItemMenu.GuiInput += received => MenuClicks.Accept(ItemMenu, received);
        VisibilityChanged += () =>
        {
            if (!Visible)
            {
                QuantityPopup.Hide();
                ConfirmPopup.Hide();

                _confirmQuantity = null;
                _confirmItemAction = null;
            }
        };
        LockButton.Pressed += PressLock;
        UnlockForm.UnlockRequested += code => EmitSignal(SignalName.BagUnlockRequested, code);
        UnlockForm.CodeRejected += error => EmitSignal(SignalName.UnlockCodeRejected, error);
        QuantityPopup.Confirmed += count => _confirmQuantity?.Invoke(count);
        ConfirmPopup.Confirmed += () => _confirmItemAction?.Invoke();
        TakeAllButton.Pressed += () => EmitSignal(SignalName.TemporaryBagTakeAllRequested);
        SortButton.Pressed += ToggleSortMenu;
        SortByTypeButton.Pressed += () => SortBag(BagSortKey.Type);
        SortByRarityButton.Pressed += () => SortBag(BagSortKey.Rarity);
        SortByNameButton.Pressed += () => SortBag(BagSortKey.Name);
        _shopTarget = new BagItemTarget("inventory.item-menu.sell",
            slot => EmitSignal(SignalName.BagItemSellRequested, slot, _bagCells[slot].GetGlobalRect()),
            slot => EmitSignal(SignalName.BagItemQuickSellRequested, slot), () => true);
        _bankTarget = new BagItemTarget("inventory.item-menu.deposit",
            slot => EmitSignal(SignalName.BagItemBankDepositRequested, slot),
            slot => EmitSignal(SignalName.BagItemBankQuickDepositRequested, slot), () => true);
        _vaultTarget = new BagItemTarget("inventory.item-menu.deposit",
            slot => EmitSignal(SignalName.BagItemVaultDepositRequested, slot),
            slot => EmitSignal(SignalName.BagItemVaultQuickDepositRequested, slot),
            () => VaultAccess() is { CanDeposit: true });
        MenuTargetButton.Pressed += AskMenuTarget;
        MenuUseButton.Pressed += () => RunMenuAction(slot => EmitSignal(SignalName.BagItemUseRequested, slot));
        MenuEquipButton.Pressed += () => RunMenuAction(slot => EmitSignal(SignalName.BagItemEquipRequested, slot));
        MenuDeleteButton.Pressed += () => RunMenuAction(ConfirmDelete);
        MenuThrowButton.Pressed += () => RunMenuAction(ConfirmThrow);
        MenuLockButton.Pressed += () => RunMenuAction(_ => PressLock());
        MenuUnlockButton.Pressed += () => RunMenuAction(_ => PressLock());
        TurnLeftButton.ButtonDown += () => TurnCharacter(-TurnStepDegrees);
        TurnRightButton.ButtonDown += () => TurnCharacter(TurnStepDegrees);
        CharacterPreview.GuiInput += DragCharacter;
    }

    public override void _Input(InputEvent received)
    {
        if (received is not InputEventMouseButton { Pressed: true } click)
        {
            return;
        }

        if (SortMenu.Visible && !SortButton.GetGlobalRect().HasPoint(click.Position)
                             && MenuClicks.HandleOutsideClick(SortMenu, click))
        {
            SortMenu.Hide();
        }

        if (ItemMenu.Visible && MenuClicks.HandleOutsideClick(ItemMenu, click))
        {
            CloseItemMenu();
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragBegin)
        {
            _quickMove = null;
        }

        if (what == NotificationDragEnd)
        {
            ThrowItemDraggedOut();
            EndItemDrag();
        }

        if (what is (int)NotificationDragBegin or (int)NotificationDragEnd)
        {
            ShowTooltip();
            ShowDropRing();
        }
    }

    public override void _Process(double delta)
    {
        ShowCooldowns();
        TurnHeldCharacter(delta);

        if (ItemMenu.Visible)
        {
            ShowItemMenuEntries();
        }

        if (!_isHoveredItemTimed)
        {
            return;
        }

        _tooltipAge += delta;

        if (_tooltipAge >= TimedTooltipRefreshSeconds)
        {
            ShowTooltip();
        }
    }

    public void Setup(ItemTable itemTable, SkillTable skillTable, SkillBag skillBag,
        ItemTooltipMapper itemTooltipMapper, TextureCache textureCache, Localizer localizer,
        CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable, EffectLibrary effectLibrary,
        TableReader tableReader, RefineEffectTable refineEffectTable, GemTable gemTable)
    {
        _itemTable = itemTable;
        _skillTable = skillTable;
        _skillBag = skillBag;
        _itemTooltipMapper = itemTooltipMapper;
        _localizer = localizer;

        UnlockForm.Setup(localizer);
        Tooltip.Setup(localizer);
        CharacterPortrait.Setup(characterTable, modelFactory, rigTable, itemTable);
        CharacterPortrait.SetupItemEffects(textureCache, effectLibrary, tableReader, refineEffectTable, gemTable);
        localizer.LanguageChanged += ShowTooltip;
        TreeExiting += () => localizer.LanguageChanged -= ShowTooltip;

        AddCells(LeftColumn, _leftColumnCells, EquipmentColumnSlotCount, textureCache,
            index => EquippedAt(_equipmentLayout.LeftColumn, index));
        AddCells(RightColumn, _rightColumnCells, EquipmentColumnSlotCount, textureCache,
            index => EquippedAt(_equipmentLayout.RightColumn, index));
        AddCells(CompanionRow, _companionCells, CompanionSlotCount, textureCache,
            index => EquippedAt(_equipmentLayout.CompanionRow, index));
        AllowEquipmentDrags(_leftColumnCells, layout => layout.LeftColumn);
        AllowEquipmentDrags(_rightColumnCells, layout => layout.RightColumn);
        AllowEquipmentDrags(_companionCells, layout => layout.CompanionRow);
        AddCells(BagGrid, _bagCells, CharacterInventory.BagSlotCount, textureCache,
            index => new HoveredSlot(ItemPlace.Bag, _bag[index], index >= _bagCapacity));
        AllowBagDrags();
        AddCells(TemporaryBagGrid, _temporaryBagCells, CharacterInventory.TemporaryBagSlotCount, textureCache,
            index => new HoveredSlot(ItemPlace.TemporaryBag, _temporaryBag[index], false));
        AllowTemporaryBagDrags();

        ShowEquipmentLayout(_equipmentLayout);
    }

    public void ShowInventory(CharacterInventory inventory)
    {
        _inventory = inventory;
        _equipment = inventory.Equipment;
        _bag = inventory.Bag;
        _temporaryBag = inventory.TemporaryBag;
        _bagCapacity = inventory.BagCapacity;

        ShowEquipment();
        ShowItems(_bagCells, inventory.Bag, inventory.BagCapacity);
        ShowItems(_temporaryBagCells, inventory.TemporaryBag, CharacterInventory.TemporaryBagSlotCount);

        BagCount.Text = ToCountText(inventory.Bag, inventory.BagCapacity);
        TemporaryBagCount.Text = ToCountText(inventory.TemporaryBag, CharacterInventory.TemporaryBagSlotCount);
        TakeAllButton.Disabled = !inventory.CanTakeAllTemporaryBagItems;
        SortButton.Disabled = !inventory.CanSortBag;
        SortMenu.Visible &= inventory.CanSortBag;

        ShowBagLock(inventory.IsBagLocked, inventory.IsUnlockingBag);
        FadeUsedBagSlots();
        ShowItemMenuEntries();
        ShowTooltip();
        ShowDropRing();
        ShowEquipmentDropHints();
    }

    public void SetUsedBagSlots(IReadOnlyCollection<int> bagSlots)
    {
        _usedBagSlots = bagSlots;

        FadeUsedBagSlots();
    }

    public void SetSkillStates(SkillStateList states)
    {
        _skillStates = states;
        ShowEquipment();
    }

    public void RejectUnlockCode()
    {
        UnlockForm.RejectCode();
    }

    public void ShowPlayer(CharacterState player)
    {
        _player = player;
        GoldAmount.Text = player.Gold.ToString("N0", CultureInfo.InvariantCulture);
        // TODO: copy the pose and the fight stance of the world character, as CEquipMgr::RenderModel does.
        CharacterPortrait.ShowCharacter(player.TypeId, player.Look, FullBodyFramings.GetValueOrDefault(player.TypeId));

        ShowTooltip();
    }

    private void TurnCharacter(float degrees)
    {
        CharacterPortrait.Yaw = Mathf.Wrap(CharacterPortrait.Yaw + degrees, -180f, 180f);
    }

    private void TurnHeldCharacter(double delta)
    {
        var direction = (TurnRightButton.ButtonPressed ? 1 : 0) - (TurnLeftButton.ButtonPressed ? 1 : 0);

        if (direction == 0)
        {
            _turnHoldSeconds = 0;

            return;
        }

        _turnHoldSeconds += delta;

        if (_turnHoldSeconds >= HeldTurnDelaySeconds)
        {
            TurnCharacter(direction * HeldTurnDegreesPerSecond * (float)delta);
        }
    }

    private void DragCharacter(InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _isTurningCharacter = button.Pressed;

            return;
        }

        if (received is not InputEventMouseMotion motion)
        {
            return;
        }

        _isTurningCharacter &= motion.ButtonMask.HasFlag(MouseButtonMask.Left);

        if (_isTurningCharacter)
        {
            TurnCharacter(-motion.Relative.X * DragTurnDegreesPerPixel);
        }
    }

    private static string ToCountText(IReadOnlyList<BagItem?> items, int capacity)
    {
        var used = items.Take(capacity).Count(item => item != null);

        return string.Create(CultureInfo.InvariantCulture, $"{used} / {capacity}");
    }

    private static Texture2D LoadSlotIcon(EquipmentSlot slot)
    {
        return GD.Load<Texture2D>($"{SlotIconFolder}/{slot}.png");
    }

    private void ShowBagLock(bool isLocked, bool isUnlocking)
    {
        if (isLocked && !_isBagLocked)
        {
            UnlockForm.Clear();
        }

        _isBagLocked = isLocked;

        LockButton.IsToggled = isLocked;
        LockButton.SetCaption(_localizer, icon: isLocked ? "lock" : "lock_open",
            captionKey: isLocked ? "inventory.lock.locked" : "inventory.lock.lock");

        foreach (var cells in new[]
                     { _bagCells, _temporaryBagCells, _leftColumnCells, _rightColumnCells, _companionCells })
        {
            foreach (var cell in cells)
            {
                cell.SetLocked(isLocked);
            }
        }

        UnlockForm.Visible = isLocked;
        UnlockForm.SetWaiting(isUnlocking);
    }

    private void ShowCooldowns()
    {
        if (_inventory == null || !IsVisibleInTree())
        {
            return;
        }

        var now = DateTime.UtcNow;

        for (var index = 0; index < _bagCells.Count; index++)
        {
            _bagCells[index].ShowCooldown(_bag[index] is { } instance && FindItem(instance.ItemId) is { } item
                ? _inventory.CooldownLeftOf(item, _skillBag.CooldownClock, now)
                : 0f);
        }
    }

    private void ToggleSortMenu()
    {
        if (SortMenu.Visible)
        {
            SortMenu.Hide();

            return;
        }

        var buttonRect = SortButton.GetGlobalRect();

        SortMenu.ResetSize();
        SortMenu.GlobalPosition = new Vector2(buttonRect.End.X - SortMenu.Size.X, buttonRect.End.Y + SortMenuGap);
        SortMenu.Show();
    }

    private void SortBag(BagSortKey key)
    {
        SortMenu.Hide();
        EmitSignal(SignalName.BagSortRequested, (int)key);
    }

    private void PressLock()
    {
        if (_isBagLocked)
        {
            UnlockForm.FocusCode();
        }
        else
        {
            EmitSignal(SignalName.BagLockRequested);
        }
    }

    private void ShowEquipmentLayout(EquipmentLayout layout)
    {
        _equipmentLayout = layout;

        ShowSlotIcons(_leftColumnCells, layout.LeftColumn);
        ShowSlotIcons(_rightColumnCells, layout.RightColumn);
        ShowSlotIcons(_companionCells, layout.CompanionRow);
        ShowEquipment();
        ShowEquipmentDropHints();
        ShowTooltip();
    }

    private void ShowFittingTab(int bagSlot)
    {
        var slots = FittingSlotsAt(bagSlot);

        if (slots.Count == 0)
        {
            return;
        }

        if (ApparelLayout.Contains(slots[0]))
        {
            ApparelTab.ButtonPressed = true;
            ShowEquipmentLayout(ApparelLayout);
        }
        else if (GearLayout.Contains(slots[0]))
        {
            GearTab.ButtonPressed = true;
            ShowEquipmentLayout(GearLayout);
        }
    }

    private IReadOnlyList<EquipmentSlot> FittingSlotsAt(int bagSlot)
    {
        return _bag[bagSlot] is { } instance && FindItem(instance.ItemId) is { } item
            ? CharacterInventory.FittingSlotsOf(item)
            : [];
    }

    private void ShowEquipmentDropHints()
    {
        var isEquipmentDrag = _draggedPayload is { Source: DragSource.Bag } payload
                              && FittingSlotsAt(payload.Slot).Count > 0;

        ShowDropHints(_leftColumnCells, _equipmentLayout.LeftColumn, isEquipmentDrag);
        ShowDropHints(_rightColumnCells, _equipmentLayout.RightColumn, isEquipmentDrag);
        ShowDropHints(_companionCells, _equipmentLayout.CompanionRow, isEquipmentDrag);
    }

    private void ShowDropHints(List<ItemCell> cells, IReadOnlyList<EquipmentSlot> slots, bool isEquipmentDrag)
    {
        for (var index = 0; index < cells.Count; index++)
        {
            var isFitting = isEquipmentDrag && index < slots.Count && CanEquipItem(_draggedPayload, slots[index]);

            cells[index].ShowDropRing(isFitting);
            cells[index].SetFaded(isEquipmentDrag && !isFitting);
        }
    }

    private bool CanEquipItem(DragPayload? payload, EquipmentSlot? slot)
    {
        return slot is { } target && payload is { Source: DragSource.Bag } && _inventory != null
               && _inventory.CanEquipBagItem(payload.Slot, target, _itemTable);
    }

    private static void ShowSlotIcons(List<ItemCell> cells, IReadOnlyList<EquipmentSlot> slots)
    {
        for (var index = 0; index < cells.Count; index++)
        {
            cells[index].Visible = index < slots.Count;
            cells[index].SetSlotIcon(index < slots.Count ? LoadSlotIcon(slots[index]) : null);
        }
    }

    private void ShowEquipment()
    {
        ShowEquippedItems(_leftColumnCells, _equipmentLayout.LeftColumn);
        ShowEquippedItems(_rightColumnCells, _equipmentLayout.RightColumn);
        ShowEquippedItems(_companionCells, _equipmentLayout.CompanionRow);
    }

    private void ShowEquippedItems(List<ItemCell> cells, IReadOnlyList<EquipmentSlot> slots)
    {
        var chargedSlots = _skillStates.FindChargedSlots(_equipment, _itemTable);

        for (var index = 0; index < slots.Count; index++)
        {
            ShowItemIn(cells[index], _equipment[(int)slots[index]]);
            cells[index].ToggleFrame.Visible = chargedSlots.Contains(slots[index]);
        }
    }

    private HoveredSlot EquippedAt(IReadOnlyList<EquipmentSlot> slots, int index)
    {
        return new HoveredSlot(ItemPlace.Equipment, index < slots.Count ? _equipment[(int)slots[index]] : null,
            false);
    }

    private void AddCells(Container container, List<ItemCell> cells, int count, TextureCache textureCache,
        Func<int, HoveredSlot> slotAt)
    {
        for (var index = 0; index < count; index++)
        {
            var cell = ItemCellScene.Instantiate<ItemCell>();
            var slotIndex = index;

            cell.Setup(textureCache);
            cell.MouseEntered += () => HoverCell(cell);
            cell.MouseExited += () => LeaveCell(cell);
            container.AddChild(cell);
            cells.Add(cell);
            _slotsByCell[cell] = () => slotAt(slotIndex);
        }
    }

    private void AllowBagDrags()
    {
        for (var index = 0; index < _bagCells.Count; index++)
        {
            var slot = index;

            _bagCells[index].SetDragForwarding(
                Callable.From<Vector2, Variant>(_ => DragBagItem(slot)),
                Callable.From<Vector2, Variant, bool>((_, data) => CanDropOnBagSlot(DragPayload.From(data), slot)),
                Callable.From<Vector2, Variant>((_, data) => DropOnBagSlot(DragPayload.From(data), slot)));
            _bagCells[index].GuiInput += received => ClickBagItem(slot, received);
        }
    }

    private void AllowTemporaryBagDrags()
    {
        for (var index = 0; index < _temporaryBagCells.Count; index++)
        {
            var slot = index;

            _temporaryBagCells[index].SetDragForwarding(
                Callable.From<Vector2, Variant>(_ => DragTemporaryBagItem(slot)),
                Callable.From<Vector2, Variant, bool>((_, _) => false),
                Callable.From<Vector2, Variant>((_, _) => { }));
        }
    }

    private void AllowEquipmentDrags(List<ItemCell> cells, Func<EquipmentLayout, IReadOnlyList<EquipmentSlot>> column)
    {
        for (var index = 0; index < cells.Count; index++)
        {
            var cell = cells[index];
            var position = index;

            EquipmentSlot? SlotAt()
            {
                var slots = column(_equipmentLayout);

                return position < slots.Count ? slots[position] : null;
            }

            cell.SetDragForwarding(
                Callable.From<Vector2, Variant>(_ => DragEquippedItem(cell, SlotAt())),
                Callable.From<Vector2, Variant, bool>((_, data) => CanEquipItem(DragPayload.From(data), SlotAt())),
                Callable.From<Vector2, Variant>((_, data) => DropOnEquipmentSlot(DragPayload.From(data), SlotAt())));
            cell.GuiInput += received => ClickEquippedItem(cell, SlotAt(), received);
        }
    }

    private Variant DragBagItem(int slot)
    {
        if (IsRepairing || _inventory == null || !_inventory.CanMoveBagItemFrom(slot))
        {
            return default;
        }

        var payload = StartItemDrag(_bagCells[slot], DragSource.Bag, slot);

        ShowFittingTab(slot);
        ShowEquipmentDropHints();

        return payload;
    }

    private Variant DragTemporaryBagItem(int slot)
    {
        if (_inventory == null || !_inventory.CanTakeTemporaryBagItemFrom(slot))
        {
            return default;
        }

        return StartItemDrag(_temporaryBagCells[slot], DragSource.TemporaryBag, slot);
    }

    private Variant DragEquippedItem(ItemCell cell, EquipmentSlot? slot)
    {
        if (IsRepairing || slot is not { } equipped || _inventory == null
            || !_inventory.CanUnequipItemFrom(equipped))
        {
            return default;
        }

        return StartItemDrag(cell, DragSource.Equipment, (int)equipped);
    }

    private DragPayload StartItemDrag(ItemCell cell, DragSource source, int slot)
    {
        cell.SetDragPreview(new DragIcon(cell.Icon));
        cell.SetDragged(true);
        _draggedCell = cell;
        _draggedPayload = new DragPayload { Source = source, Slot = slot };

        return _draggedPayload;
    }

    private void EndItemDrag()
    {
        _draggedCell?.SetDragged(false);
        _draggedCell = null;
        _draggedPayload = null;

        ShowEquipmentDropHints();
    }

    private void ClickBagItem(int slot, InputEvent received)
    {
        if (IsRepairing)
        {
            ClickToRepair(_bagCells[slot], ItemPlace.Bag, slot < _bagCapacity && _bag[slot] != null ? slot : null,
                received);
        }
        else if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            LeftClickBagItem(slot, button);
        }
        else if (received is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } click
                 && HasBagItem(slot))
        {
            _bagCells[slot].AcceptEvent();

            if (IsBlacksmithOpen)
            {
                EmitSignal(SignalName.BlacksmithPutRequested, slot);
            }
            else if (IsCraftOpen)
            {
                EmitSignal(SignalName.CraftPutRequested, slot);
            }
            else
            {
                OpenItemMenu(slot, click.GlobalPosition);
            }
        }
    }

    private void LeftClickBagItem(int slot, InputEventMouseButton button)
    {
        var target = FindBagItemTarget();
        var quickMove = _quickMove;

        _quickMove = null;

        if (!button.Pressed)
        {
            if (target != null && quickMove == new QuickMove(slot, target))
            {
                target.StackMove(slot);
            }

            return;
        }

        if (button.ShiftPressed && target != null)
        {
            if (!button.DoubleClick && HasBagItem(slot))
            {
                _quickMove = new QuickMove(slot, target);
            }
        }
        else if (button.DoubleClick)
        {
            var signal = FittingSlotsAt(slot).Count > 0
                ? SignalName.BagItemEquipRequested
                : SignalName.BagItemUseRequested;

            _bagCells[slot].AcceptEvent();
            EmitSignal(signal, slot);
        }
    }

    private bool HasBagItem(int slot)
    {
        return slot < _bagCapacity && _bag[slot] != null;
    }

    private BagItemTarget? FindBagItemTarget()
    {
        if (IsBankOpen)
        {
            return _bankTarget;
        }

        if (IsSellingToShop)
        {
            return _shopTarget;
        }

        return VaultAccess() != null ? _vaultTarget : null;
    }

    private void ClickEquippedItem(ItemCell cell, EquipmentSlot? slot, InputEvent received)
    {
        if (IsRepairing)
        {
            ClickToRepair(cell, ItemPlace.Equipment,
                slot is { } filled && _equipment[(int)filled] != null ? (int)filled : null, received);

            return;
        }

        if (received is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: true }
            || slot is not { } equipped || _inventory is not { } inventory)
        {
            return;
        }

        var destination = Enumerable.Range(0, inventory.BagCapacity)
            .FirstOrDefault(bagSlot => inventory.CanUnequipItem(equipped, bagSlot), -1);

        cell.AcceptEvent();

        if (destination >= 0)
        {
            EmitSignal(SignalName.ItemUnequipRequested, (int)equipped, destination);
        }
    }

    private void ClickToRepair(ItemCell cell, ItemPlace place, int? filledSlot, InputEvent received)
    {
        if (received is not InputEventMouseButton { Pressed: true } click
            || click.ButtonIndex is not (MouseButton.Left or MouseButton.Right))
        {
            return;
        }

        cell.AcceptEvent();

        if (click is { ButtonIndex: MouseButton.Left, DoubleClick: false } && filledSlot is { } slot)
        {
            EmitSignal(SignalName.ItemRepairRequested, Variant.From(place), slot);
        }
    }

    private void OpenItemMenu(int slot, Vector2 position)
    {
        _menuBagSlot = slot;
        _menuTarget = FindBagItemTarget();

        ShowItemMenuEntries();
        ItemMenu.GlobalPosition = position.Clamp(Vector2.Zero, GetViewportRect().Size - ItemMenu.Size);
        ItemMenu.Show();
        ShowTooltip();
    }

    private void CloseItemMenu()
    {
        _menuBagSlot = null;
        _menuTarget = null;

        ItemMenu.Hide();
        ShowTooltip();
    }

    private void ShowItemMenuEntries()
    {
        if (_menuBagSlot is not { } slot || _inventory == null)
        {
            return;
        }

        if (_bag[slot] is not { } instance)
        {
            CloseItemMenu();

            return;
        }

        if (_menuTarget != FindBagItemTarget())
        {
            _menuTarget = null;
        }

        MenuTargetButton.Visible = _menuTarget != null;
        MenuTargetButton.Disabled = _menuTarget?.CanMove() != true || !_inventory.CanMoveBagItemFrom(slot);

        if (_menuTarget is { } target)
        {
            MenuTargetButton.Text = _localizer.Text(target.MenuTextKey);
        }

        MenuUseButton.Visible = FindItem(instance.ItemId) is { } item && CharacterInventory.IsUsable(item, _skillTable);
        MenuUseButton.Disabled = !_inventory.CanUseBagItem(slot, _itemTable, _skillTable, _skillBag.CooldownClock, DateTime.UtcNow);
        MenuEquipButton.Visible = FittingSlotsAt(slot).Count > 0;
        MenuEquipButton.Disabled = !_inventory.CanEquipBagItem(slot, _itemTable);
        MenuDeleteButton.Disabled = !_inventory.CanDeleteBagItem(slot, _itemTable);
        MenuThrowButton.Disabled = !_inventory.CanThrowBagItem(slot, _itemTable);
        MenuLockButton.Disabled = _isBagLocked;
        MenuUnlockButton.Disabled = !_isBagLocked;
        ItemMenu.ResetSize();
    }

    private void AskMenuTarget()
    {
        ShowItemMenuEntries();

        if (_menuTarget is { } target)
        {
            RunMenuAction(target.CountQuestion);
        }
    }

    private void RunMenuAction(Action<int> action)
    {
        if (_menuBagSlot is not { } slot)
        {
            return;
        }

        CloseItemMenu();
        action(slot);
    }

    private void ConfirmDelete(int slot)
    {
        if (_bag[slot] is not { } instance || FindItem(instance.ItemId) is not { } item)
        {
            return;
        }

        var name = instance.Count > 1
            ? _localizer.Text("inventory.delete.stack-name",
                new Dictionary<string, object> { ["count"] = instance.Count, ["name"] = item.Name })
            : item.Name;

        OpenConfirmPopup(_localizer.Text("inventory.delete.title"),
            _localizer.Text("inventory.delete.question", new Dictionary<string, object> { ["name"] = name }),
            _localizer.Text("inventory.delete.confirm"),
            () => EmitSignal(SignalName.BagItemDeleteRequested, slot));
    }

    private void ThrowItemDraggedOut()
    {
        var viewport = GetViewport();

        if (_draggedPayload is { Source: DragSource.Bag } payload && !viewport.GuiIsDragSuccessful()
            && viewport.GuiGetHoveredControl() == null)
        {
            ConfirmThrow(payload.Slot);
        }
    }

    private void ConfirmThrow(int slot)
    {
        if (_inventory == null || !_inventory.CanThrowBagItem(slot, _itemTable) || _bag[slot] is not { } instance
            || FindItem(instance.ItemId) is not { } item)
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
                () => EmitSignal(SignalName.BagItemThrowRequested, slot, 1));

            return;
        }

        _confirmQuantity = count => EmitSignal(SignalName.BagItemThrowRequested, slot, count);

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

    private void DropOnEquipmentSlot(DragPayload? payload, EquipmentSlot? slot)
    {
        if (slot is { } target && payload is { Source: DragSource.Bag })
        {
            EmitSignal(SignalName.BagItemEquipToSlotRequested, payload.Slot, (int)target);
        }
    }

    private void ShowDropRing()
    {
        var target = _hoveredCell != null ? _bagCells.IndexOf(_hoveredCell) : -1;

        var payload = _draggedPayload ?? DragPayload.From(GetViewport().GuiGetDragData());

        DropRing.Visible = target >= 0 && CanDropOnBagSlot(payload, target);

        if (DropRing.Visible)
        {
            DropRing.GlobalPosition = _bagCells[target].GlobalPosition;
            DropRing.Size = _bagCells[target].Size;
        }
    }

    private bool CanDropOnBagSlot(DragPayload? payload, int slot)
    {
        if (_inventory == null || payload == null)
        {
            return false;
        }

        return payload.Source switch
        {
            DragSource.Equipment => _inventory.CanUnequipItem((EquipmentSlot)payload.Slot, slot),
            DragSource.TemporaryBag => _inventory.CanTakeTemporaryBagItem(payload.Slot, slot, _itemTable),
            DragSource.Bag => _inventory.CanMoveBagItem(payload.Slot, slot),
            DragSource.NpcShop => FindItem(payload.ItemId) is { } shopItem
                                  && _inventory.CanAddToBagSlot(slot, shopItem, _itemTable),
            DragSource.Trade or DragSource.Stall or DragSource.Bank or DragSource.Vault => slot < _bagCapacity,
            _ => false,
        };
    }

    private void DropOnBagSlot(DragPayload? payload, int slot)
    {
        switch (payload?.Source)
        {
            case DragSource.Equipment:
                EmitSignal(SignalName.ItemUnequipRequested, payload.Slot, slot);

                break;
            case DragSource.TemporaryBag:
                DropTemporaryBagItemOnBagSlot(payload.Slot, slot);

                break;
            case DragSource.Bag:
                DropBagItemOnBagSlot(payload.Slot, slot);

                break;
            case DragSource.NpcShop:
                EmitSignal(SignalName.ShopItemDropped, payload.Slot, slot, _bagCells[slot].GetGlobalRect());

                break;
            case DragSource.Trade:
                EmitSignal(SignalName.TradeItemDropped, payload.Slot);

                break;
            case DragSource.Stall:
                EmitSignal(SignalName.StallItemDropped, payload.Slot, slot);

                break;
            case DragSource.Bank:
                EmitSignal(SignalName.BankItemDropped, payload.Slot, slot);

                break;
            case DragSource.Vault:
                EmitSignal(SignalName.VaultItemDropped, payload.Slot, slot);

                break;
        }
    }

    private void DropBagItemOnBagSlot(int source, int slot)
    {
        if (Input.IsKeyPressed(Key.Shift) && _inventory is { } inventory && inventory.CanSplitBagItem(source, slot)
            && inventory.Bag[source] is { } stack)
        {
            OpenQuantityPopup(stack.Count,
                count => EmitSignal(SignalName.BagItemSplitRequested, source, count, slot));

            return;
        }

        EmitSignal(SignalName.BagItemMoveRequested, source, slot);
    }

    private void DropTemporaryBagItemOnBagSlot(int source, int slot)
    {
        if (Input.IsKeyPressed(Key.Shift) && _inventory is { } inventory
                                          && inventory.CanSplitTemporaryBagItem(source, slot, _itemTable)
                                          && inventory.TemporaryBag[source] is { } stack)
        {
            OpenQuantityPopup(stack.Count,
                count => EmitSignal(SignalName.TemporaryBagItemSplitRequested, source, count, slot));

            return;
        }

        EmitSignal(SignalName.TemporaryBagItemTakeRequested, source, slot);
    }

    private void OpenQuantityPopup(int stackCount, Action<int> confirmSplit)
    {
        _confirmQuantity = confirmSplit;

        QuantityPopup.Open(_localizer.Text("inventory.split.title"),
            _localizer.Text("inventory.split.message",
                new Dictionary<string, object> { ["maximum"] = stackCount - 1 }),
            _localizer.Text("inventory.split.confirm"), stackCount / 2, stackCount - 1, false);
    }

    private void FadeUsedBagSlots()
    {
        for (var index = 0; index < _bagCells.Count; index++)
        {
            _bagCells[index].SetFaded(_usedBagSlots.Contains(index));
        }
    }

    private void ShowItems(List<ItemCell> cells, IReadOnlyList<BagItem?> items, int capacity)
    {
        for (var index = 0; index < cells.Count; index++)
        {
            cells[index].SetBlocked(index >= capacity);
            ShowItemIn(cells[index], items[index]);
        }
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
        _tooltipAge = 0.0;
        _isHoveredItemTimed = false;

        if (_hoveredCell == null || !IsVisibleInTree() || _player == null || GetViewport().GuiIsDragging()
            || ItemMenu.Visible)
        {
            Tooltip.Hide();

            return;
        }

        var slot = _slotsByCell[_hoveredCell]();
        var cellRect = _hoveredCell.GetGlobalRect();

        if (slot.IsLocked)
        {
            Tooltip.ShowBlockedSlot(cellRect);
        }
        else if (slot.Item != null && FindItem(slot.Item.ItemId) is { } item)
        {
            var now = DateTimeOffset.UtcNow;
            var description = _itemTooltipMapper.Map(item, slot.Item, slot.Place, _player, now);
            var equippedItems = slot.Place != ItemPlace.Equipment && !IsRepairing
                ? DescribeEquippedItems(item, _player, now)
                : [];

            _isHoveredItemTimed = description.Expiry != null
                                  || equippedItems.Any(equipped => equipped.Description.Expiry != null);
            Tooltip.ShowItem(description, equippedItems, cellRect);
        }
        else
        {
            Tooltip.Hide();
        }
    }

    private List<EquippedItemDescription> DescribeEquippedItems(ItemEntry item,
        CharacterState player, DateTimeOffset now)
    {
        var equippedItems = new List<EquippedItemDescription>();

        foreach (var slot in _inventory?.FilledFittingSlotsOf(item) ?? [])
        {
            if (_equipment[(int)slot] is { } instance && FindItem(instance.ItemId) is { } equipped)
            {
                equippedItems.Add(new EquippedItemDescription(ItemTooltipMapper.SlotNameOf(slot),
                    _itemTooltipMapper.Map(equipped, instance, ItemPlace.Equipment, player, now)));
            }
        }

        return equippedItems;
    }

    private ItemEntry? FindItem(int itemId)
    {
        return _itemTable.TryGetById(itemId, out var item) ? item : null;
    }

    private record HoveredSlot(ItemPlace Place, BagItem? Item, bool IsLocked);

    private record BagItemTarget(string MenuTextKey, Action<int> CountQuestion, Action<int> StackMove,
        Func<bool> CanMove);

    private record QuickMove(int Slot, BagItemTarget Target);

    private record EquipmentLayout(
        IReadOnlyList<EquipmentSlot> LeftColumn,
        IReadOnlyList<EquipmentSlot> RightColumn,
        IReadOnlyList<EquipmentSlot> CompanionRow)
    {
        public bool Contains(EquipmentSlot slot)
        {
            return LeftColumn.Contains(slot) || RightColumn.Contains(slot) || CompanionRow.Contains(slot);
        }
    }
}
