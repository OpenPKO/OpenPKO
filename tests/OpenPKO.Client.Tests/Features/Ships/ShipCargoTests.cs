using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Ships;

public class ShipCargoTests
{
    private const uint ShipId = 40;

    private const uint OtherShipId = 41;

    private const uint PlayerId = 12;

    private const int Capacity = 6;

    private static readonly BagItem Rum = BuildItem(3_100, count: 5);

    private static readonly BagItem Tar = BuildItem(3_200, count: 2);

    private static readonly BagItem Anchor = BuildItem(3_300);

    private static readonly ItemTable Items = new([
        new ItemEntry { Id = Rum.ItemId, Name = "Rum", TypeId = 31, MaxStackSize = 99, CanThrow = true },
        new ItemEntry { Id = Tar.ItemId, Name = "Tar", TypeId = 31, MaxStackSize = 99, CanThrow = true },
        new ItemEntry { Id = Anchor.ItemId, Name = "Anchor", TypeId = 31, CanThrow = false },
    ]);

    private ShipCargo _cargo;

    [SetUp]
    public void LoadCargo()
    {
        _cargo = new ShipCargo(ShipId);
        _cargo.Change(new BagSync(Capacity, [new BagSlot(0, Rum), new BagSlot(1, Tar), new BagSlot(2, Anchor)]));
    }

    [Test]
    public void A_cargo_holds_the_capacity_and_the_items_the_server_synced()
    {
        Assert.That(_cargo.Capacity, Is.EqualTo(Capacity));
        Assert.That(_cargo.ItemAt(0), Is.EqualTo(Rum));
        Assert.That(_cargo.ItemAt(3), Is.Null);
        Assert.That(_cargo.UsedCount, Is.EqualTo(3));
    }

    [Test]
    public void A_later_sync_without_a_capacity_keeps_the_capacity_and_replaces_the_slots_it_names()
    {
        _cargo.Change(new BagSync(null, [new BagSlot(0, null), new BagSlot(4, Tar)]));

        Assert.That(_cargo.Capacity, Is.EqualTo(Capacity));
        Assert.That(_cargo.ItemAt(0), Is.Null);
        Assert.That(_cargo.ItemAt(4), Is.EqualTo(Tar));
        Assert.That(_cargo.UsedCount, Is.EqualTo(3));
    }

    [Test]
    public void A_ship_capacity_fills_in_only_while_the_server_has_sent_no_capacity()
    {
        var unknown = new ShipCargo(ShipId);

        unknown.UseCapacityIfUnknown(32);
        _cargo.UseCapacityIfUnknown(32);

        Assert.That(unknown.Capacity, Is.EqualTo(32));
        Assert.That(_cargo.Capacity, Is.EqualTo(Capacity));
    }

    [Test]
    public void A_slot_beyond_the_maximum_is_dropped()
    {
        _cargo.Change(new BagSync(null, [new BagSlot(ShipCargo.MaxSlotCount, Tar), new BagSlot(-1, Tar)]));

        Assert.That(_cargo.UsedCount, Is.EqualTo(3));
    }

    [Test]
    public void A_move_takes_the_whole_stack_to_a_slot_of_the_cargo_for_the_ship()
    {
        var move = _cargo.MoveItem(0, 4);

        Assert.That(move, Is.Not.Null);
        Assert.That(move!.WorldId, Is.EqualTo(ShipId));
        Assert.That(move.SourceSlot, Is.Zero);
        Assert.That(move.Count, Is.EqualTo(5));
        Assert.That(move.DestinationSlot, Is.EqualTo(4));
    }

    [TestCase(3, 4)]
    [TestCase(0, 0)]
    [TestCase(0, Capacity)]
    [TestCase(-1, 2)]
    public void A_move_from_an_empty_slot_onto_itself_or_outside_the_capacity_is_refused(int source, int destination)
    {
        Assert.That(_cargo.CanMoveItem(source, destination), Is.False);
        Assert.That(_cargo.MoveItem(source, destination), Is.Null);
    }

