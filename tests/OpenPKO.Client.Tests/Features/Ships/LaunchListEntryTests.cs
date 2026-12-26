using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Tests.Features.Ships;

public class LaunchListEntryTests
{
    [Test]
    public void Each_row_takes_the_own_ship_with_its_name_and_keeps_the_state_of_its_tag()
    {
        var swordfish = CreateShip(1, "Swordfish");
        var gull = CreateShip(2, "Gull");

        var entries = LaunchListEntry.Match(
            [new DockShip("Gull", DockShipState.Damaged), new DockShip("Swordfish", DockShipState.Ready)],
            [swordfish, gull]);

        Assert.That(entries, Is.EqualTo(new[]
        {
            new LaunchListEntry("Gull", DockShipState.Damaged, gull),
            new LaunchListEntry("Swordfish", DockShipState.Ready, swordfish)
        }));
    }

    [Test]
    public void Rows_with_the_same_name_take_the_own_ships_with_that_name_in_their_order()
    {
        var first = CreateShip(1, "Swordfish");
        var second = CreateShip(2, "Swordfish");

        var entries = LaunchListEntry.Match(
            [new DockShip("Swordfish", DockShipState.Ready), new DockShip("Swordfish", DockShipState.Sunk)],
            [first, second]);

        Assert.That(entries.Select(entry => entry.OwnShip), Is.EqualTo(new[] { first, second }));
    }

    [Test]
    public void A_row_with_no_own_ship_of_its_name_has_no_own_ship()
    {
        var entries = LaunchListEntry.Match([new DockShip("Swordfish", DockShipState.Ready)], []);

        Assert.That(entries.Single().OwnShip, Is.Null);
    }

    [TestCase(DockShipState.Ready, true)]
    [TestCase(DockShipState.Damaged, true)]
    [TestCase(DockShipState.LowFuel, true)]
    [TestCase(DockShipState.Sunk, false)]
    [TestCase(null, true)]
    public void Only_a_sunk_ship_cannot_launch(DockShipState? state, bool canLaunch)
    {
        Assert.That(new LaunchListEntry("Swordfish", state, null).CanSelect(DockListType.Launch),
            Is.EqualTo(canLaunch));
    }

    [TestCase(DockShipState.Sunk, DockListType.Salvage, true)]
    [TestCase(DockShipState.Sunk, DockListType.Repair, false)]
    [TestCase(DockShipState.Damaged, DockListType.Repair, true)]
    [TestCase(DockShipState.LowFuel, DockListType.Supply, true)]
    public void A_sunk_ship_can_be_selected_to_salvage_only(DockShipState state, DockListType listType, bool canSelect)
    {
        Assert.That(new LaunchListEntry("Swordfish", state, null).CanSelect(listType), Is.EqualTo(canSelect));
    }

    private static CharacterState CreateShip(uint worldId, string name)
    {
        return new CharacterState(worldId, CharacterControlType.Player, 310, name, Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 0, 0f, null, new ShipLook(1, 2, 3), 12,
            "Owner");
    }
}
