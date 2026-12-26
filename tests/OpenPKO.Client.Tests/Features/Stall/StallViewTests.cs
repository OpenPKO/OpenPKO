using System.Collections.Generic;
using NUnit.Framework;
using OpenPKO.Client.Features.Stall;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.Messages.Stall.Data;
using OpenPKO.Client.Messages.Stall.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Tests.Features.Stall;

public class StallViewTests
{
    private const uint SellerId = 0x16;

    private const uint OtherSellerId = 0x18;

    private static readonly IReadOnlyDictionary<CharacterStat, float> NoStats = new Dictionary<CharacterStat, float>();

    private static readonly StallItem Apples = new(0, 5, 120, Item(1847, 5));

    private static readonly StallItem Sword = new(4, 1, 4500, Item(1, 1));

    private StallView _view;

    [SetUp]
    public void CreateView()
    {
        _view = new StallView();
    }

    [Test]
    public void Open_shows_eighteen_slots_with_each_item_at_its_grid()
    {
        _view.Open(new StallShownEvent(SellerId, "Fresh fruit", [Apples, Sword]));

        Assert.That(_view.IsOpen, Is.True);
        Assert.That(_view.SellerId, Is.EqualTo(SellerId));
        Assert.That(_view.Name, Is.EqualTo("Fresh fruit"));
        Assert.That(_view.Items, Has.Count.EqualTo(18));
        Assert.That(_view.Items[0], Is.EqualTo(Apples));
        Assert.That(_view.Items[4], Is.EqualTo(Sword));
        Assert.That(_view.Items[1], Is.Null);
    }

    [Test]
    public void A_second_stall_replaces_the_items_of_the_first()
    {
        _view.Open(new StallShownEvent(SellerId, "Fresh fruit", [Apples, Sword]));

        _view.Open(new StallShownEvent(OtherSellerId, "Blades", [Sword]));

        Assert.That(_view.SellerId, Is.EqualTo(OtherSellerId));
        Assert.That(_view.Items[0], Is.Null);
    }

    [Test]
    public void A_sale_of_the_open_stall_lowers_the_count_or_empties_the_slot()
    {
        _view.Open(new StallShownEvent(SellerId, "Fresh fruit", [Apples, Sword]));

        Assert.That(_view.Sell(new StallItemSoldEvent(SellerId, 0, 2)), Is.True);
        Assert.That(_view.Sell(new StallItemSoldEvent(SellerId, 4, 1)), Is.True);

        Assert.That(_view.Items[0]!.Count, Is.EqualTo(3));
        Assert.That(_view.Items[4], Is.Null);
    }

    [Test]
    public void A_sale_of_another_stall_changes_nothing()
    {
        _view.Open(new StallShownEvent(SellerId, "Fresh fruit", [Apples]));

        Assert.That(_view.Sell(new StallItemSoldEvent(OtherSellerId, 0, 2)), Is.False);
        Assert.That(_view.Items[0], Is.EqualTo(Apples));
    }

    [Test]
    public void Close_for_the_seller_of_the_open_stall_closes_the_view()
    {
        _view.Open(new StallShownEvent(SellerId, "Fresh fruit", [Apples]));

        Assert.That(_view.CloseFor(OtherSellerId), Is.False);
        Assert.That(_view.IsOpen, Is.True);
        Assert.That(_view.CloseFor(SellerId), Is.True);
        Assert.That(_view.IsOpen, Is.False);
    }

    [Test]
    public void Buy_sends_the_seller_the_slot_the_count_and_the_target_bag_slot()
    {
        _view.Open(new StallShownEvent(SellerId, "Fresh fruit", [Apples]));

        var step = _view.Buy(0, 2, 7);

        Assert.That(step.Failure, Is.Null);
        Assert.That(step.Command, Is.EqualTo(new BuyStallItemCommand(SellerId, 0, 2, 7)));
    }

    [Test]
    public void Buy_of_more_than_the_stall_count_buys_the_stall_count()
    {
        _view.Open(new StallShownEvent(SellerId, "Fresh fruit", [Apples]));

        Assert.That(_view.Buy(0, 40, 7).Command, Is.EqualTo(new BuyStallItemCommand(SellerId, 0, 5, 7)));
    }

    [Test]
    public void Buy_of_a_count_under_one_gives_the_count_message()
    {
        _view.Open(new StallShownEvent(SellerId, "Fresh fruit", [Apples]));

        Assert.That(_view.Buy(0, 0, 7), Is.EqualTo(new StallBuyStep(new LocalizedText("stall.count.too-low"))));
    }

    [Test]
    public void Buy_of_an_empty_slot_gives_the_bought_by_another_player_message()
    {
        _view.Open(new StallShownEvent(SellerId, "Fresh fruit", [Apples]));
        _view.Sell(new StallItemSoldEvent(SellerId, 0, 5));

        Assert.That(_view.Buy(0, 1, 7), Is.EqualTo(new StallBuyStep(new LocalizedText("stall.buy.sold"))));
    }

    private static BagItem Item(int itemId, int count)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0, NoStats);
    }
}
