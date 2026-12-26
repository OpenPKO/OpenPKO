using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Guild;

[TestSuite]
[RequireGodotRuntime]
public class VaultViewTests
{
    private const string ViewPath = "res://Features/Guild/VaultView.tscn";

    private const uint PlayerId = 22;

    private const int SwordItemId = 289;

    private const int PotionItemId = 850;

    private const int SwordSlot = 0;

    private const int PotionSlot = 1;

    private const int FreeSlot = 9;

    private const int SettleFrames = 4;

    private const GuildPermissions EachVaultPermission =
        GuildPermissions.ViewVault | GuildPermissions.Deposit | GuildPermissions.Take;

    private static readonly Vector2 ViewPosition = new(120, 80);

    private static readonly ItemTable Items = new(
    [
        new ItemEntry { Id = SwordItemId, Name = "Short Sword", TypeId = 1, MaxStackSize = 1, CanTrade = true },
        new ItemEntry { Id = PotionItemId, Name = "Potion", TypeId = 31, MaxStackSize = 99, CanTrade = true },
    ]);

    private CharacterInventory _inventory = null!;

    private GuildMemberList _members = null!;

    private ManualTimeProvider _time = null!;

    private Vault _vault = null!;

    private List<Move> _deposits = null!;

    private List<Move> _withdrawals = null!;

    private List<Rearrangement> _rearrangements = null!;

    [BeforeTest]
    public void FillVault()
    {
        _inventory = BuildInventory(BuildItem(SwordItemId, 1), BuildItem(PotionItemId, 40));
        _members = new GuildMemberList();
        _time = new ManualTimeProvider();
        _vault = new Vault(_members, PlayerId, _time);
        _vault.Change(new VaultChangedEvent(BuildContents()));
        _deposits = [];
        _withdrawals = [];
        _rearrangements = [];
        ChangePermission(EachVaultPermission);
    }

    [TestCase]
    public async Task A_bag_item_and_a_vault_item_drop_on_a_slot_and_a_bank_item_does_not()
    {
        var view = await AddView();

        await Drop(view, DragSource.Bag, PotionSlot, CellAt(view, FreeSlot));
        await Drop(view, DragSource.Vault, PotionSlot, CellAt(view, FreeSlot));
        await Drop(view, DragSource.Bank, PotionSlot, CellAt(view, FreeSlot));

        AssertThat(_deposits).ContainsExactly(new Move(PotionSlot, 40, FreeSlot));
        AssertThat(_rearrangements).ContainsExactly(new Rearrangement(PotionSlot, FreeSlot));
    }

    [TestCase]
    public async Task With_no_deposit_permission_a_slot_refuses_a_bag_item_during_the_drag()
    {
        ChangePermission(GuildPermissions.ViewVault | GuildPermissions.Take);

        var view = await AddView();
        var viewport = view.GetViewport();
        var cell = CellAt(view, FreeSlot);

        await StartForcedDrag(view, DragSource.Bag, PotionSlot, cell);

        AssertThat(cell.DropRing.Visible).IsFalse();

        PushButton(viewport, cell.GetGlobalRect().GetCenter(), isPressed: false);
        await ISceneRunner.SyncProcessFrame;

        AssertThat(_deposits).IsEmpty();
    }

    [TestCase]
    public async Task With_no_take_permission_no_drag_starts_and_no_item_menu_opens()
    {
        ChangePermission(GuildPermissions.ViewVault | GuildPermissions.Deposit);

        var view = await AddView();
        var viewport = view.GetViewport();

        await StartDrag(CellAt(view, PotionSlot));

        AssertThat(viewport.GuiIsDragging()).IsFalse();

        await Release(viewport);
        RightClick(CellAt(view, PotionSlot));

        AssertThat(view.StorageGrid.ItemMenu.Visible).IsFalse();
        AssertThat(_withdrawals).IsEmpty();
    }

    [TestCase]
    public async Task A_lost_take_permission_ends_the_drag_and_closes_the_item_menu_and_the_question()
    {
        var view = await AddView();
        var viewport = view.GetViewport();
        var grid = view.StorageGrid;

        RightClick(CellAt(view, PotionSlot));
        ChangePermission(GuildPermissions.ViewVault);
        view.ShowVault(_vault, _inventory);

        AssertThat(grid.ItemMenu.Visible).IsFalse();

        ChangePermission(EachVaultPermission);
        view.ShowVault(_vault, _inventory);
        await StartDrag(CellAt(view, PotionSlot));

        AssertThat(viewport.GuiIsDragging()).IsTrue();

        ChangePermission(GuildPermissions.ViewVault);
        view.ShowVault(_vault, _inventory);

        AssertThat(viewport.GuiIsDragging()).IsFalse();

        await Release(viewport);
        ChangePermission(EachVaultPermission);
        view.ShowVault(_vault, _inventory);
        AskToWithdraw(view);

        AssertThat(grid.QuantityPopup.Visible).IsTrue();

        ChangePermission(GuildPermissions.ViewVault);
        view.ShowVault(_vault, _inventory);

        AssertThat(grid.QuantityPopup.Visible).IsFalse();
        AssertThat(_withdrawals).IsEmpty();
    }

