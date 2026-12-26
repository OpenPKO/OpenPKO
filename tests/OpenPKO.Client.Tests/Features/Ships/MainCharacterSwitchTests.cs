using NUnit.Framework;
using OpenPKO.Client.Features.Ships;

namespace OpenPKO.Client.Tests.Features.Ships;

public class MainCharacterSwitchTests
{
    private const uint PlayerId = 12;

    private const uint ShipId = 0xB00028D0;

    private const uint OtherShipId = 0xB00028D2;

    private MainCharacterSwitch _switch;

    [SetUp]
    public void CreateSwitch()
    {
        _switch = new MainCharacterSwitch(PlayerId);
    }

    [Test]
    public void A_launch_in_the_server_order_binds_the_ship_then_takes_the_player_out_of_the_world()
    {
        var appeared = _switch.Appear(ShipId);
        var requested = _switch.Request(ShipId, isInWorld: true);
        var disappeared = _switch.Disappear(PlayerId);

        Assert.That(appeared, Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(requested, Is.EqualTo(new MainCharacterSwitchStep(BindId: ShipId)));
        Assert.That(disappeared, Is.EqualTo(new MainCharacterSwitchStep(DetachId: PlayerId)));
        Assert.That(_switch.BoundId, Is.EqualTo(ShipId));
    }

    [Test]
    public void A_change_notice_before_the_ship_is_in_the_world_binds_the_ship_when_it_appears()
    {
        var requested = _switch.Request(ShipId, isInWorld: false);
        var appeared = _switch.Appear(ShipId);

        Assert.That(requested, Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(appeared, Is.EqualTo(new MainCharacterSwitchStep(BindId: ShipId)));
        Assert.That(_switch.BoundId, Is.EqualTo(ShipId));
    }

    [Test]
    public void The_end_of_the_bound_player_before_the_change_notice_takes_it_out_when_the_ship_is_bound()
    {
        var disappeared = _switch.Disappear(PlayerId);
        var requested = _switch.Request(ShipId, isInWorld: true);

        Assert.That(disappeared, Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(requested, Is.EqualTo(new MainCharacterSwitchStep(BindId: ShipId, DetachId: PlayerId)));
    }

    [Test]
    public void A_dock_in_the_server_order_binds_the_player_then_takes_the_ship_out_of_the_world()
    {
        _switch.Request(ShipId, isInWorld: true);
        _switch.Disappear(PlayerId);

        var appeared = _switch.Appear(PlayerId);
        var requested = _switch.Request(PlayerId, isInWorld: true);
        var disappeared = _switch.Disappear(ShipId);

        Assert.That(appeared, Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(requested, Is.EqualTo(new MainCharacterSwitchStep(BindId: PlayerId)));
        Assert.That(disappeared, Is.EqualTo(new MainCharacterSwitchStep(DetachId: ShipId)));
        Assert.That(_switch.BoundId, Is.EqualTo(PlayerId));
    }

    [Test]
    public void A_change_notice_for_the_bound_character_does_nothing()
    {
        Assert.That(_switch.Request(PlayerId, isInWorld: true), Is.EqualTo(MainCharacterSwitchStep.None));
    }

    [Test]
    public void A_later_change_notice_replaces_the_one_that_waits_for_its_character()
    {
        _switch.Request(ShipId, isInWorld: false);
        _switch.Request(OtherShipId, isInWorld: false);

        Assert.That(_switch.Appear(ShipId), Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(_switch.Appear(OtherShipId), Is.EqualTo(new MainCharacterSwitchStep(BindId: OtherShipId)));
    }

    [Test]
    public void A_change_notice_for_a_character_in_the_world_ends_the_wait_for_another_one()
    {
        _switch.Request(OtherShipId, isInWorld: false);
        _switch.Request(ShipId, isInWorld: true);

        Assert.That(_switch.Appear(OtherShipId), Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(_switch.BoundId, Is.EqualTo(ShipId));
    }
}
