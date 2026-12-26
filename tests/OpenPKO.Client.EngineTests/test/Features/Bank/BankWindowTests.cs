using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Bank;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Messages.Bank.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Bank;

[TestSuite]
[RequireGodotRuntime]
public class BankWindowTests
{
    private const string WindowPath = "res://Features/Bank/BankWindow.tscn";

    private const uint PlayerId = 22;

    private const int SwordItemId = 289;

    private const int PotionItemId = 850;

    private const int SwordSlot = 0;

    private const int PotionSlot = 1;

    private const int FreeSlot = 9;

    private const int BlockedSlot = 24;

    private const int SettleFrames = 4;

    private static readonly Vector2 WindowPosition = new(120, 80);

    private CharacterInventory _inventory = null!;

    private BankSession _bank = null!;

    private List<Move> _deposits = null!;

    private List<Move> _withdrawals = null!;

    private List<Rearrangement> _rearrangements = null!;

    [BeforeTest]
    public void OpenBank()
    {
        _inventory = new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, BuildPlayer(),
            BuildContents(), false, new BagItem?[34], [], PlayerId));
        _bank = new BankSession();
        _bank.Change(new BankChangedEvent(BuildContents()));
        _deposits = [];
        _withdrawals = [];
        _rearrangements = [];
    }

    [AfterTest]
    public void ReleaseShift()
    {
        SetShift(isPressed: false);
    }

    [TestCase]
    public async Task The_window_shows_the_used_slots_and_the_capacity_and_blocks_the_cells_past_it()
    {
        var window = await AddWindow();
        var grid = window.StorageGrid;

        AssertThat(grid.UsedSlots.Text).IsEqual("2 / 24");
        AssertThat(grid.Slots.GetChildCount()).IsEqual(48);
        AssertThat(CellAt(window, PotionSlot).Count.Text).IsEqual("40");
        AssertThat(CellAt(window, BlockedSlot).MouseDefaultCursorShape).IsEqual(Control.CursorShape.Forbidden);
        AssertThat(CellAt(window, FreeSlot).MouseDefaultCursorShape).IsEqual(Control.CursorShape.Arrow);
    }

    [TestCase]
    public async Task A_bag_item_dropped_on_a_slot_requests_a_deposit_of_the_full_stack()
    {
        var window = await AddWindow();

        await Drop(window, DragSource.Bag, PotionSlot, CellAt(window, FreeSlot));
        await Drop(window, DragSource.Bag, PotionSlot, CellAt(window, BlockedSlot));

        AssertThat(_deposits).ContainsExactly(new Move(PotionSlot, 40, FreeSlot));
        AssertThat(window.StorageGrid.QuantityPopup.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_shift_drop_of_a_bag_stack_asks_for_the_count_first()
    {
        var window = await AddWindow();
        var popup = window.StorageGrid.QuantityPopup;

        SetShift(isPressed: true);
        await Drop(window, DragSource.Bag, PotionSlot, CellAt(window, FreeSlot));

        AssertThat(_deposits).IsEmpty();
        AssertThat(popup.Visible).IsTrue();
        AssertThat(popup.MessageLabel.Text).IsEqual("Deposit how many? You have 40.");
        AssertThat(popup.QuantityEdit.Text).IsEqual("40");

        popup.QuantityEdit.Text = "7";
        popup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_deposits).ContainsExactly(new Move(PotionSlot, 7, FreeSlot));
    }

    [TestCase]
    public async Task A_shift_drop_of_one_item_requests_the_deposit_with_no_question()
    {
        var window = await AddWindow();

        SetShift(isPressed: true);
        await Drop(window, DragSource.Bag, SwordSlot, CellAt(window, FreeSlot));

        AssertThat(_deposits).ContainsExactly(new Move(SwordSlot, 1, FreeSlot));
        AssertThat(window.StorageGrid.QuantityPopup.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_bank_item_dropped_on_another_slot_requests_a_move_inside_the_bank()
    {
        var window = await AddWindow();

        await Drop(window, DragSource.Bank, PotionSlot, CellAt(window, SwordSlot));

        AssertThat(_rearrangements).ContainsExactly(new Rearrangement(PotionSlot, SwordSlot));
        AssertThat(_deposits).IsEmpty();
    }

    [TestCase]
    public async Task A_vault_item_dropped_on_a_bank_slot_requests_nothing()
    {
        var window = await AddWindow();

        await Drop(window, DragSource.Vault, PotionSlot, CellAt(window, FreeSlot));

        AssertThat(_deposits).IsEmpty();
        AssertThat(_rearrangements).IsEmpty();
    }

    [TestCase]
    public async Task A_bank_item_dropped_on_the_bag_requests_a_withdrawal_and_with_shift_asks_for_the_count()
    {
        var window = await AddWindow();
        var popup = window.StorageGrid.QuantityPopup;

        window.StorageGrid.DropOnBag(PotionSlot, FreeSlot);
        SetShift(isPressed: true);
        window.StorageGrid.DropOnBag(PotionSlot, FreeSlot);

        AssertThat(popup.Visible).IsTrue();
        AssertThat(popup.MessageLabel.Text).IsEqual("Withdraw how many? The bank has 40.");

        popup.QuantityEdit.Text = "3";
        popup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_withdrawals).ContainsExactly(new Move(PotionSlot, 40, FreeSlot), new Move(PotionSlot, 3, FreeSlot));
    }

    [TestCase]
    public async Task The_question_closes_when_the_stack_that_it_is_about_changes()
    {
        var window = await AddWindow();

        SetShift(isPressed: true);
        window.StorageGrid.DropOnBag(PotionSlot, FreeSlot);
        _bank.Change(new BankChangedEvent(new BagSync(null, [new BagSlot(PotionSlot, null)])
        {
            Type = BagSyncType.Bank,
        }));
        window.ShowBank(_bank, _inventory);

        AssertThat(window.StorageGrid.QuantityPopup.Visible).IsFalse();
    }

    [TestCase]
    public async Task No_drag_starts_from_a_bank_slot_while_the_bag_is_locked()
    {
        var window = await AddWindow();
        var viewport = window.GetViewport();

        _inventory.ChangeBagLock(new BagLockReportedEvent(true));
        await StartDrag(CellAt(window, PotionSlot));

        AssertThat(viewport.GuiIsDragging()).IsFalse();

        await Release(viewport);
        _inventory.ChangeBagLock(new BagLockReportedEvent(false));
        await StartDrag(CellAt(window, PotionSlot));

        AssertThat(viewport.GuiIsDragging()).IsTrue();

        await Release(viewport);
    }

    [TestCase]
    public async Task A_stored_item_shows_its_tooltip()
    {
        var window = await AddWindow();

        CellAt(window, SwordSlot).EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(window.StorageGrid.Tooltip.Visible).IsTrue();

        CellAt(window, SwordSlot).EmitSignal(Control.SignalName.MouseExited);

        AssertThat(window.StorageGrid.Tooltip.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_shift_click_on_a_bank_item_requests_a_withdrawal_of_the_full_stack_at_the_release()
    {
        var window = await AddWindow();

        SetShift(isPressed: true);
        ShiftLeft(CellAt(window, PotionSlot), isPressed: true);

        AssertThat(_withdrawals).IsEmpty();

        ShiftLeft(CellAt(window, PotionSlot), isPressed: false);
        ShiftLeft(CellAt(window, PotionSlot), isPressed: true, isDoubleClick: true);
        ShiftLeft(CellAt(window, PotionSlot), isPressed: false);

        AssertThat(_withdrawals).ContainsExactly(new Move(PotionSlot, 40, StorageGrid.NoChosenSlot));
        AssertThat(window.StorageGrid.QuantityPopup.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_shift_drag_from_a_bank_slot_requests_no_withdrawal()
    {
        var window = await AddWindow();
        var cell = CellAt(window, PotionSlot);
        var viewport = window.GetViewport();

        await StartDrag(cell, isShiftPressed: true);

        AssertThat(viewport.GuiIsDragging()).IsTrue();

        await Release(viewport);

        AssertThat(_withdrawals).IsEmpty();
    }

    [TestCase]
    public async Task The_withdraw_entry_of_the_item_menu_asks_for_the_count_of_a_stack()
    {
        var window = await AddWindow();
        var grid = window.StorageGrid;

        RightClick(CellAt(window, PotionSlot));

        AssertThat(grid.ItemMenu.Visible).IsTrue();
        AssertThat(grid.MenuWithdrawButton.Text).IsEqual("Withdraw");

        grid.MenuWithdrawButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(grid.ItemMenu.Visible).IsFalse();
        AssertThat(grid.QuantityPopup.Visible).IsTrue();

        grid.QuantityPopup.QuantityEdit.Text = "3";
        grid.QuantityPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_withdrawals).ContainsExactly(new Move(PotionSlot, 3, StorageGrid.NoChosenSlot));
    }

    [TestCase]
    public async Task The_withdraw_entry_moves_one_item_with_no_question()
    {
        var window = await AddWindow();

        RightClick(CellAt(window, SwordSlot));
        window.StorageGrid.MenuWithdrawButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(_withdrawals).ContainsExactly(new Move(SwordSlot, 1, StorageGrid.NoChosenSlot));
        AssertThat(window.StorageGrid.QuantityPopup.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_withdraw_entry_is_disabled_while_the_bag_is_locked()
    {
        var window = await AddWindow();

        RightClick(CellAt(window, PotionSlot));
        _inventory.ChangeBagLock(new BagLockReportedEvent(true));
        window.ShowBank(_bank, _inventory);

        AssertThat(window.StorageGrid.ItemMenu.Visible).IsTrue();
        AssertThat(window.StorageGrid.MenuWithdrawButton.Disabled).IsTrue();
    }

    [TestCase]
    public async Task The_item_menu_closes_when_its_item_goes_and_with_the_bank()
    {
        var window = await AddWindow();
        var menu = window.StorageGrid.ItemMenu;

        RightClick(CellAt(window, PotionSlot));
        _bank.Change(new BankChangedEvent(new BagSync(null, [new BagSlot(PotionSlot, null)])
        {
            Type = BagSyncType.Bank,
        }));
        window.ShowBank(_bank, _inventory);

        AssertThat(menu.Visible).IsFalse();

        RightClick(CellAt(window, SwordSlot));

        AssertThat(menu.Visible).IsTrue();

        window.Hide();

        AssertThat(menu.Visible).IsFalse();
    }

    private static void ShiftLeft(Control cell, bool isPressed, bool isDoubleClick = false)
    {
        cell.EmitSignal(Control.SignalName.GuiInput, new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = isPressed, DoubleClick = isDoubleClick, ShiftPressed = true,
        });
    }

    private static void RightClick(Control cell)
    {
        cell.EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true });
    }

    private static ItemCell CellAt(BankWindow window, int slot)
    {
        return window.StorageGrid.Slots.GetChild<ItemCell>(slot);
    }

    private static void SetShift(bool isPressed)
    {
        Input.ParseInputEvent(new InputEventKey
        {
            Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = isPressed,
        });
        Input.FlushBufferedEvents();
    }

    private static async Task Drop(Control owner, DragSource source, int slot, Control target)
    {
        var viewport = owner.GetViewport();
        var start = new Vector2(4, 4);
        var end = target.GetGlobalRect().GetCenter();

        await MoveMouse(viewport, start, start, 0);
        owner.ForceDrag(new DragPayload { Source = source, Slot = slot }, new Control());
        await MoveMouse(viewport, start, end, MouseButtonMask.Left);
        await MoveMouse(viewport, end, end, MouseButtonMask.Left);
        PushButton(viewport, end, isPressed: false);
        await ISceneRunner.SyncProcessFrame;
    }

    private static async Task StartDrag(Control source, bool isShiftPressed = false)
    {
        var viewport = source.GetViewport();
        var start = source.GetGlobalRect().GetCenter();

        await MoveMouse(viewport, start, start, 0);
        PushButton(viewport, start, isPressed: true, isShiftPressed);
        await MoveMouse(viewport, start, start + new Vector2(0, 12), MouseButtonMask.Left);
        await MoveMouse(viewport, start + new Vector2(0, 12), start + new Vector2(0, 60), MouseButtonMask.Left);
    }

    private static async Task Release(Viewport viewport)
    {
        PushButton(viewport, new Vector2(4, 4), isPressed: false);
        await ISceneRunner.SyncProcessFrame;
    }

    private static void PushButton(Viewport viewport, Vector2 position, bool isPressed, bool isShiftPressed = false)
    {
        viewport.PushInput(new InputEventMouseButton
        {
            Position = position, GlobalPosition = position, ButtonIndex = MouseButton.Left, Pressed = isPressed,
            ButtonMask = isPressed ? MouseButtonMask.Left : 0, ShiftPressed = isShiftPressed,
        }, true);
    }

    private static async Task MoveMouse(Viewport viewport, Vector2 from, Vector2 to, MouseButtonMask mask)
    {
        viewport.PushInput(new InputEventMouseMotion
        {
            Position = to, GlobalPosition = to, Relative = to - from, ButtonMask = mask,
        }, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static BagSync BuildContents()
    {
        return new BagSync(24,
        [
            new BagSlot(SwordSlot, BuildItem(SwordItemId, 1)),
            new BagSlot(PotionSlot, BuildItem(PotionItemId, 40)),
        ]);
    }

    private static BagItem BuildItem(int itemId, int count)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static CharacterState BuildPlayer()
    {
        return new CharacterState(PlayerId, CharacterControlType.Player, 1, "Anne", System.Numerics.Vector2.Zero, 0, 0,
            0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId,
            "Anne");
    }

    private async Task<BankWindow> AddWindow()
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<BankWindow>();

        window.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(
            new ItemTable(
            [
                new ItemEntry { Id = SwordItemId, Name = "Short Sword", TypeId = 1, MaxStackSize = 1 },
                new ItemEntry { Id = PotionItemId, Name = "Weightless Potion", TypeId = 31, MaxStackSize = 99 },
            ]),
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), new CharacterTable([])),
            null!, new Localizer("en"));
        window.SetPlayer(BuildPlayer());
        window.ShowBank(_bank, _inventory);
        window.Show();
        window.StorageGrid.DepositRequested += (source, count, slot) => _deposits.Add(new Move(source, count, slot));
        window.StorageGrid.WithdrawalRequested += (source, count, slot) =>
            _withdrawals.Add(new Move(source, count, slot));
        window.StorageGrid.RearrangeRequested += (source, slot) => _rearrangements.Add(new Rearrangement(source, slot));

        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }

        return AutoFree(window)!;
    }

    private record Move(int Source, int Count, int Target);

    private record Rearrangement(int Source, int Target);
}