    [TestCase]
    public async Task The_wait_blocks_each_slot_shows_the_seconds_and_ends_after_3_seconds()
    {
        var view = await AddView();
        var grid = view.StorageGrid;

        AssertThat(grid.Wait.Visible).IsFalse();

        _vault.Rearrange(PotionSlot, FreeSlot, _inventory, out _);
        await ISceneRunner.SyncProcessFrame;

        AssertThat(grid.Wait.Visible).IsTrue();
        AssertThat(grid.WaitTime.Text).IsEqual("3 s");
        AssertThat(CellAt(view, PotionSlot).CooldownFill.Visible).IsTrue();
        AssertThat(CellAt(view, FreeSlot).CooldownFill.Visible).IsFalse();
        AssertThat(CellAt(view, FreeSlot).MouseDefaultCursorShape).IsEqual(Control.CursorShape.Forbidden);

        await Drop(view, DragSource.Bag, SwordSlot, CellAt(view, FreeSlot));
        grid.DropOnBag(PotionSlot, FreeSlot);
        grid.AskToDeposit(PotionSlot);
        RightClick(CellAt(view, PotionSlot));

        AssertThat(grid.ItemMenu.Visible).IsFalse();
        AssertThat(grid.QuantityPopup.Visible).IsFalse();
        AssertThat(_deposits).IsEmpty();
        AssertThat(_withdrawals).IsEmpty();

        _time.Advance(TimeSpan.FromSeconds(1.5));
        await ISceneRunner.SyncProcessFrame;

        AssertThat(grid.WaitTime.Text).IsEqual("2 s");

        _time.Advance(TimeSpan.FromSeconds(1.5));
        await ISceneRunner.SyncProcessFrame;

        AssertThat(grid.Wait.Visible).IsFalse();
        AssertThat(CellAt(view, PotionSlot).CooldownFill.Visible).IsFalse();
        AssertThat(CellAt(view, FreeSlot).MouseDefaultCursorShape).IsEqual(Control.CursorShape.Arrow);

        grid.QuickDeposit(SwordSlot);

        AssertThat(_deposits).ContainsExactly(new Move(SwordSlot, 1, StorageGrid.NoChosenSlot));
    }

