using System.Collections.Generic;
using NUnit.Framework;
using OpenPKO.Client.Features.Stall;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.Messages.Stall.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.Stall;

public class StallSetupTests
{
    private const int AppleId = 1847;

    private const int SwordId = 1;

    private static readonly ItemEntry Apple = new()
    {
        Id = AppleId, Name = "Apple", MaxStackSize = 99, CanTrade = true,
    };

    private static readonly ItemEntry Sword = new()
    {
        Id = SwordId, Name = "Short Sword", MaxStackSize = 1, CanTrade = true,
    };

    private static readonly ItemEntry Deed = new()
    {
        Id = 3988, Name = "Ship Deed", MaxStackSize = 1, CanTrade = false,
    };

    private static readonly IReadOnlyDictionary<CharacterStat, float> NoStats = new Dictionary<CharacterStat, float>();

    private static readonly NameFilterTable NameFilter = new([new NameFilterEntry { Id = 1, Text = "GM" }]);

    private StallSetup _setup;

    [SetUp]
    public void CreateSetup()
    {
        _setup = new StallSetup();
    }

    [TestCase(1, 6)]
    [TestCase(2, 12)]
    [TestCase(3, 18)]
    public void Begin_has_six_slots_for_each_level_of_set_stall(int level, int slotCount)
    {
        _setup.Begin(level);

        Assert.That(_setup.IsActive, Is.True);
        Assert.That(_setup.Items, Has.Count.EqualTo(slotCount).And.All.Null);
    }

    [Test]
    public void A_tradable_valid_bag_item_can_go_in_a_slot()
    {
        _setup.Begin(1);

        Assert.That(_setup.CanPut(5, 12, Stack(AppleId, 20), Apple), Is.True);
    }

    [Test]
    public void An_item_that_is_not_valid_or_not_tradable_cannot_go_in_a_slot()
    {
        _setup.Begin(1);

        Assert.That(_setup.CanPut(0, 12, Stack(AppleId, 20) with { IsValid = false }, Apple), Is.False);
        Assert.That(_setup.CanPut(0, 3, Stack(3988, 1), Deed), Is.False);
    }

