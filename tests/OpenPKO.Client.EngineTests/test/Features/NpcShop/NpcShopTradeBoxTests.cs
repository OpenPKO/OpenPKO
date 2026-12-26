using System.Collections.Generic;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.NpcShop;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.NpcShop;

[TestSuite]
[RequireGodotRuntime]
public class NpcShopTradeBoxTests
{
    private const string BoxPath = "res://Features/NpcShop/NpcShopTradeBox.tscn";

    private static readonly ItemEntry Apple = new() { Id = 3_000, Name = "Apple", MaxStackSize = 99, Price = 10 };

    private static readonly ItemEntry Cutlass =
        new() { Id = 289, Name = "Sturdy Cutlass", MaxStackSize = 1, Price = 2_480 };

    private static readonly Rect2 Cell = new(100, 100, 44, 44);

    [TestCase]
    public void A_buy_starts_at_the_largest_count_and_shows_the_price_per_item_and_the_total()
    {
        var box = AddBox();

        box.OpenBuy(new PreparedBuy(Apple, 2, 7, Apple.Price, 99), 1, 12_345, Cell);

        AssertThat(box.IsOpen).IsTrue();
        AssertThat(box.CountEdit.Text).IsEqual("99");
        AssertThat(box.PricePerItemAmount.Text).IsEqual("10");
        AssertThat(box.TotalAmount.Text).IsEqual("990");
        AssertThat(box.VerbLabel.Text).IsEqual("Buy");
        AssertThat(box.LessButton.Disabled).IsFalse();
        AssertThat(box.MoreButton.Disabled).IsTrue();
    }

    [TestCase]
    public void The_keys_change_the_count_by_1_and_by_10_and_set_1_and_the_top_count()
    {
        var box = AddBox();

        box.OpenBuy(new PreparedBuy(Apple, 2, 7, Apple.Price, 99), 1, 12_345, Cell);

        Press(box, Key.Home);
        AssertThat(CountOf(box)).IsEqual(1);
        Press(box, Key.Up);
        AssertThat(CountOf(box)).IsEqual(2);
        Press(box, Key.Pageup);
        AssertThat(CountOf(box)).IsEqual(12);
        Press(box, Key.Down);
        AssertThat(CountOf(box)).IsEqual(11);
        Press(box, Key.End);
        AssertThat(CountOf(box)).IsEqual(99);
        AssertThat(box.MoreButton.Disabled).IsTrue();
        Press(box, Key.Pagedown);
        AssertThat(CountOf(box)).IsEqual(89);
        Press(box, Key.Home);
        AssertThat(CountOf(box)).IsEqual(1);
    }

    [TestCase]
    public void A_typed_count_above_the_top_count_becomes_the_top_count()
    {
        var box = AddBox();

        box.OpenBuy(new PreparedBuy(Apple, 2, 7, Apple.Price, 40), 1, 12_345, Cell);
        box.CountEdit.Text = "500";
        box.CountEdit.EmitSignal(LineEdit.SignalName.TextChanged, "500");

        AssertThat(CountOf(box)).IsEqual(40);
        AssertThat(box.CountEdit.Text).IsEqual("40");
        AssertThat(box.TotalAmount.Text).IsEqual("400");
    }

    [TestCase]
    public void Enter_buys_the_count_into_the_bag_slot_of_the_plan()
    {
        var box = AddBox();
        var buys = new List<Buy>();

        box.BuyConfirmed += (shopItemIndex, bagSlot, count) => buys.Add(new Buy(shopItemIndex, bagSlot, count));
        box.OpenBuy(new PreparedBuy(Apple, 2, 7, Apple.Price, 99), 1, 12_345, Cell);
        Press(box, Key.Home);
        Press(box, Key.Up);
        box.CountEdit.EmitSignal(LineEdit.SignalName.TextSubmitted, box.CountEdit.Text);

        AssertThat(buys).ContainsExactly(new Buy(2, 7, 2));
        AssertThat(box.IsOpen).IsFalse();
    }

    [TestCase]
    public void Less_gold_than_the_total_shows_the_shortfall_and_disables_buy()
    {
        var box = AddBox();

        box.OpenBuy(new PreparedBuy(Apple, 2, 7, Apple.Price, 99), 1, 12_345, Cell);
        Press(box, Key.End);
        box.SetGold(500);

        AssertThat(box.Shortfall.Visible).IsTrue();
        AssertThat(box.ConfirmButton.Disabled).IsTrue();
        AssertThat(box.TotalAmount.ThemeTypeVariation).IsEqual(NpcShopTradeBoxStyle.ShortTotal);
    }

