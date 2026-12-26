using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Bag;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Inventory;

[TestSuite]
[RequireGodotRuntime]
public class InventoryWindowTests
{
    private const string WindowPath = "res://Features/Inventory/Bag/InventoryWindow.tscn";

    private const uint PlayerId = 11;

    private const int SwordItemId = 289;

    private const int RightHandCell = 0;

    private const int LeftHandCell = 1;

    private const int DragSteps = 6;

    private const int SettleFrames = 4;

    private const float PreviewDragDistance = 40;

    private static readonly Vector2 WindowPosition = new(120, 80);

    [TestCase]
    public async Task Dragging_a_bag_item_to_another_bag_cell_requests_a_move()
    {
        var window = AddWindow(BuildInventory());
        var moves = new List<SlotPair>();

        window.BagItemMoveRequested += (source, destination) => moves.Add(new SlotPair(source, destination));
        await Settle();

        await Drag(BagCellAt(window, 0), Center(BagCellAt(window, 5)));

        AssertThat(moves).ContainsExactly(new SlotPair(0, 5));
    }

    [TestCase]
    public async Task A_trade_item_dropped_on_a_bag_cell_requests_the_take_of_its_trade_slot()
    {
        var window = AddWindow(BuildInventory());
        var takes = new List<int>();

        window.TradeItemDropped += tradeSlot => takes.Add(tradeSlot);
        await Settle();

        await ForceDrag(window, new DragPayload { Source = DragSource.Trade, Slot = 7 }, Center(BagCellAt(window, 5)));

        AssertThat(takes).ContainsExactly(7);
    }

    [TestCase]
    public async Task Dragging_a_bag_item_to_its_equipment_slot_requests_an_equip()
    {
        var window = AddWindow(BuildInventory());
        var equips = new List<SlotPair>();

        window.BagItemEquipToSlotRequested += (source, slot) => equips.Add(new SlotPair(source, slot));
        await Settle();

        await Drag(BagCellAt(window, 0), Center(RightColumnCellAt(window, RightHandCell)));

        AssertThat(equips).ContainsExactly(new SlotPair(0, (int)EquipmentSlot.RightHand));
    }

    [TestCase]
    public async Task Dragging_a_bag_item_across_the_character_preview_does_not_turn_the_character()
    {
        var window = AddWindow(BuildInventory());

        await Settle();

        var yaw = window.CharacterPortrait.Yaw;

        await Drag(BagCellAt(window, 0), Center(LeftColumnCellAt(window, 0)));

        AssertThat(window.CharacterPortrait.Yaw).IsEqual(yaw);
    }

    [TestCase]
    public async Task Dragging_on_the_character_preview_turns_the_character()
    {
        var window = AddWindow(BuildInventory());

        await Settle();

        var yaw = window.CharacterPortrait.Yaw;

        await Drag(window.CharacterPreview, Center(window.CharacterPreview) + new Vector2(PreviewDragDistance, 0));

        AssertThat(window.CharacterPortrait.Yaw).IsNotEqual(yaw);
    }

    [TestCase]
    public async Task Dragging_an_equipped_item_to_an_empty_bag_cell_requests_an_unequip()
    {
        var window = AddWindow(BuildInventory(EquipmentSlot.RightHand));
        var unequips = new List<SlotPair>();

        window.ItemUnequipRequested += (slot, destination) => unequips.Add(new SlotPair(slot, destination));
        await Settle();

        await Drag(RightColumnCellAt(window, RightHandCell), Center(BagCellAt(window, 5)));

        AssertThat(unequips).ContainsExactly(new SlotPair((int)EquipmentSlot.RightHand, 5));
    }

    [TestCase]
    public async Task Dragging_a_bag_item_out_of_the_window_asks_before_it_requests_a_throw()
    {
        var window = AddWindow(BuildInventory());
        var throws = new List<SlotPair>();

        window.BagItemThrowRequested += (source, count) => throws.Add(new SlotPair(source, count));
        await Settle();

        await Drag(BagCellAt(window, 0), OutsidePoint());

        AssertThat(window.ConfirmPopup.Visible).IsTrue();

        window.ConfirmPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(throws).ContainsExactly(new SlotPair(0, 1));
    }

