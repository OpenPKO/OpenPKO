using NUnit.Framework;
using Top.Client.Features.Boats;

namespace Top.Client.Tests.Features.Boats;

public class MainCharacterSwitchTests
{
    private const uint PlayerId = 12;

    private const uint BoatId = 0xB00028D0;

    private const uint OtherBoatId = 0xB00028D2;

    private MainCharacterSwitch _switch;

    [SetUp]
    public void CreateSwitch()
    {
        _switch = new MainCharacterSwitch(PlayerId);
    }

    [Test]
    public void A_launch_in_the_server_order_binds_the_boat_then_takes_the_player_out_of_the_world()
    {
        var appeared = _switch.Appear(BoatId);
        var requested = _switch.Request(BoatId, isInWorld: true);
        var disappeared = _switch.Disappear(PlayerId);

        Assert.That(appeared, Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(requested, Is.EqualTo(new MainCharacterSwitchStep(BindId: BoatId)));
        Assert.That(disappeared, Is.EqualTo(new MainCharacterSwitchStep(DetachId: PlayerId)));
        Assert.That(_switch.BoundId, Is.EqualTo(BoatId));
    }

    [Test]
    public void A_change_notice_before_the_boat_is_in_the_world_binds_the_boat_when_it_appears()
    {
        var requested = _switch.Request(BoatId, isInWorld: false);
        var appeared = _switch.Appear(BoatId);

        Assert.That(requested, Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(appeared, Is.EqualTo(new MainCharacterSwitchStep(BindId: BoatId)));
        Assert.That(_switch.BoundId, Is.EqualTo(BoatId));
    }

    [Test]
    public void The_end_of_the_bound_player_before_the_change_notice_takes_it_out_when_the_boat_is_bound()
    {
        var disappeared = _switch.Disappear(PlayerId);
        var requested = _switch.Request(BoatId, isInWorld: true);

        Assert.That(disappeared, Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(requested, Is.EqualTo(new MainCharacterSwitchStep(BindId: BoatId, DetachId: PlayerId)));
    }

    [Test]
    public void A_dock_in_the_server_order_binds_the_player_then_takes_the_boat_out_of_the_world()
    {
        _switch.Request(BoatId, isInWorld: true);
        _switch.Disappear(PlayerId);

        var appeared = _switch.Appear(PlayerId);
        var requested = _switch.Request(PlayerId, isInWorld: true);
        var disappeared = _switch.Disappear(BoatId);

        Assert.That(appeared, Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(requested, Is.EqualTo(new MainCharacterSwitchStep(BindId: PlayerId)));
        Assert.That(disappeared, Is.EqualTo(new MainCharacterSwitchStep(DetachId: BoatId)));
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
        _switch.Request(BoatId, isInWorld: false);
        _switch.Request(OtherBoatId, isInWorld: false);

        Assert.That(_switch.Appear(BoatId), Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(_switch.Appear(OtherBoatId), Is.EqualTo(new MainCharacterSwitchStep(BindId: OtherBoatId)));
    }

    [Test]
    public void A_change_notice_for_a_character_in_the_world_ends_the_wait_for_another_one()
    {
        _switch.Request(OtherBoatId, isInWorld: false);
        _switch.Request(BoatId, isInWorld: true);

        Assert.That(_switch.Appear(OtherBoatId), Is.EqualTo(MainCharacterSwitchStep.None));
        Assert.That(_switch.BoundId, Is.EqualTo(BoatId));
    }
}
