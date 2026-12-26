using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Features.Trade;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Trade;

[TestSuite]
[RequireGodotRuntime]
public class TradeWindowTests
{
    private const string WindowPath = "res://Features/Trade/TradeWindow.tscn";

    private const uint PlayerId = 22;

    private const uint PartnerId = 23;

    private const int SwordItemId = 289;

    private const int PotionItemId = 850;

    private const int DeedItemId = 3988;

    private const int SwordBagSlot = 0;

    private const int PotionBagSlot = 1;

    private const int DeedBagSlot = 2;

    private const long PlayerGold = 2_500;

    private const int SettleFrames = 4;

    private static readonly Vector2 WindowPosition = new(120, 80);

    private TradeSession _session = null!;

    [BeforeTest]
    public void OpenSession()
    {
        _session = new TradeSession(new InviteQueue());
        _session.Open(new TradeStartedEvent(TradeKind.Character, PlayerId, PartnerId), PlayerId);
    }

    [TestCase]
    public async Task A_bag_item_dropped_on_an_own_slot_requests_a_put_of_one()
    {
        var window = AddWindow();
        var puts = new List<Put>();

        window.ItemPutRequested += (tradeSlot, bagSlot, count) => puts.Add(new Put(tradeSlot, bagSlot, count));
        await Settle();

        await DropBagItem(window, SwordBagSlot, OwnCellAt(window, 3));

        AssertThat(puts).ContainsExactly(new Put(3, SwordBagSlot, 1));
    }

    [TestCase]
    public async Task A_stack_dropped_on_an_own_slot_asks_for_the_count_first()
    {
        var window = AddWindow();
        var puts = new List<Put>();

        window.ItemPutRequested += (tradeSlot, bagSlot, count) => puts.Add(new Put(tradeSlot, bagSlot, count));
        await Settle();

        await DropBagItem(window, PotionBagSlot, OwnCellAt(window, 4));

        AssertThat(puts).IsEmpty();
        AssertThat(window.QuantityPopup.Visible).IsTrue();
        AssertThat(window.QuantityPopup.QuantityEdit.Text).IsEqual("20");

        window.QuantityPopup.QuantityEdit.Text = "7";
        window.QuantityPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(puts).ContainsExactly(new Put(4, PotionBagSlot, 7));
    }

    [TestCase]
    public async Task A_ship_deed_dropped_on_an_own_slot_shows_the_warning_and_requests_the_put()
    {
        var window = AddWindow();
        var puts = new List<Put>();

        window.ItemPutRequested += (tradeSlot, bagSlot, count) => puts.Add(new Put(tradeSlot, bagSlot, count));
        await Settle();

        await DropBagItem(window, DeedBagSlot, OwnCellAt(window, 0));

        AssertThat(window.MessagePopup.Visible).IsTrue();
        AssertThat(window.MessagePopup.MessageLabel.Text)
            .IsEqual("Trading of Vessel Deed will result in a decrease of ship level and EXP");
        AssertThat(puts).ContainsExactly(new Put(0, DeedBagSlot, 1));
    }

    [TestCase]
    public async Task A_bag_item_that_is_in_the_trade_is_not_dropped_again()
    {
        _session.AddItem(new TradeItemAddedEvent(PlayerId, 0, SwordBagSlot, BuildSword()));

        var window = AddWindow();
        var puts = new List<Put>();

        window.ItemPutRequested += (tradeSlot, bagSlot, count) => puts.Add(new Put(tradeSlot, bagSlot, count));
        await Settle();

        await DropBagItem(window, SwordBagSlot, OwnCellAt(window, 1));

        AssertThat(puts).IsEmpty();
    }

    [TestCase]
    public async Task The_partner_side_is_hidden_until_the_partner_locks()
    {
        _session.AddItem(new TradeItemAddedEvent(PartnerId, 2, 9, BuildSword()));
        _session.ChangeGold(new TradeGoldChangedEvent(PartnerId, 1_250));

        var window = AddWindow();

        await Settle();

        AssertThat(window.PartnerGold.Text).IsEqual("—");
        AssertThat(PartnerCellAt(window, 2).MouseDefaultCursorShape).IsEqual(Control.CursorShape.Forbidden);
        AssertThat(window.PartnerLocked.ButtonPressed).IsFalse();

        _session.ReceiveLock(new TradeLockedEvent(PartnerId));
        window.Refresh();

        AssertThat(window.PartnerGold.Text).IsEqual("1,250");
        AssertThat(PartnerCellAt(window, 2).MouseDefaultCursorShape).IsEqual(Control.CursorShape.Arrow);
        AssertThat(window.PartnerLocked.ButtonPressed).IsTrue();
    }

