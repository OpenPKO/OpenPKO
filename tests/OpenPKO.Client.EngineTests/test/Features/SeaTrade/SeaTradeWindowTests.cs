using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.SeaTrade;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.SeaTrade.Data;
using OpenPKO.Client.Messages.SeaTrade.Events;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.SeaTrade;

[TestSuite]
[RequireGodotRuntime]
public class SeaTradeWindowTests
{
    private const string WindowPath = "res://Features/SeaTrade/SeaTradeWindow.tscn";

    private const uint NpcId = 42;

    private const uint ShipId = 40;

    private const int SilkId = 4_000;

    private const int SpiceId = 4_100;

    private const int CannonId = 4_200;

    private const int SettleFrames = 4;

    private static readonly Vector2 WindowPosition = new(300, 80);

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = SilkId, Name = "Silk", TypeId = 31, MaxStackSize = 50, Price = 80 },
        new ItemEntry { Id = SpiceId, Name = "Spice", TypeId = 31, MaxStackSize = 50, Price = 200 },
        new ItemEntry { Id = CannonId, Name = "Cannon", TypeId = 31, MaxStackSize = 1, Price = 900 },
    ]);

    [TestCase]
    public void The_window_shows_16_sale_slots_and_a_cargo_slot_for_each_place_in_the_cargo()
    {
        var window = AddWindow(BuildCargo());

        AssertThat(ShownCells(window.ItemGrid).Count).IsEqual(16);
        AssertThat(ShownCells(window.CargoGrid).Count).IsEqual(6);
        AssertThat(window.ItemGrid.Columns).IsEqual(8);
        AssertThat(window.CargoGrid.Columns).IsEqual(8);
        AssertThat(window.Title).IsEqual("Sea trade");
        AssertThat(window.Note).IsEqual("Chiroro");
    }

    [TestCase]
    public void The_cargo_bar_names_the_ship_and_counts_the_used_places()
    {
        var window = AddWindow(BuildCargo(new BagSlot(0, BuildItem(SilkId, 3)), new BagSlot(2, BuildItem(CannonId))));

        AssertThat(window.CargoTitle.Text).IsEqual("Cargo · Probe6");
        AssertThat(window.CargoCount.Text).IsEqual("2 / 6");
        AssertThat(ShownCells(window.CargoGrid)[0].Count.Text).IsEqual("3");
    }

    [TestCase]
    public void A_sale_item_above_the_permit_level_and_a_cargo_item_the_npc_does_not_buy_are_dim()
    {
        var window = AddWindow(BuildCargo(new BagSlot(0, BuildItem(SilkId, 3)), new BagSlot(1, BuildItem(CannonId))));

        AssertThat(ShownCells(window.ItemGrid)[0].Modulate).IsEqual(Colors.White);
        AssertThat(ShownCells(window.ItemGrid)[1].Modulate).IsNotEqual(Colors.White);
        AssertThat(ShownCells(window.CargoGrid)[0].Modulate).IsEqual(Colors.White);
        AssertThat(ShownCells(window.CargoGrid)[1].Modulate).IsNotEqual(Colors.White);
    }

    [TestCase]
    public void A_right_click_on_a_sale_item_buys_one_and_on_a_cargo_item_asks_to_sell_it()
    {
        var window = AddWindow(BuildCargo(new BagSlot(0, BuildItem(SilkId, 3))));
        var quickBuys = new List<int>();
        var sales = new List<int>();

        window.ItemQuickBuyRequested += index => quickBuys.Add(index);
        window.CargoItemSaleRequested += (slot, _) => sales.Add(slot);

        Click(ShownCells(window.ItemGrid)[0], MouseButton.Right);
        Click(ShownCells(window.ItemGrid)[5], MouseButton.Right);
        Click(ShownCells(window.CargoGrid)[0], MouseButton.Right);
        Click(ShownCells(window.CargoGrid)[1], MouseButton.Right);

        AssertThat(quickBuys).ContainsExactly(0);
        AssertThat(sales).ContainsExactly(0);
    }

    [TestCase]
    public async Task A_sale_item_dropped_on_a_cargo_slot_asks_to_buy_into_that_slot()
    {
        var window = AddWindow(BuildCargo());
        var drops = new List<Drop>();

        window.ItemDropped += (index, cargoSlot, _) => drops.Add(new Drop(index, cargoSlot));

        await Settle();
        await ForceDrag(window, new DragPayload { Source = DragSource.SeaTrade, Slot = 1, ItemId = SpiceId },
            Center(ShownCells(window.CargoGrid)[4]));

        AssertThat(drops).ContainsExactly(new Drop(1, 4));
    }

    [TestCase]
    public async Task A_cargo_item_dropped_on_the_sale_grid_asks_to_sell_it()
    {
        var window = AddWindow(BuildCargo(new BagSlot(3, BuildItem(SilkId, 3))));
        var sales = new List<int>();

        window.CargoItemSaleRequested += (slot, _) => sales.Add(slot);

        await Settle();
        await ForceDrag(window, new DragPayload { Source = DragSource.SeaTradeCargo, Slot = 3, ItemId = SilkId },
            Center(ShownCells(window.ItemGrid)[9]));

        AssertThat(sales).ContainsExactly(3);
    }

    private static SeaTradeSession OpenTrade()
    {
        var trade = new SeaTradeSession();

        trade.Open(new SeaTradeOpenedEvent(NpcId, ShipId, new SeaTradeItems(
                [new SeaTradeItem(SilkId, 30, 100, 0), new SeaTradeItem(SpiceId, 5, 250, 2)],
                [new SeaTradeItem(SilkId, 0, 120, 0)])),
            "Trader - Chiroro", "Probe6");

        return trade;
    }

    private static ShipCargo BuildCargo(params BagSlot[] slots)
    {
        var cargo = new ShipCargo(ShipId);

        cargo.Change(new BagSync(6, slots));

        return cargo;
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

    private static SeaTradeWindow AddWindow(ShipCargo cargo)
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<SeaTradeWindow>();
        var localizer = new Localizer("en");

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(Items,
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), new CharacterTable([])),
            null!, localizer);
        localizer.BindTree(window);
        window.Show();
        window.ShowTrade(OpenTrade(), cargo, null);

        return AutoFree(window)!;
    }

    private record Drop(int Index, int CargoSlot);
}
