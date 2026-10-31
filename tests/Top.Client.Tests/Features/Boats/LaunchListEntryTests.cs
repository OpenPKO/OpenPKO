using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Top.Client.Features.Boats;
using Top.Client.Messages.Boats.Data;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Tests.Features.Boats;

public class LaunchListEntryTests
{
    [Test]
    public void Each_row_takes_the_own_boat_with_its_name_and_keeps_the_state_of_its_tag()
    {
        var swordfish = CreateBoat(1, "Swordfish");
        var gull = CreateBoat(2, "Gull");

        var entries = LaunchListEntry.Match(
            [new DockBoat("Gull", DockBoatState.Damaged), new DockBoat("Swordfish", DockBoatState.Ready)],
            [swordfish, gull]);

        Assert.That(entries, Is.EqualTo(new[]
        {
            new LaunchListEntry("Gull", DockBoatState.Damaged, gull),
            new LaunchListEntry("Swordfish", DockBoatState.Ready, swordfish)
        }));
    }

    [Test]
    public void Rows_with_the_same_name_take_the_own_boats_with_that_name_in_their_order()
    {
        var first = CreateBoat(1, "Swordfish");
        var second = CreateBoat(2, "Swordfish");

        var entries = LaunchListEntry.Match(
            [new DockBoat("Swordfish", DockBoatState.Ready), new DockBoat("Swordfish", DockBoatState.Sunk)],
            [first, second]);

        Assert.That(entries.Select(entry => entry.OwnBoat), Is.EqualTo(new[] { first, second }));
    }

    [Test]
    public void A_row_with_no_own_boat_of_its_name_has_no_own_boat()
    {
        var entries = LaunchListEntry.Match([new DockBoat("Swordfish", DockBoatState.Ready)], []);

        Assert.That(entries.Single().OwnBoat, Is.Null);
    }

    [TestCase(DockBoatState.Ready, true)]
    [TestCase(DockBoatState.Damaged, true)]
    [TestCase(DockBoatState.LowFuel, true)]
    [TestCase(DockBoatState.Sunk, false)]
    [TestCase(null, true)]
    public void Only_a_sunk_boat_cannot_launch(DockBoatState? state, bool canLaunch)
    {
        Assert.That(new LaunchListEntry("Swordfish", state, null).CanSelect(DockListType.Launch),
            Is.EqualTo(canLaunch));
    }

    [TestCase(DockBoatState.Sunk, DockListType.Salvage, true)]
    [TestCase(DockBoatState.Sunk, DockListType.Repair, false)]
    [TestCase(DockBoatState.Damaged, DockListType.Repair, true)]
    [TestCase(DockBoatState.LowFuel, DockListType.Supply, true)]
    public void A_sunk_boat_can_be_selected_to_salvage_only(DockBoatState state, DockListType listType, bool canSelect)
    {
        Assert.That(new LaunchListEntry("Swordfish", state, null).CanSelect(listType), Is.EqualTo(canSelect));
    }

    private static CharacterState CreateBoat(uint worldId, string name)
    {
        return new CharacterState(worldId, CharacterControlType.Player, 310, name, Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 0, 0f, null, new ShipLook(1, 2, 3), 12,
            "Owner");
    }
}
