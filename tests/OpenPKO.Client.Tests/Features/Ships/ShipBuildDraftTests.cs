using NUnit.Framework;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Contracts.Tables.Ships;

namespace OpenPKO.Client.Tests.Features.Ships;

public class ShipBuildDraftTests
{
    private const int ShipId = 16;

    private const string ShipName = "Eagle";

    [Test]
    public void A_build_finds_its_ship_by_the_ship_type_name_that_the_server_sends()
    {
        var draft = ShipBuildDraft.Start(CreateBuild(), new ShipTable([CreateShip(), CreateOtherShip()]));

        Assert.That(draft.Ship?.Id, Is.EqualTo(ShipId));
    }

    [Test]
    public void A_build_of_a_ship_that_is_not_in_the_table_has_no_ship_and_no_look()
    {
        var draft = ShipBuildDraft.Start(CreateBuild(), new ShipTable([CreateOtherShip()]));

        Assert.That(draft.Ship, Is.Null);
        Assert.That(draft.Look, Is.Null);
    }

    [Test]
    public void The_look_shows_the_bow_and_the_engine_at_the_indexes_of_the_build()
    {
        var draft = new ShipBuildDraft(CreateBuild(bowIndex: 2), CreateShip());

        var look = draft.Look!;

        Assert.That(look.ShipId, Is.EqualTo(ShipId));
        Assert.That(look.BowId, Is.EqualTo(141));
        Assert.That(look.EngineId, Is.EqualTo(156));
    }

    [Test]
    public void A_part_with_one_option_and_the_hull_cannot_change()
    {
        var draft = new ShipBuildDraft(CreateBuild(), CreateShip());

        Assert.That(draft.CanChange(ShipBuildSlot.Hull), Is.False);
        Assert.That(draft.CanChange(ShipBuildSlot.Engine), Is.False);
        Assert.That(draft.CanChange(ShipBuildSlot.Bow), Is.True);
        Assert.That(draft.CanChange(ShipBuildSlot.Cannon), Is.True);
        Assert.That(draft.CanChange(ShipBuildSlot.Component), Is.True);
    }

    [Test]
    public void A_build_of_an_unknown_ship_can_change_every_part_that_the_server_sends()
    {
        var draft = new ShipBuildDraft(CreateBuild() with { Bow = null, Engine = null }, null);

        Assert.That(draft.CanChange(ShipBuildSlot.Hull), Is.False);
        Assert.That(draft.CanChange(ShipBuildSlot.Bow), Is.False);
        Assert.That(draft.CanChange(ShipBuildSlot.Engine), Is.False);
        Assert.That(draft.CanChange(ShipBuildSlot.Cannon), Is.True);
        Assert.That(draft.CanChange(ShipBuildSlot.Component), Is.True);
    }

    [Test]
    public void A_step_asks_for_the_next_or_the_previous_index_of_one_part_and_keeps_the_others()
    {
        var draft = new ShipBuildDraft(CreateBuild(bowIndex: 1), CreateShip());

        var next = draft.CreateStepCommand(ShipBuildSlot.Cannon, 1);
        var previous = draft.CreateStepCommand(ShipBuildSlot.Bow, -1);

        Assert.That(new[] { next.BowIndex, next.EngineIndex, next.CannonIndex, next.ComponentIndex },
            Is.EqualTo(new[] { 1, 0, 1, 2 }));
        Assert.That(new[] { previous.BowIndex, previous.CannonIndex }, Is.EqualTo(new[] { 0, 0 }));
    }

    [Test]
    public void A_step_before_the_first_option_asks_for_index_minus_one_and_the_server_wraps_it()
    {
        var draft = new ShipBuildDraft(CreateBuild(), CreateShip());

        Assert.That(draft.CreateStepCommand(ShipBuildSlot.Cannon, -1).CannonIndex, Is.EqualTo(-1));
    }

    [Test]
    public void Each_change_keeps_the_first_build_of_the_construction()
    {
        var first = CreateBuild();
        var draft = new ShipBuildDraft(first, CreateShip());

        draft.Change(CreateBuild(bowIndex: 1));
        draft.Change(CreateBuild(bowIndex: 2));

        Assert.That(draft.StartBuild, Is.EqualTo(first));
        Assert.That(draft.Build.Bow?.Index, Is.EqualTo(2));
    }