    [TestCase]
    public async Task An_open_question_closes_when_the_wait_starts()
    {
        var view = await AddView();

        AskToWithdraw(view);

        AssertThat(view.StorageGrid.QuantityPopup.Visible).IsTrue();

        _vault.Rearrange(SwordSlot, FreeSlot, _inventory, out _);
        await ISceneRunner.SyncProcessFrame;

        AssertThat(view.StorageGrid.QuantityPopup.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_question_stays_when_another_member_changes_another_slot_and_closes_when_the_stack_goes()
    {
        var view = await AddView();
        var popup = view.StorageGrid.QuantityPopup;

        AskToWithdraw(view);

        AssertThat(popup.MessageLabel.Text).IsEqual("Withdraw how many? The vault has 40.");

        _vault.Change(new VaultChangedEvent(new BagSync(48,
            [new BagSlot(PotionSlot, BuildItem(PotionItemId, 40))])));
        view.ShowVault(_vault, _inventory);

        AssertThat(popup.Visible).IsTrue();

        _vault.Change(new VaultChangedEvent(new BagSync(48, [])));
        view.ShowVault(_vault, _inventory);

        AssertThat(popup.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_drag_ends_when_another_member_takes_the_dragged_item()
    {
        var view = await AddView();
        var viewport = view.GetViewport();

        await StartDrag(CellAt(view, PotionSlot));

        AssertThat(viewport.GuiIsDragging()).IsTrue();

        _vault.Change(new VaultChangedEvent(new BagSync(48, [new BagSlot(PotionSlot, BuildItem(SwordItemId, 1))])));
        view.ShowVault(_vault, _inventory);

        AssertThat(viewport.GuiIsDragging()).IsFalse();

        await Release(viewport);
    }

    [TestCase]
    public async Task A_locked_stack_opens_no_question()
    {
        _inventory = BuildInventory(BuildItem(SwordItemId, 1), BuildItem(PotionItemId, 40) with { IsLocked = true });

        var view = await AddView();

        view.StorageGrid.AskToDeposit(PotionSlot);

        AssertThat(view.StorageGrid.QuantityPopup.Visible).IsFalse();
        AssertThat(_deposits).ContainsExactly(new Move(PotionSlot, 40, StorageGrid.NoChosenSlot));
    }

    private void ChangePermission(GuildPermissions permission)
    {
        _members.ReceivePage(new GuildMemberPageReceivedEvent(0, new GuildHeader(5, "Crew", 4),
            [new GuildMember(PlayerId, "Anne", "Champion", 40, true, permission)], true));
    }

    private static void AskToWithdraw(VaultView view)
    {
        RightClick(CellAt(view, PotionSlot));
        view.StorageGrid.MenuWithdrawButton.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static ItemCell CellAt(VaultView view, int slot)
    {
        return view.StorageGrid.Slots.GetChild<ItemCell>(slot);
    }

    private static void RightClick(ItemCell cell)
    {
        cell.EmitSignal(Control.SignalName.GuiInput,
            new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true });
    }

    private static async Task Drop(Control owner, DragSource source, int slot, Control target)
    {
        await StartForcedDrag(owner, source, slot, target);
        PushButton(owner.GetViewport(), target.GetGlobalRect().GetCenter(), isPressed: false);
        await ISceneRunner.SyncProcessFrame;
    }

    private static async Task StartForcedDrag(Control owner, DragSource source, int slot, Control target)
    {
        var viewport = owner.GetViewport();
        var start = new Vector2(4, 4);
        var end = target.GetGlobalRect().GetCenter();

        await MoveMouse(viewport, start, start, 0);
        owner.ForceDrag(new DragPayload { Source = source, Slot = slot }, new Control());
        await MoveMouse(viewport, start, end, MouseButtonMask.Left);
        await MoveMouse(viewport, end, end, MouseButtonMask.Left);
    }

    private static async Task StartDrag(Control source)
    {
        var viewport = source.GetViewport();
        var start = source.GetGlobalRect().GetCenter();

        await MoveMouse(viewport, start, start, 0);
        PushButton(viewport, start, isPressed: true);
        await MoveMouse(viewport, start, start + new Vector2(0, 12), MouseButtonMask.Left);
        await MoveMouse(viewport, start + new Vector2(0, 12), start + new Vector2(0, 60), MouseButtonMask.Left);
    }

    private static async Task Release(Viewport viewport)
    {
        PushButton(viewport, new Vector2(4, 4), isPressed: false);
        await ISceneRunner.SyncProcessFrame;
    }

    private static void PushButton(Viewport viewport, Vector2 position, bool isPressed)
    {
        viewport.PushInput(new InputEventMouseButton
        {
            Position = position, GlobalPosition = position, ButtonIndex = MouseButton.Left, Pressed = isPressed,
            ButtonMask = isPressed ? MouseButtonMask.Left : 0,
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
        return new BagSync(48,
        [
            new BagSlot(SwordSlot, BuildItem(SwordItemId, 1)),
            new BagSlot(PotionSlot, BuildItem(PotionItemId, 40)),
        ]);
    }

    private static CharacterInventory BuildInventory(BagItem sword, BagItem potion)
    {
        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, BuildPlayer(),
            new BagSync(24, [new BagSlot(SwordSlot, sword), new BagSlot(PotionSlot, potion)]), false,
            new BagItem?[34], [], PlayerId));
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

    private async Task<VaultView> AddView()
    {
        var view = GD.Load<PackedScene>(ViewPath).Instantiate<VaultView>();

        view.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(view);
        view.Position = ViewPosition;
        view.Setup(Items,
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), new CharacterTable([])),
            null!, new Localizer("en"));
        view.SetPlayer(BuildPlayer());
        view.ShowVault(_vault, _inventory);
        view.StorageGrid.DepositRequested += (source, count, slot) => _deposits.Add(new Move(source, count, slot));
        view.StorageGrid.WithdrawalRequested += (source, count, slot) =>
            _withdrawals.Add(new Move(source, count, slot));
        view.StorageGrid.RearrangeRequested += (source, slot) => _rearrangements.Add(new Rearrangement(source, slot));

        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }

        return AutoFree(view)!;
    }

    private record Move(int Source, int Count, int Target);

    private record Rearrangement(int Source, int Target);
}