    [Test]
    public void A_split_moves_part_of_a_stack_onto_an_empty_slot_or_the_same_item()
    {
        _cargo.Change(new BagSync(null, [new BagSlot(5, Rum)]));

        var onEmpty = _cargo.SplitItem(0, 2, 4);
        var onSame = _cargo.SplitItem(0, 2, 5);

        Assert.That(onEmpty!.Count, Is.EqualTo(2));
        Assert.That(onEmpty.DestinationSlot, Is.EqualTo(4));
        Assert.That(onSame!.Count, Is.EqualTo(2));
        Assert.That(onSame.DestinationSlot, Is.EqualTo(5));
    }

    [Test]
    public void A_split_is_refused_onto_another_item_for_the_whole_stack_and_for_a_single_item()
    {
        Assert.That(_cargo.SplitItem(0, 2, 1), Is.Null);
        Assert.That(_cargo.SplitItem(0, 5, 4), Is.Null);
        Assert.That(_cargo.SplitItem(2, 1, 4), Is.Null);
    }

    [Test]
    public void A_throw_takes_the_count_to_the_drop_position_for_the_ship()
    {
        var dropPosition = new Vector2(2300f, 2900f);

        var thrown = _cargo.ThrowItem(0, 3, dropPosition, Items);

        Assert.That(thrown, Is.Not.Null);
        Assert.That(thrown!.WorldId, Is.EqualTo(ShipId));
        Assert.That(thrown.BagSlot, Is.Zero);
        Assert.That(thrown.Count, Is.EqualTo(3));
        Assert.That(thrown.DropPosition, Is.EqualTo(dropPosition));
    }

    [Test]
    public void A_throw_is_refused_for_an_item_that_cannot_be_thrown_and_for_a_count_above_the_stack()
    {
        Assert.That(_cargo.CanThrowItem(2, Items), Is.False);
        Assert.That(_cargo.ThrowItem(0, 6, Vector2.Zero, Items), Is.Null);
        Assert.That(_cargo.ThrowItem(0, 0, Vector2.Zero, Items), Is.Null);
    }

    [Test]
    public void The_registry_loads_the_cargo_of_each_ship_the_map_entry_carried()
    {
        var registry = new ShipCargoRegistry();

        registry.Load(BuildMapEntered(new Dictionary<uint, BagSync>
        {
            [ShipId] = new BagSync(Capacity, [new BagSlot(0, Rum)]),
            [OtherShipId] = new BagSync(Capacity, []),
        }));

        Assert.That(registry.FindOrAdd(ShipId).UsedCount, Is.EqualTo(1));
        Assert.That(registry.FindOrAdd(OtherShipId).UsedCount, Is.Zero);
    }

    [Test]
    public void The_registry_drops_the_cargo_of_the_last_map_entry()
    {
        var registry = new ShipCargoRegistry();

        registry.Load(BuildMapEntered(
            new Dictionary<uint, BagSync> { [ShipId] = new BagSync(Capacity, [new BagSlot(0, Rum)]) }));
        registry.Load(BuildMapEntered(new Dictionary<uint, BagSync>()));

        Assert.That(registry.FindOrAdd(ShipId).UsedCount, Is.Zero);
    }

    [Test]
    public void The_registry_applies_a_bag_change_to_the_cargo_of_the_ship_it_names()
    {
        var registry = new ShipCargoRegistry();

        registry.Load(BuildMapEntered(new Dictionary<uint, BagSync> { [ShipId] = new BagSync(Capacity, []) }));

        var changed = registry.Change(new BagChangedEvent(ShipId, new BagSync(null, [new BagSlot(1, Tar)])));

        Assert.That(changed.ShipId, Is.EqualTo(ShipId));
        Assert.That(changed.ItemAt(1), Is.EqualTo(Tar));
        Assert.That(registry.FindOrAdd(ShipId), Is.SameAs(changed));
    }

    private static MapEnteredEvent BuildMapEntered(IReadOnlyDictionary<uint, BagSync> shipCargo)
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1", Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId, "T1");

        return new MapEnteredEvent("garner", EnterType.Carry, player, new BagSync(null, []), false, [], [],
            PlayerId, shipCargo);
    }

    private static BagItem BuildItem(int itemId, int count = 1)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }
}