    [TestCase]
    public async Task Dragging_an_equipped_item_out_of_the_window_asks_for_no_throw()
    {
        var window = AddWindow(BuildInventory(EquipmentSlot.RightHand));

        await Settle();

        await Drag(RightColumnCellAt(window, RightHandCell), OutsidePoint());

        AssertThat(window.ConfirmPopup.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_bag_payload_from_another_control_moves_the_bag_item_it_names()
    {
        var window = AddWindow(BuildInventory());
        var moves = new List<SlotPair>();

        window.BagItemMoveRequested += (source, destination) => moves.Add(new SlotPair(source, destination));
        await Settle();

        await ForceDrag(window, new DragPayload { Source = DragSource.Bag, Slot = 0 }, Center(BagCellAt(window, 5)));

        AssertThat(moves).ContainsExactly(new SlotPair(0, 5));
    }

    [TestCase]
    public async Task A_payload_from_another_source_does_not_equip_the_bag_item_of_its_slot()
    {
        var window = AddWindow(BuildInventory());
        var equips = new List<SlotPair>();

        window.BagItemEquipToSlotRequested += (source, slot) => equips.Add(new SlotPair(source, slot));
        await Settle();

        await ForceDrag(window, new DragPayload { Source = DragSource.TemporaryBag, Slot = 0 },
            Center(RightColumnCellAt(window, RightHandCell)));
        await ForceDrag(window, new DragPayload { Source = DragSource.Equipment, Slot = 0 },
            Center(RightColumnCellAt(window, LeftHandCell)));

        AssertThat(equips).IsEmpty();
    }

    [TestCase]
    public async Task Drag_data_that_is_not_a_payload_does_not_move_a_bag_item()
    {
        var window = AddWindow(BuildInventory());
        var moves = new List<SlotPair>();

        window.BagItemMoveRequested += (source, destination) => moves.Add(new SlotPair(source, destination));
        await Settle();

        await ForceDrag(window, 0, Center(BagCellAt(window, 5)));

        AssertThat(moves).IsEmpty();
    }

    [TestCase]
    public async Task In_repair_a_drag_of_a_bag_item_moves_nothing()
    {
        var window = AddWindow(BuildInventory());
        var moves = new List<SlotPair>();

        window.IsRepairing = true;
        window.BagItemMoveRequested += (source, destination) => moves.Add(new SlotPair(source, destination));
        await Settle();

        await Drag(BagCellAt(window, 0), Center(BagCellAt(window, 5)));

        AssertThat(moves).IsEmpty();
    }

    [TestCase]
    public async Task In_repair_a_left_click_asks_a_repair_of_a_filled_cell_only()
    {
        var window = AddWindow(BuildInventory());
        var repairs = new List<RepairRequest>();

        window.IsRepairing = true;
        window.ItemRepairRequested += (place, slot) => repairs.Add(new RepairRequest(place, slot));
        await Settle();

        Press(BagCellAt(window, 0), MouseButton.Left);
        Press(BagCellAt(window, 5), MouseButton.Left);

        AssertThat(repairs).ContainsExactly(new RepairRequest(ItemPlace.Bag, 0));
    }

    [TestCase]
    public async Task In_repair_a_right_click_and_a_double_click_open_no_item_menu_and_use_nothing()
    {
        var window = AddWindow(BuildInventory());
        var equips = new List<int>();

        window.IsRepairing = true;
        window.BagItemEquipRequested += equips.Add;
        await Settle();

        Press(BagCellAt(window, 0), MouseButton.Right);
        BagCellAt(window, 0).EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, DoubleClick = true });

        AssertThat(window.ItemMenu.Visible).IsFalse();
        AssertThat(equips).IsEmpty();
    }