    [TestCase]
    public void An_item_that_does_not_stack_has_no_count()
    {
        var box = AddBox();

        box.OpenBuy(new PreparedBuy(Cutlass, 0, 3, Cutlass.Price, 1), 3, 12_345, Cell);

        AssertThat(box.CountFrame.Visible).IsFalse();
        AssertThat(box.PriceLabel.Visible).IsTrue();
        AssertThat(box.PriceLabel.Text).IsEqual("Price");
        AssertThat(box.TotalAmount.Text).IsEqual("2,480");
        AssertThat(box.NameLabel.ThemeTypeVariation).IsEqual(NpcShopTradeBoxStyle.GreenName);
    }

    [TestCase]
    public void A_sale_starts_at_the_full_stack_and_sells_the_count()
    {
        var box = AddBox();
        var sales = new List<Sale>();

        box.SaleConfirmed += (bagSlot, count) => sales.Add(new Sale(bagSlot, count));
        box.OpenSale(new PreparedSale(Apple, 4, 5, 16), 1, Cell);

        AssertThat(CountOf(box)).IsEqual(16);
        AssertThat(box.MoreButton.Disabled).IsTrue();
        AssertThat(box.TotalAmount.Text).IsEqual("80");
        AssertThat(box.VerbLabel.Text).IsEqual("Sell");

        Press(box, Key.Down);
        box.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(sales).ContainsExactly(new Sale(4, 15));
    }

    [TestCase]
    public void An_npc_shop_buy_and_sale_show_no_detail_line()
    {
        var box = AddBox();

        box.OpenBuy(new PreparedBuy(Apple, 2, 7, Apple.Price, 99), 1, 12_345, Cell);

        AssertThat(box.DetailRow.Visible).IsFalse();

        box.OpenSale(new PreparedSale(Apple, 4, 5, 16), 1, Cell);

        AssertThat(box.DetailRow.Visible).IsFalse();
    }

    [TestCase]
    public void A_sea_trade_buy_shows_the_stock_and_takes_a_new_stock_and_price()
    {
        var box = AddBox();

        box.OpenBuy(new PreparedBuy(Apple, 2, 7, 12, 30, 30), 1, 12_345, Cell);

        AssertThat(box.DetailRow.Visible).IsTrue();
        AssertThat(box.DetailLabel.Text).IsEqual("Stock");
        AssertThat(box.DetailAmount.Text).IsEqual("30");

        box.UpdateTrade(new PreparedBuy(Apple, 2, 7, 15, 8, 8), 12_345);

        AssertThat(CountOf(box)).IsEqual(8);
        AssertThat(box.DetailAmount.Text).IsEqual("8");
        AssertThat(box.PricePerItemAmount.Text).IsEqual("15");
        AssertThat(box.TotalAmount.Text).IsEqual("120");
    }

    [TestCase]
    public void A_sea_trade_sale_shows_the_sale_tax_of_the_count()
    {
        var box = AddBox();

        box.OpenSale(new PreparedSale(Apple, 4, 63, 12, 27), 1, Cell);

        AssertThat(box.DetailLabel.Text).IsEqual("Sale tax");
        AssertThat(box.DetailAmount.Text).IsEqual("324");
        AssertThat(box.TotalAmount.Text).IsEqual("756");

        Press(box, Key.Home);

        AssertThat(box.DetailAmount.Text).IsEqual("27");
    }

    [TestCase]
    public void The_box_opens_8_px_at_the_right_of_the_cell_and_level_with_it()
    {
        var box = AddBox();

        box.OpenBuy(new PreparedBuy(Apple, 2, 7, Apple.Price, 99), 1, 12_345, Cell);

        AssertThat(box.GlobalPosition).IsEqual(new Vector2(152, 100));
    }

    [TestCase]
    public void The_box_opens_at_the_left_of_the_cell_when_the_right_has_no_room()
    {
        var box = AddBox();
        var viewport = box.GetViewportRect().Size;
        var cell = new Rect2(viewport.X - 50, 100, 44, 44);

        box.OpenBuy(new PreparedBuy(Apple, 2, 7, Apple.Price, 99), 1, 12_345, cell);

        AssertThat(box.GlobalPosition.X).IsEqual(cell.Position.X - 8 - box.Size.X);
    }

    private static int CountOf(NpcShopTradeBox box)
    {
        return int.Parse(box.CountEdit.Text, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static void Press(NpcShopTradeBox box, Key key)
    {
        box.CountEdit.EmitSignal(Control.SignalName.GuiInput, new InputEventKey { Keycode = key, Pressed = true });
    }

    private static NpcShopTradeBox AddBox()
    {
        var box = GD.Load<PackedScene>(BoxPath).Instantiate<NpcShopTradeBox>();
        var localizer = new Localizer("en");

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(box);
        box.Setup(localizer);
        localizer.BindTree(box);

        return AutoFree(box)!;
    }

    private record Buy(int ShopItemIndex, int BagSlot, int Count);

    private record Sale(int BagSlot, int Count);
}