    [Test]
    public void Each_slot_shows_the_name_of_its_part_and_a_missing_part_shows_no_name()
    {
        var draft = new ShipBuildDraft(CreateBuild() with { Bow = null }, CreateShip());

        Assert.That(draft.FindPartName(ShipBuildSlot.Hull), Is.EqualTo("Titanium Hull"));
        Assert.That(draft.FindPartName(ShipBuildSlot.Engine), Is.EqualTo("Turbo Interpropeller"));
        Assert.That(draft.FindPartName(ShipBuildSlot.Bow), Is.Empty);
        Assert.That(draft.FindPartName(ShipBuildSlot.Cannon), Is.EqualTo("OSM 500mm Galley Cannon"));
        Assert.That(draft.FindPartName(ShipBuildSlot.Component), Is.EqualTo("Fishing Net"));
    }

    [Test]
    public void Each_part_that_is_not_the_part_of_the_first_build_is_changed()
    {
        var draft = new ShipBuildDraft(CreateBuild(), CreateShip());
        var bowChange = CreateBuild() with { Bow = new ShipBuildPart(1, "Bow 35") };

        Assert.That(draft.IsChanged(ShipBuildSlot.Bow), Is.False, "a new build has no change");

        draft.Change(bowChange);
        draft.Change(bowChange with { Cannon = new ShipBuildPart(1, "Cannon 20") });

        Assert.That(draft.IsChanged(ShipBuildSlot.Bow), Is.True, "an earlier change stays");
        Assert.That(draft.IsChanged(ShipBuildSlot.Cannon), Is.True);
        Assert.That(draft.IsChanged(ShipBuildSlot.Component), Is.False);
        Assert.That(draft.IsChanged(ShipBuildSlot.Hull), Is.False);

        draft.Change(CreateBuild() with { Cannon = new ShipBuildPart(1, "Cannon 20") });

        Assert.That(draft.IsChanged(ShipBuildSlot.Bow), Is.False, "a part set back to its first option is not changed");
    }

    [TestCase("", false)]
    [TestCase("P", false)]
    [TestCase("Pe", true)]
    [TestCase("Black Pearl", true)]
    [TestCase("Sixteen letters!", true)]
    [TestCase("Seventeen letters", false)]
    public void A_ship_name_has_two_to_sixteen_characters(string name, bool isValid)
    {
        Assert.That(ShipBuildDraft.IsValidName(name), Is.EqualTo(isValid));
    }

    [Test]
    public void A_confirm_sends_the_name_and_the_part_indexes_of_the_build()
    {
        var draft = new ShipBuildDraft(CreateBuild(bowIndex: 2), CreateShip());

        var command = draft.CreateBuildCommand("Black Pearl")!;

        Assert.That(command.Name, Is.EqualTo("Black Pearl"));
        Assert.That(new[] { command.BowIndex, command.EngineIndex, command.CannonIndex, command.ComponentIndex },
            Is.EqualTo(new[] { 2, 0, 0, 2 }));
    }

    [Test]
    public void A_confirm_with_a_short_name_sends_nothing()
    {
        var draft = new ShipBuildDraft(CreateBuild(), CreateShip());

        Assert.That(draft.CreateBuildCommand("P"), Is.Null);
    }

    private static ShipBuild CreateBuild(int bowIndex = 0)
    {
        return new ShipBuild(ShipName, "Titanium Hull", new ShipBuildPart(bowIndex, "Lone Triangle Baffle"),
            new ShipBuildPart(0, "Turbo Interpropeller"), new ShipBuildPart(0, "OSM 500mm Galley Cannon"),
            new ShipBuildPart(2, "Fishing Net"),
            new ShipBuildStats(94364, 294, 441, 8945, 575, 0, 183, 2300, 3, 145, 32));
    }

    private static ShipEntry CreateShip()
    {
        return new ShipEntry
        {
            Id = ShipId, Name = ShipName, CharacterId = 303, HullPartId = 6, BowPartIds = [139, 140, 141],
            EnginePartIds = [156], CannonPartIds = [170, 171, 172], ComponentPartIds = [73, 74, 76],
        };
    }

    private static ShipEntry CreateOtherShip()
    {
        return new ShipEntry { Id = 6, Name = "Swordfish", CharacterId = 310, HullPartId = 48 };
    }
}