    [TestCase]
    public async Task With_the_shop_open_a_right_click_opens_the_item_menu_with_sell_as_the_first_entry()
    {
        var window = AddWindow(BuildInventory());
        var sales = new List<int>();

        window.IsSellingToShop = true;
        window.BagItemSellRequested += (source, _) => sales.Add(source);
        await Settle();

        Press(BagCellAt(window, 0), MouseButton.Right);

        AssertThat(window.ItemMenu.Visible).IsTrue();
        AssertThat(window.MenuTargetButton.Visible).IsTrue();
        AssertThat(window.MenuTargetButton.Text).IsEqual("Sell");
        AssertThat(window.MenuTargetButton.GetIndex()).IsEqual(0);
        AssertThat(sales).IsEmpty();

        window.MenuTargetButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(sales).ContainsExactly(0);
        AssertThat(window.ItemMenu.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_sell_entry_goes_away_when_the_shop_closes_while_the_item_menu_is_open()
    {
        var window = AddWindow(BuildInventory());

        window.IsSellingToShop = true;
        await Settle();
        Press(BagCellAt(window, 0), MouseButton.Right);

        window.IsSellingToShop = false;
        await Settle();

        AssertThat(window.ItemMenu.Visible).IsTrue();
        AssertThat(window.MenuTargetButton.Visible).IsFalse();
    }

    [TestCase]
    public async Task With_the_shop_closed_the_item_menu_has_no_sell_entry()
    {
        var window = AddWindow(BuildInventory());

        await Settle();
        Press(BagCellAt(window, 0), MouseButton.Right);

        AssertThat(window.MenuTargetButton.Visible).IsFalse();
    }

    [TestCase]
    public async Task With_the_shop_open_a_shift_click_requests_a_quick_sale_at_the_release()
    {
        var window = AddWindow(BuildInventory());
        var quickSales = new List<int>();

        window.IsSellingToShop = true;
        window.BagItemQuickSellRequested += quickSales.Add;
        await Settle();

        ShiftLeft(BagCellAt(window, 0), isPressed: true);

        AssertThat(quickSales).IsEmpty();

        ShiftLeft(BagCellAt(window, 0), isPressed: false);

        AssertThat(quickSales).ContainsExactly(0);
    }

    [TestCase]
    public async Task With_the_shop_open_a_shift_double_click_requests_one_quick_sale_and_equips_nothing()
    {
        var window = AddWindow(BuildInventory());
        var quickSales = new List<int>();
        var equips = new List<int>();

        window.IsSellingToShop = true;
        window.BagItemQuickSellRequested += quickSales.Add;
        window.BagItemEquipRequested += equips.Add;
        await Settle();

        ShiftLeft(BagCellAt(window, 0), isPressed: true);
        ShiftLeft(BagCellAt(window, 0), isPressed: false);
        ShiftLeft(BagCellAt(window, 0), isPressed: true, isDoubleClick: true);
        ShiftLeft(BagCellAt(window, 0), isPressed: false);

        AssertThat(quickSales).ContainsExactly(0);
        AssertThat(equips).IsEmpty();
    }

    [TestCase]
    public async Task With_the_shop_closed_a_shift_click_requests_no_quick_sale()
    {
        var window = AddWindow(BuildInventory());
        var quickSales = new List<int>();

        window.BagItemQuickSellRequested += quickSales.Add;
        await Settle();

        ShiftLeft(BagCellAt(window, 0), isPressed: true);
        ShiftLeft(BagCellAt(window, 0), isPressed: false);

        AssertThat(quickSales).IsEmpty();
    }

    [TestCase]
    public async Task A_shift_drag_splits_the_stack_and_requests_no_quick_sale_wherever_it_ends()
    {
        var window = AddWindow(BuildInventory(new BagSync(24, [new BagSlot(0, BuildSword() with { Count = 5 })]),
            new BagItem?[34]));
        var quickSales = new List<int>();
        var splits = new List<SlotPair>();

        window.IsSellingToShop = true;
        window.BagItemQuickSellRequested += quickSales.Add;
        window.BagItemSplitRequested += (source, _, destination) => splits.Add(new SlotPair(source, destination));
        await Settle();
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = true });

        await Drag(BagCellAt(window, 0), Center(BagCellAt(window, 5)), isShiftPressed: true);

        AssertThat(window.QuantityPopup.Visible).IsTrue();
        window.QuantityPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Settle();

        await Drag(BagCellAt(window, 0), Center(BagCellAt(window, 0)), isShiftPressed: true);
        await Drag(BagCellAt(window, 0), OutsidePoint(), isShiftPressed: true);
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = false });

        AssertThat(splits).ContainsExactly(new SlotPair(0, 5));
        AssertThat(quickSales).IsEmpty();
    }

    [TestCase]
    public async Task A_bank_item_drops_only_on_a_slot_inside_the_bag_capacity()
    {
        var window = AddWindow(BuildInventory());
        var drops = new List<SlotPair>();

        window.BankItemDropped += (bankSlot, bagSlot) => drops.Add(new SlotPair(bankSlot, bagSlot));
        await Settle();

        var payload = new DragPayload { Source = DragSource.Bank, Slot = 7 };

        await ForceDrag(window, payload, Center(BagCellAt(window, 0)));
        await ForceDrag(window, payload, Center(BagCellAt(window, 24)));

        AssertThat(drops).ContainsExactly(new SlotPair(7, 0));
    }

    [TestCase]
    public async Task With_the_bank_open_deposit_is_the_first_entry_of_the_item_menu_until_the_bank_closes()
    {
        var window = AddWindow(BuildInventory());
        var deposits = new List<int>();

        window.IsBankOpen = true;
        window.BagItemBankDepositRequested += deposits.Add;
        await Settle();

        Press(BagCellAt(window, 0), MouseButton.Right);

        AssertThat(window.MenuTargetButton.Visible).IsTrue();
        AssertThat(window.MenuTargetButton.Text).IsEqual("Deposit");
        AssertThat(window.MenuTargetButton.GetIndex()).IsEqual(0);

        window.MenuTargetButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(deposits).ContainsExactly(0);

        Press(BagCellAt(window, 0), MouseButton.Right);
        window.IsBankOpen = false;
        await Settle();

        AssertThat(window.ItemMenu.Visible).IsTrue();
        AssertThat(window.MenuTargetButton.Visible).IsFalse();
    }

    [TestCase]
    public async Task With_the_bank_open_a_shift_double_click_requests_one_deposit_and_equips_nothing()
    {
        var window = AddWindow(BuildInventory());
        var deposits = new List<int>();
        var equips = new List<int>();
        var uses = new List<int>();

        window.IsBankOpen = true;
        window.BagItemBankQuickDepositRequested += deposits.Add;
        window.BagItemEquipRequested += equips.Add;
        window.BagItemUseRequested += uses.Add;
        await Settle();

        ShiftLeft(BagCellAt(window, 0), isPressed: true);

        AssertThat(deposits).IsEmpty();

        ShiftLeft(BagCellAt(window, 0), isPressed: false);
        window.ShowInventory(BuildInventory(new BagSync(24, []), new BagItem?[34]));
        ShiftLeft(BagCellAt(window, 0), isPressed: true, isDoubleClick: true);
        ShiftLeft(BagCellAt(window, 0), isPressed: false);

        AssertThat(deposits).ContainsExactly(0);
        AssertThat(equips).IsEmpty();
        AssertThat(uses).IsEmpty();
    }

    [TestCase]
    public async Task With_the_bank_open_a_shift_drag_requests_no_quick_deposit_wherever_it_ends()
    {
        var window = AddWindow(BuildInventory());
        var deposits = new List<int>();

        window.IsBankOpen = true;
        window.BagItemBankQuickDepositRequested += deposits.Add;
        await Settle();

        await Drag(BagCellAt(window, 0), Center(BagCellAt(window, 5)), isShiftPressed: true);
        await Drag(BagCellAt(window, 0), Center(BagCellAt(window, 0)), isShiftPressed: true);
        await Drag(BagCellAt(window, 0), OutsidePoint(), isShiftPressed: true);

        AssertThat(deposits).IsEmpty();
    }

    [TestCase]
    public async Task A_vault_item_drops_only_on_a_slot_inside_the_bag_capacity()
    {
        var window = AddWindow(BuildInventory());
        var drops = new List<SlotPair>();

        window.VaultItemDropped += (vaultSlot, bagSlot) => drops.Add(new SlotPair(vaultSlot, bagSlot));
        await Settle();

        var payload = new DragPayload { Source = DragSource.Vault, Slot = 7 };

        await ForceDrag(window, payload, Center(BagCellAt(window, 0)));
        await ForceDrag(window, payload, Center(BagCellAt(window, 24)));

        AssertThat(drops).ContainsExactly(new SlotPair(7, 0));
    }

    [TestCase]
    public async Task An_open_item_menu_does_not_go_from_the_bank_to_the_vault()
    {
        var window = AddWindow(BuildInventory());
        var vault = BuildVault();
        var deposits = new List<int>();

        window.VaultAccess = () => vault;
        window.IsBankOpen = true;
        window.BagItemBankDepositRequested += deposits.Add;
        window.BagItemVaultDepositRequested += deposits.Add;
        await Settle();
        Press(BagCellAt(window, 0), MouseButton.Right);

        AssertThat(window.MenuTargetButton.Visible).IsTrue();

        window.IsBankOpen = false;
        window.MenuTargetButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(deposits).IsEmpty();
        AssertThat(window.ItemMenu.Visible).IsTrue();
        AssertThat(window.MenuTargetButton.Visible).IsFalse();

        window.IsBankOpen = true;
        await Settle();

        AssertThat(window.MenuTargetButton.Visible).IsFalse();
    }

    [TestCase]
    public async Task An_open_item_menu_does_not_go_from_the_shop_to_the_vault()
    {
        var window = AddWindow(BuildInventory());
        var vault = BuildVault();
        var deposits = new List<int>();

        window.VaultAccess = () => vault;
        window.IsSellingToShop = true;
        window.BagItemVaultDepositRequested += deposits.Add;
        await Settle();
        Press(BagCellAt(window, 0), MouseButton.Right);

        AssertThat(window.MenuTargetButton.Text).IsEqual("Sell");

        window.IsSellingToShop = false;
        await Settle();

        AssertThat(window.ItemMenu.Visible).IsTrue();
        AssertThat(window.MenuTargetButton.Visible).IsFalse();

        window.MenuTargetButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(deposits).IsEmpty();

        Press(BagCellAt(window, 0), MouseButton.Right);

        AssertThat(window.MenuTargetButton.Visible).IsTrue();
        AssertThat(window.MenuTargetButton.Text).IsEqual("Deposit");
    }

    [TestCase]
    public async Task A_shift_release_after_the_target_changed_moves_nothing()
    {
        var window = AddWindow(BuildInventory());
        var vault = BuildVault();
        var moves = new List<int>();

        window.VaultAccess = () => vault;
        window.BagItemBankQuickDepositRequested += moves.Add;
        window.BagItemQuickSellRequested += moves.Add;
        window.BagItemVaultQuickDepositRequested += moves.Add;
        await Settle();

        window.IsBankOpen = true;
        ShiftLeft(BagCellAt(window, 0), isPressed: true);
        window.IsBankOpen = false;
        ShiftLeft(BagCellAt(window, 0), isPressed: false);

        window.IsSellingToShop = true;
        ShiftLeft(BagCellAt(window, 0), isPressed: true);
        window.IsSellingToShop = false;
        ShiftLeft(BagCellAt(window, 0), isPressed: false);

        AssertThat(moves).IsEmpty();

        ShiftLeft(BagCellAt(window, 0), isPressed: true);
        ShiftLeft(BagCellAt(window, 0), isPressed: false);

        AssertThat(moves).ContainsExactly(0);
    }

    private static Vault BuildVault()
    {
        var members = new GuildMemberList();

        members.ReceivePage(new GuildMemberPageReceivedEvent(0, new GuildHeader(5, "Crew", 4),
            [new GuildMember(PlayerId, "T1", "Champion", 40, true,
                GuildPermissions.ViewVault | GuildPermissions.Deposit)],
            true));

        return new Vault(members, PlayerId, TimeProvider.System);
    }

    private static void ShiftLeft(Control cell, bool isPressed, bool isDoubleClick = false)
    {
        cell.EmitSignal(Control.SignalName.GuiInput, new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = isPressed, DoubleClick = isDoubleClick, ShiftPressed = true,
        });
    }

    private static void Press(Control cell, MouseButton button)
    {
        cell.EmitSignal(Control.SignalName.GuiInput, new InputEventMouseButton { ButtonIndex = button, Pressed = true });
    }

    private static ItemCell BagCellAt(InventoryWindow window, int slot)
    {
        return window.BagGrid.GetChild<ItemCell>(slot);
    }

    private static ItemCell RightColumnCellAt(InventoryWindow window, int index)
    {
        return window.RightColumn.GetChild<ItemCell>(index);
    }

    private static ItemCell LeftColumnCellAt(InventoryWindow window, int index)
    {
        return window.LeftColumn.GetChild<ItemCell>(index);
    }

    private static Vector2 Center(Control control)
    {
        return control.GetGlobalRect().GetCenter();
    }

    private static Vector2 OutsidePoint()
    {
        return new Vector2(4, 4);
    }

    private static async Task Settle()
    {
        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }
    }

    private static async Task Drag(Control source, Vector2 target, bool isShiftPressed = false)
    {
        var viewport = source.GetViewport();
        var start = Center(source);

        await MoveMouse(viewport, start, start, 0);

        viewport.PushInput(ButtonEvent(start, true, isShiftPressed), true);

        var previous = start;

        for (var step = 1; step <= DragSteps; step++)
        {
            var position = start.Lerp(target, step / (float)DragSteps) + new Vector2(0, step == 1 ? 12 : 0);

            await MoveMouse(viewport, previous, position, MouseButtonMask.Left);

            previous = position;
        }

        await MoveMouse(viewport, previous, target, MouseButtonMask.Left);

        viewport.PushInput(ButtonEvent(target, false, isShiftPressed), true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static async Task ForceDrag(Control owner, Variant data, Vector2 target)
    {
        var viewport = owner.GetViewport();
        var start = OutsidePoint();

        await MoveMouse(viewport, start, start, 0);

        owner.ForceDrag(data, new Control());

        await MoveMouse(viewport, start, target, MouseButtonMask.Left);
        await MoveMouse(viewport, target, target, MouseButtonMask.Left);

        viewport.PushInput(ButtonEvent(target, false), true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static async Task MoveMouse(Viewport viewport, Vector2 from, Vector2 to, MouseButtonMask mask)
    {
        viewport.PushInput(new InputEventMouseMotion
        {
            Position = to, GlobalPosition = to, Relative = to - from, ButtonMask = mask,
        }, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static InputEventMouseButton ButtonEvent(Vector2 position, bool isPressed, bool isShiftPressed = false)
    {
        return new InputEventMouseButton
        {
            Position = position, GlobalPosition = position, ButtonIndex = MouseButton.Left, Pressed = isPressed,
            ButtonMask = isPressed ? MouseButtonMask.Left : 0, ShiftPressed = isShiftPressed,
        };
    }

    private static CharacterInventory BuildInventory()
    {
        return BuildInventory(new BagSync(24, [new BagSlot(0, BuildSword())]), new BagItem?[34]);
    }

    private static CharacterInventory BuildInventory(EquipmentSlot equipped)
    {
        var equipment = new BagItem?[34];

        equipment[(int)equipped] = BuildSword();

        return BuildInventory(new BagSync(24, []), equipment);
    }

    private static CharacterInventory BuildInventory(BagSync bag, BagItem?[] equipment)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1",
            System.Numerics.Vector2.Zero, 0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5,
            2_500, 0f, null, null, PlayerId, "T1");

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player, bag, false, equipment,
            [], player.WorldId));
    }

    private static BagItem BuildSword()
    {
        return new BagItem(SwordItemId, 0, 1, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static InventoryWindow AddWindow(CharacterInventory inventory)
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<InventoryWindow>();
        var characters = new CharacterTable([]);

        window.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(
            new ItemTable(
            [
                new ItemEntry
                {
                    Id = SwordItemId, Name = "Short Sword", TypeId = 1, EquipSlots = [9, 6], MaxStackSize = 1,
                    CanThrow = true,
                },
            ]),
            new SkillTable([]), new SkillBag(),
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]),
                characters),
            null!, new Localizer("en"), characters, null!, new RigTable([]), null!, null!,
            new RefineEffectTable([]), new GemTable([]));
        window.ShowInventory(inventory);
        window.Show();

        return AutoFree(window)!;
    }

    private record SlotPair(int First, int Second);

    private record RepairRequest(ItemPlace Place, int Slot);
}
