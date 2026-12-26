using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.BlackMarket;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.BlackMarket.Data;
using OpenPKO.Client.Messages.BlackMarket.Events;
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

namespace OpenPKO.Client.EngineTests.Test.Features.BlackMarket;

[TestSuite]
[RequireGodotRuntime]
public class BlackMarketWindowTests
{
    private const string WindowPath = "res://Features/BlackMarket/BlackMarketWindow.tscn";

    private const uint PlayerId = 12;

    private const uint NpcId = 42;

    private const int LogId = 3_989;

    private const int PlankId = 3_100;

    private const int CoinId = 855;

    private const int ChestId = 3_457;

    private const int SettleFrames = 4;

    private static readonly Vector2 WindowPosition = new(300, 80);

    private static readonly BlackMarketExchange LogsForPlanks = new(LogId, 3, PlankId, 2, 0);

    private static readonly BlackMarketExchange CoinsForChest = new(CoinId, 600, ChestId, 1, 0);

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = LogId, Name = "Log", TypeId = 31, MaxStackSize = 99 },
        new ItemEntry { Id = PlankId, Name = "Plank", TypeId = 31, MaxStackSize = 99 },
        new ItemEntry { Id = CoinId, Name = "Coin", TypeId = 31, MaxStackSize = 999 },
        new ItemEntry { Id = ChestId, Name = "Chest", TypeId = 31, MaxStackSize = 1 },
    ]);

    [TestCase]
    public void Each_exchange_shows_its_receive_item_and_count_and_an_exchange_the_bag_cannot_pay_for_is_dim()
    {
        var window = AddWindow(OpenMarket(), BuildInventory(new BagSlot(0, BuildItem(LogId, 3))));

        AssertThat(ShownCells(window.ExchangeGrid).Count).IsEqual(16);
        AssertThat(ShownCells(window.ExchangeGrid)[0].Count.Text).IsEqual("2");
        AssertThat(ShownCells(window.ExchangeGrid)[0].Modulate).IsEqual(Colors.White);
        AssertThat(ShownCells(window.ExchangeGrid)[1].Modulate).IsNotEqual(Colors.White);
        AssertThat(ShownCells(window.ReceivedGrid).Count).IsEqual(8);
        AssertThat(window.Title).IsEqual("Black market");
    }

    [TestCase]
    public void A_right_click_on_an_exchange_asks_for_it()
    {
        var window = AddWindow(OpenMarket(), BuildInventory());
        var requests = new List<int>();

        window.ExchangeRequested += index => requests.Add(index);

        Click(ShownCells(window.ExchangeGrid)[1], MouseButton.Right);
        Click(ShownCells(window.ExchangeGrid)[4], MouseButton.Right);

        AssertThat(requests).ContainsExactly(1);
    }

    [TestCase]
    public async Task An_exchange_dropped_on_the_received_grid_asks_for_it()
    {
        var window = AddWindow(OpenMarket(), BuildInventory());
        var requests = new List<int>();

        window.ExchangeRequested += index => requests.Add(index);

        await Settle();
        await ForceDrag(window, new DragPayload { Source = DragSource.BlackMarket, Slot = 0, ItemId = PlankId },
            Center(ShownCells(window.ReceivedGrid)[2]));

        AssertThat(requests).ContainsExactly(0);
    }

    [TestCase]
    public void The_confirm_box_names_both_sides_and_its_confirm_reports_the_exchange()
    {
        var window = AddWindow(OpenMarket(), BuildInventory());
        var confirmed = new List<int>();

        window.ExchangeConfirmed += index => confirmed.Add(index);
        window.RequestExchange(0);

        AssertThat(window.IsConfirming).IsTrue();
        AssertThat(window.ConfirmPopup.MessageLabel.Text).IsEqual("Give 3 x Log for 2 x Plank?");

        window.ConfirmPopup.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(confirmed).ContainsExactly(0);
    }

    [TestCase]
    public void The_received_grid_shows_each_done_exchange()
    {
        var market = OpenMarket();
        var inventory = BuildInventory();
        var window = AddWindow(market, inventory);

        market.Receive(new BlackMarketExchangedEvent(LogsForPlanks));
        window.ShowMarket(market, inventory);

        AssertThat(ShownCells(window.ReceivedGrid)[0].Count.Text).IsEqual("2");
        AssertThat(ShownCells(window.ReceivedGrid)[0].SlotIcon.Visible).IsFalse();
        AssertThat(ShownCells(window.ReceivedGrid)[1].SlotIcon.Visible).IsTrue();
    }

    private static BlackMarketSession OpenMarket()
    {
        var market = new BlackMarketSession();

        market.Open(new BlackMarketOpenedEvent(NpcId, [LogsForPlanks, CoinsForChest]), "Wood Processing Merchant");

        return market;
    }

    private static CharacterInventory BuildInventory(params BagSlot[] slots)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1", System.Numerics.Vector2.Zero,
            0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null,
            PlayerId, "T1");

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player,
            new BagSync(24, slots), false, new BagItem?[CharacterInventory.EquipmentSlotCount], [],
            player.WorldId));
    }

    private static BagItem BuildItem(int itemId, int count = 1)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static List<ItemCell> ShownCells(GridContainer grid)
    {
        return grid.GetChildren().OfType<ItemCell>().Where(cell => cell.Visible).ToList();
    }

    private static void Click(Control cell, MouseButton button)
    {
        cell.EmitSignal(Control.SignalName.GuiInput, new InputEventMouseButton { ButtonIndex = button, Pressed = false });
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

    private static async Task ForceDrag(Control owner, Variant data, Vector2 target)
    {
        var viewport = owner.GetViewport();
        var start = OutsidePoint();

        await MoveMouse(viewport, start, start, 0);

        owner.ForceDrag(data, new Control());

        await MoveMouse(viewport, start, target, MouseButtonMask.Left);
        await MoveMouse(viewport, target, target, MouseButtonMask.Left);

        viewport.PushInput(new InputEventMouseButton
        {
            Position = target, GlobalPosition = target, ButtonIndex = MouseButton.Left, Pressed = false,
        }, true);
        await ISceneRunner.SyncProcessFrame;
        await MoveMouse(viewport, target, start, 0);
    }

    private static async Task MoveMouse(Viewport viewport, Vector2 from, Vector2 to, MouseButtonMask mask)
    {
        viewport.PushInput(new InputEventMouseMotion
        {
            Position = to, GlobalPosition = to, Relative = to - from, ButtonMask = mask,
        }, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static BlackMarketWindow AddWindow(BlackMarketSession market, CharacterInventory inventory)
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<BlackMarketWindow>();
        var localizer = new Localizer("en");

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(Items,
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), new CharacterTable([])),
            null!, localizer);
        localizer.BindTree(window);
        window.Show();
        window.ShowMarket(market, inventory);

        return AutoFree(window)!;
    }
}
