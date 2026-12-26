using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Repair;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Tests.Features.Repair;

public class RepairStateTests
{
    [Test]
    public void A_start_with_the_bag_closed_closes_the_bag_at_the_end()
    {
        var mode = new RepairState();

        mode.Start(isBagOpen: false);

        Assert.That(mode.IsActive, Is.True);
        Assert.That(mode.End(), Is.EqualTo(new RepairStateEnd(IsEnded: true, ClosesBag: true)));
        Assert.That(mode.IsActive, Is.False);
    }

    [Test]
    public void A_start_with_the_bag_open_leaves_the_bag_open_at_the_end()
    {
        var mode = new RepairState();

        mode.Start(isBagOpen: true);

        Assert.That(mode.End(), Is.EqualTo(new RepairStateEnd(IsEnded: true, ClosesBag: false)));
    }

    [Test]
    public void A_second_start_keeps_the_bag_state_of_the_first_start()
    {
        var mode = new RepairState();

        mode.Start(isBagOpen: false);
        mode.Start(isBagOpen: true);

        Assert.That(mode.End().ClosesBag, Is.True);
    }

    [Test]
    public void An_end_with_no_active_state_ends_nothing()
    {
        Assert.That(new RepairState().End(), Is.EqualTo(new RepairStateEnd(IsEnded: false, ClosesBag: false)));
    }

    [TestCase(MouseButton.Right, true, true)]
    [TestCase(MouseButton.Right, false, true)]
    [TestCase(MouseButton.Left, false, true)]
    [TestCase(MouseButton.Left, true, false)]
    [TestCase(MouseButton.Middle, false, false)]
    [TestCase(MouseButton.WheelUp, false, false)]
    public void A_right_press_anywhere_and_a_left_press_on_the_world_end_the_state(MouseButton button,
        bool isOverControl, bool isEnded)
    {
        Assert.That(RepairState.EndsOnPress(button, isOverControl), Is.EqualTo(isEnded));
    }

    [TestCase(1, true)]
    [TestCase(29, true)]
    [TestCase(30, true)]
    [TestCase(31, false)]
    [TestCase(43, false)]
    public void An_item_type_below_consumable_can_be_repaired(int typeId, bool canRepair)
    {
        Assert.That(RepairState.CanRepair(new ItemEntry { TypeId = typeId }), Is.EqualTo(canRepair));
    }
}