    [Test]
    public void A_bag_item_that_is_in_a_slot_cannot_go_in_a_second_slot()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);

        Assert.That(_setup.CanPut(1, 12, Stack(AppleId, 20), Apple), Is.False);
        Assert.That(_setup.UsedBagSlots, Is.EquivalentTo(new[] { 12 }));
    }

    [Test]
    public void A_slot_outside_the_level_cannot_take_an_item()
    {
        _setup.Begin(1);

        Assert.That(_setup.CanPut(6, 12, Stack(AppleId, 20), Apple), Is.False);
    }

    [Test]
    public void Put_on_a_full_slot_replaces_the_old_item_and_frees_its_bag_slot()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);

        _setup.Put(0, 10, Stack(SwordId, 1), 1, 4500);

        Assert.That(_setup.Items[0], Is.EqualTo(new StallSetupItem(10, Stack(SwordId, 1), 1, 4500)));
        Assert.That(_setup.UsedBagSlots, Is.EquivalentTo(new[] { 10 }));
    }

    [Test]
    public void Take_empties_the_slot_and_frees_the_bag_slot()
    {
        _setup.Begin(1);
        _setup.Put(3, 12, Stack(AppleId, 20), 5, 120);

        Assert.That(_setup.Take(3), Is.True);

        Assert.That(_setup.Items[3], Is.Null);
        Assert.That(_setup.UsedBagSlots, Is.Empty);
    }

    [TestCase(0, 120, "stall.count.too-low")]
    [TestCase(5, 0, "stall.price.too-low")]
    [TestCase(20, 50_000_000, "stall.price.total-too-high")]
    public void A_count_or_price_out_of_the_limits_gives_the_original_message(int count, long price, string key)
    {
        Assert.That(StallSetup.CheckItem(count, price), Is.EqualTo(new LocalizedText(key)));
    }

    [Test]
    public void A_total_just_under_one_billion_is_permitted()
    {
        Assert.That(StallSetup.CheckItem(1, 999_999_999), Is.Null);
    }

    [Test]
    public void Set_up_with_an_empty_name_gives_the_title_message_and_no_command()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);

        var step = _setup.SetUp(string.Empty, NameFilter);

        Assert.That(step.Failure, Is.EqualTo(new LocalizedText("stall.name.empty")));
        Assert.That(step.Command, Is.Null);
    }

    [Test]
    public void Set_up_with_a_name_of_only_spaces_gives_the_title_message()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);

        Assert.That(_setup.SetUp("   ", NameFilter).Failure, Is.EqualTo(new LocalizedText("stall.name.empty")));
    }

    [Test]
    public void Set_up_with_a_name_that_fails_the_name_filter_gives_the_illegal_name_message()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);

        var step = _setup.SetUp("Cheap GM gear", NameFilter);

        Assert.That(step.Failure, Is.EqualTo(new LocalizedText("stall.name.illegal")));
        Assert.That(step.Command, Is.Null);
    }

    [Test]
    public void Set_up_with_no_items_sends_nothing_and_shows_no_message()
    {
        _setup.Begin(1);

        Assert.That(_setup.SetUp("Fresh fruit", NameFilter), Is.EqualTo(StallSetupStep.None));
    }

    [Test]
    public void Set_up_sends_the_name_and_each_filled_slot_with_its_bag_slot_count_and_unit_price()
    {
        _setup.Begin(1);
        _setup.Put(4, 10, Stack(SwordId, 1), 1, 4500);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);

        var step = _setup.SetUp("Fresh fruit", NameFilter);

        Assert.That(step.Failure, Is.Null);
        Assert.That(step.Command!.Name, Is.EqualTo("Fresh fruit"));
        Assert.That(step.Command.Items,
            Is.EqualTo(new[] { new SetUpStallItem(0, 12, 5, 120), new SetUpStallItem(4, 10, 1, 4500) }));
    }

    [Test]
    public void After_the_stall_opens_no_item_can_go_in_or_out()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);

        _setup.Open();

        Assert.That(_setup.IsOpen, Is.True);
        Assert.That(_setup.CanPut(1, 11, Stack(AppleId, 3), Apple), Is.False);
        Assert.That(_setup.Take(0), Is.False);
    }

    [Test]
    public void A_sale_lowers_the_count_and_a_sale_of_all_units_empties_the_slot()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);
        _setup.Put(4, 10, Stack(SwordId, 1), 1, 4500);
        _setup.Open();

        Assert.That(_setup.Sell(0, 2), Is.True);
        Assert.That(_setup.Sell(4, 1), Is.True);

        Assert.That(_setup.Items[0]!.Count, Is.EqualTo(3));
        Assert.That(_setup.Items[4], Is.Null);
    }

    [Test]
    public void A_sale_of_an_empty_slot_changes_nothing()
    {
        _setup.Begin(1);

        Assert.That(_setup.Sell(2, 1), Is.False);
    }

    [Test]
    public void Close_of_an_open_stall_hides_the_setup_and_asks_the_server_to_close_the_stall()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);
        _setup.Open();

        Assert.That(_setup.Close(), Is.EqualTo(new CloseStallCommand()));
        Assert.That(_setup.IsActive, Is.False);
        Assert.That(_setup.UsedBagSlots, Is.Empty);
    }

    [Test]
    public void Close_before_the_stall_opens_only_hides_the_setup()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);

        Assert.That(_setup.Close(), Is.Null);
        Assert.That(_setup.IsActive, Is.False);
        Assert.That(_setup.Items, Is.Empty);
    }

    [Test]
    public void A_bag_change_before_the_stall_opens_removes_each_item_whose_bag_item_changed()
    {
        _setup.Begin(1);
        _setup.Put(0, 1, Stack(AppleId, 20), 5, 120);
        _setup.Put(1, 2, Stack(SwordId, 1), 1, 4500);
        _setup.Put(2, 3, Stack(AppleId, 4), 4, 100);

        var changed = _setup.RemoveChangedItems([null, Stack(AppleId, 20), Stack(AppleId, 1), Stack(AppleId, 3)]);

        Assert.That(changed, Is.True);
        Assert.That(_setup.Items[0], Is.Not.Null);
        Assert.That(_setup.Items[1], Is.Null);
        Assert.That(_setup.Items[2], Is.Null);
    }

    [Test]
    public void Offline_mode_starts_only_while_the_stall_is_open()
    {
        _setup.Begin(1);
        _setup.Put(0, 12, Stack(AppleId, 20), 5, 120);

        Assert.That(_setup.StartOfflineMode(), Is.Null);

        _setup.Open();

        Assert.That(_setup.StartOfflineMode(), Is.EqualTo(new StartOfflineModeCommand()));

        _setup.Close();

        Assert.That(_setup.StartOfflineMode(), Is.Null);
    }

    [Test]
    public void A_bag_change_after_the_stall_opens_keeps_the_items()
    {
        _setup.Begin(1);
        _setup.Put(0, 1, Stack(AppleId, 20), 5, 120);
        _setup.Open();

        Assert.That(_setup.RemoveChangedItems([null, null]), Is.False);
        Assert.That(_setup.Items[0], Is.Not.Null);
    }

    private static BagItem Stack(int itemId, int count)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0, NoStats);
    }
}