    [TestCase]
    public async Task Lock_turns_off_the_own_changes_and_confirm_turns_on_when_both_sides_lock()
    {
        var window = AddWindow();

        await Settle();

        AssertThat(window.LockButton.Disabled).IsFalse();
        AssertThat(window.ConfirmButton.Disabled).IsTrue();

        _session.Lock();
        window.Refresh();

        AssertThat(window.LockButton.Disabled).IsTrue();
        AssertThat(window.SetGoldButton.Disabled).IsTrue();
        AssertThat(window.OwnLocked.ButtonPressed).IsTrue();
        AssertThat(window.ConfirmButton.Disabled).IsTrue();
        AssertThat(OwnCellAt(window, 0).MouseDefaultCursorShape).IsEqual(Control.CursorShape.Forbidden);

        _session.ReceiveLock(new TradeLockedEvent(PartnerId));
        window.Refresh();

        AssertThat(window.ConfirmButton.Disabled).IsFalse();

        _session.Confirm();
        _session.ReceiveConfirm(new TradeConfirmedEvent(PartnerId));
        window.Refresh();

        AssertThat(window.ConfirmButton.Disabled).IsTrue();
        AssertThat(window.OwnConfirmed.ButtonPressed).IsTrue();
        AssertThat(window.PartnerConfirmed.ButtonPressed).IsTrue();
        AssertThat(window.CancelButton.Disabled).IsFalse();
    }

    [TestCase]
    public async Task Set_asks_for_the_gold_up_to_the_gold_of_the_player()
    {
        var window = AddWindow();
        var golds = new List<long>();

        window.GoldSetRequested += gold => golds.Add(gold);
        await Settle();

        window.SetGoldButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(window.QuantityPopup.Visible).IsTrue();

        window.QuantityPopup.QuantityEdit.Text = "9999";
        window.QuantityPopup.QuantityEdit.EmitSignal(LineEdit.SignalName.TextChanged, "9999");

        AssertThat(window.QuantityPopup.QuantityEdit.Text).IsEqual("2500");

        window.QuantityPopup.QuantityEdit.Text = "0";
        window.QuantityPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(golds).ContainsExactly(0L);
    }

    [TestCase]
    public async Task Cancel_and_close_request_the_cancel()
    {
        var window = AddWindow();
        var cancels = 0;

        window.CancelRequested += () => cancels++;
        await Settle();

        window.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);
        window.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(cancels).IsEqual(2);
    }

    private static ItemCell OwnCellAt(TradeWindow window, int slot)
    {
        return window.OwnGrid.GetChild<ItemCell>(slot);
    }

    private static ItemCell PartnerCellAt(TradeWindow window, int slot)
    {
        return window.PartnerGrid.GetChild<ItemCell>(slot);
    }

    private static async Task Settle()
    {
        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }
    }

    private static async Task DropBagItem(Control owner, int bagSlot, Control target)
    {
        var viewport = owner.GetViewport();
        var start = new Vector2(4, 4);
        var end = target.GetGlobalRect().GetCenter();

        await MoveMouse(viewport, start, start, 0);
        owner.ForceDrag(new DragPayload { Source = DragSource.Bag, Slot = bagSlot }, new Control());
        await MoveMouse(viewport, start, end, MouseButtonMask.Left);
        await MoveMouse(viewport, end, end, MouseButtonMask.Left);
        viewport.PushInput(new InputEventMouseButton
        {
            Position = end, GlobalPosition = end, ButtonIndex = MouseButton.Left, Pressed = false,
        }, true);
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

    private static BagItem BuildSword()
    {
        return BuildItem(SwordItemId, 1);
    }

    private static BagItem BuildItem(int itemId, int count)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static CharacterState BuildPlayer()
    {
        return new CharacterState(PlayerId, CharacterControlType.Player, 1, "Anne",
            System.Numerics.Vector2.Zero, 0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5,
            PlayerGold, 0f, null, null, PlayerId, "Anne");
    }

    private TradeWindow AddWindow()
    {
        var player = BuildPlayer();
        var bag = new BagSync(24,
        [
            new BagSlot(SwordBagSlot, BuildSword()),
            new BagSlot(PotionBagSlot, BuildItem(PotionItemId, 20)),
            new BagSlot(DeedBagSlot, BuildItem(DeedItemId, 1)),
        ]);
        var inventory = new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player, bag, false,
            new BagItem?[34], [], player.WorldId));
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<TradeWindow>();
        var characters = new CharacterTable([]);

        window.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(
            new ItemTable(
            [
                new ItemEntry { Id = SwordItemId, Name = "Short Sword", TypeId = 1, MaxStackSize = 1 },
                new ItemEntry { Id = PotionItemId, Name = "Weightless Potion", TypeId = 31, MaxStackSize = 99 },
                new ItemEntry { Id = DeedItemId, Name = "Vessel Deed", TypeId = 43, MaxStackSize = 1 },
            ]),
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), characters),
            null!, new Localizer("en"));
        window.SetPlayer(player);
        window.ShowTrade(_session, inventory, "Anne", "Gorn");
        window.Show();

        return AutoFree(window)!;
    }

    private record Put(int TradeSlot, int BagSlot, int Count);
}
