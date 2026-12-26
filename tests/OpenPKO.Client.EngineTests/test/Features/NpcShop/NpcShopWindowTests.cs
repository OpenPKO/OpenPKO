using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.NpcShop;
using OpenPKO.Client.Messages.NpcShop.Data;
using OpenPKO.Client.Messages.NpcShop.Events;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.NpcShop;

[TestSuite]
[RequireGodotRuntime]
public class NpcShopWindowTests
{
    private const string WindowPath = "res://Features/NpcShop/NpcShopWindow.tscn";

    private const uint NpcId = 42;

    private const int CutlassId = 289;

    private const int AppleId = 3_000;

    private const int SettleFrames = 4;

    private static readonly Vector2 WindowPosition = new(300, 80);

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = CutlassId, Name = "Sturdy Cutlass", TypeId = 1, MaxStackSize = 1, Price = 2_480 },
        new ItemEntry { Id = AppleId, Name = "Apple", TypeId = 31, MaxStackSize = 99, Price = 10 },
    ]);

    [TestCase]
    public void Each_page_with_shop_items_has_a_tab_and_the_first_page_shows()
    {
        var window = AddWindow(OpenShop([CutlassId], [], [AppleId]));

        AssertThat(window.TabRow.Visible).IsTrue();
        AssertThat(ShownTabs(window).Select(tab => tab.Text)).ContainsExactly("Weapons", "Other");
        AssertThat(ShownTabs(window)[0].ButtonPressed).IsTrue();
        AssertThat(window.Title).IsEqual("Marcus");
    }

    [TestCase]
    public void A_shop_with_one_page_has_no_tab_row()
    {
        var window = AddWindow(OpenShop([], [], [AppleId]));

        AssertThat(window.TabRow.Visible).IsFalse();
    }

    [TestCase]
    public void A_page_shows_40_slots_and_the_shop_items_fill_the_first_ones()
    {
        var window = AddWindow(OpenShop([CutlassId, CutlassId], [], []));

        AssertThat(ShownCells(window).Count).IsEqual(40);
        AssertThat(ShownCells(window)[1].SlotIcon.Visible).IsFalse();
        AssertThat(ShownCells(window)[2].SlotIcon.Visible).IsTrue();
    }

    [TestCase]
    public void A_page_with_more_than_40_shop_items_adds_rows_of_4()
    {
        var window = AddWindow(OpenShop(Enumerable.Repeat<int?>(CutlassId, 45).ToArray(), [], []));

        AssertThat(ShownCells(window).Count).IsEqual(48);
    }

    [TestCase]
    public void A_shop_item_cell_shows_no_count_because_the_shop_sells_one_item_per_cell()
    {
        var window = AddWindow(OpenShop([], [], [AppleId]));

        AssertThat(ShownCells(window)[0].Count.Text).IsEqual(string.Empty);
    }

    [TestCase]
    public void A_click_on_a_shop_item_asks_to_buy_it_and_a_right_click_buys_one()
    {
        var window = AddWindow(OpenShop([], [], [AppleId]));
        var clicked = new List<int>();
        var quickBuys = new List<int>();

        window.ShopItemClicked += (index, _) => clicked.Add(index);
        window.ShopItemQuickBuyRequested += index => quickBuys.Add(index);

        Click(ShownCells(window)[0], MouseButton.Left);
        Click(ShownCells(window)[0], MouseButton.Right);
        Click(ShownCells(window)[1], MouseButton.Left);

        AssertThat(clicked).ContainsExactly(0);
        AssertThat(quickBuys).ContainsExactly(0);
    }

    [TestCase]
    public async Task A_bag_item_dropped_on_a_shop_cell_asks_to_sell_it_next_to_that_cell()
    {
        var window = AddWindow(OpenShop([], [], [AppleId]));
        var drops = new List<int>();
        var anchors = new List<Rect2>();

        window.BagItemDropped += (bagSlot, anchor) =>
        {
            drops.Add(bagSlot);
            anchors.Add(anchor);
        };
        await Settle();

        await ForceDrag(window, new DragPayload { Source = DragSource.Bag, Slot = 4 }, Center(ShownCells(window)[5]));

        AssertThat(drops).ContainsExactly(4);
        AssertThat(anchors.Single()).IsEqual(ShownCells(window)[5].GetGlobalRect());
    }

    [TestCase]
    public async Task The_window_shows_its_drop_ring_while_a_bag_item_is_over_it()
    {
        var window = AddWindow(OpenShop([], [], [AppleId]));

        await Settle();

        var viewport = window.GetViewport();

        await MoveMouse(viewport, OutsidePoint(), OutsidePoint(), 0);
        window.ForceDrag(new DragPayload { Source = DragSource.Bag, Slot = 0 }, new Control());
        await MoveMouse(viewport, OutsidePoint(), OutsidePoint(), MouseButtonMask.Left);

        AssertThat(window.DropRing.Visible).IsFalse();

        await MoveMouse(viewport, OutsidePoint(), Center(ShownCells(window)[3]), MouseButtonMask.Left);

        AssertThat(window.DropRing.Visible).IsTrue();

        viewport.GuiCancelDrag();
        await Settle();

        AssertThat(window.DropRing.Visible).IsFalse();
    }

    private static NpcShopSession OpenShop(int?[] weapons, int?[] armor, int?[] other)
    {
        var shop = new NpcShopSession();

        shop.Open(new NpcShopOpenedEvent(NpcId, [
            new NpcShopPage(NpcShopPageKind.Weapons, weapons),
            new NpcShopPage(NpcShopPageKind.Armor, armor),
            new NpcShopPage(NpcShopPageKind.Other, other),
        ]), "Trader - Marcus");

        return shop;
    }

    private static List<Button> ShownTabs(NpcShopWindow window)
    {
        return window.Tabs.GetChildren().OfType<Button>().Where(tab => tab.Visible).ToList();
    }

    private static List<ItemCell> ShownCells(NpcShopWindow window)
    {
        return window.ShopItemGrid.GetChildren().OfType<ItemCell>().Where(cell => cell.Visible).ToList();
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
    }

    private static async Task MoveMouse(Viewport viewport, Vector2 from, Vector2 to, MouseButtonMask mask)
    {
        viewport.PushInput(new InputEventMouseMotion
        {
            Position = to, GlobalPosition = to, Relative = to - from, ButtonMask = mask,
        }, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static NpcShopWindow AddWindow(NpcShopSession shop)
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<NpcShopWindow>();
        var localizer = new Localizer("en");

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Position = WindowPosition;
        window.Setup(Items,
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), new CharacterTable([])),
            null!, localizer);
        localizer.BindTree(window);
        window.ShowShop(shop);
        window.Show();

        return AutoFree(window)!;
    }
}
