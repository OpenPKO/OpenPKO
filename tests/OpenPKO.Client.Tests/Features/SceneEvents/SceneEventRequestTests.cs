using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.SceneEvents;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.SceneEvents;

public class SceneEventRequestTests
{
    private const uint PlayerId = 12;

    private const uint PortalId = 0xB00028C4;

    private const int PortalHandle = 0x03000000;

    private const uint ShipId = 0xB00028D0;

    private const uint DockId = 0xB00028D1;

    private static readonly Vector2 PortalPosition = new(1786.14f, 2646.96f);

    private static readonly Vector2 DockPosition = new(2250.65f, 2819.84f);

    private static readonly SceneEventEntry PortalEvent = new()
    {
        Id = 1, Kind = SceneEventKind.Action, Trigger = SceneEventTrigger.Click,
        TriggerRadius = 2f, UsableBy = SceneEventUser.Any
    };

    private static readonly SceneEventEntry SeaPortalEvent = new()
    {
        Id = 4, Kind = SceneEventKind.Action, Trigger = SceneEventTrigger.Click,
        TriggerRadius = 2f, UsableBy = SceneEventUser.Ship
    };

    private static readonly SceneEventEntry RangeEvent = new()
    {
        Id = 5, Kind = SceneEventKind.Action, Trigger = SceneEventTrigger.Distance,
        TriggerRadius = 2f, UsableBy = SceneEventUser.Any
    };

    private static readonly SceneEventEntry SurveyEvent = new()
    {
        Id = 3, Kind = SceneEventKind.Entity, Trigger = SceneEventTrigger.Click, UsableBy = SceneEventUser.Any
    };

    private static readonly SceneEventEntry DockEvent = new()
    {
        Id = 2, Kind = SceneEventKind.Entity, Trigger = SceneEventTrigger.Click,
        TriggerRadius = 2f, UsableBy = SceneEventUser.Ship
    };

    private static readonly SceneEventSpot Portal = new(PortalId, PortalHandle, PortalPosition, PortalEvent);

    private static readonly SceneEventSpot Dock = new(DockId, 0, DockPosition, DockEvent);

    private SceneEventRequest _request;

    [SetUp]
    public void CreateRequest()
    {
        _request = new SceneEventRequest();
    }

    [Test]
    public void Start_for_a_portal_within_2_meters_triggers_its_event_at_once()
    {
        var step = _request.Start(PlayerId, Portal, PortalPosition + new Vector2(1.5f, 0f), isOnShip: false,
            isPlayerMoving: false);

        Assert.That(step.WalkTarget, Is.Null);
        Assert.That(step.Trigger?.WorldId, Is.EqualTo(PlayerId));
        Assert.That(step.Trigger?.TargetId, Is.EqualTo(PortalId));
        Assert.That(step.Trigger?.TargetHandle, Is.EqualTo(PortalHandle));
        Assert.That(step.Trigger?.SceneEventId, Is.EqualTo(1));
        Assert.That(step.TriggeredSpot, Is.EqualTo(Portal));
    }

    [Test]
    public void Start_for_a_portal_within_2_meters_while_the_player_walks_walks_onto_it()
    {
        var step = _request.Start(PlayerId, Portal, PortalPosition + new Vector2(1.5f, 0f), isOnShip: false,
            isPlayerMoving: true);

        Assert.That(step.Trigger, Is.Null);
        Assert.That(step.WalkTarget, Is.EqualTo(PortalPosition));
        Assert.That(step.TriggeredSpot, Is.Null);
    }

    [Test]
    public void Start_for_a_portal_further_than_2_meters_walks_onto_it()
    {
        var step = _request.Start(PlayerId, Portal, PortalPosition + new Vector2(0f, 10f), isOnShip: false,
            isPlayerMoving: false);

        Assert.That(step.Trigger, Is.Null);
        Assert.That(step.WalkTarget, Is.EqualTo(PortalPosition));
    }

    [Test]
    public void A_walk_to_a_portal_triggers_nothing_while_the_player_is_further_than_2_meters()
    {
        WalkToPortal();

        var step = _request.Update(PortalPosition + new Vector2(0f, 5f), true, FindPortal);

        Assert.That(step, Is.EqualTo(SceneEventRequestStep.None));
    }

    [Test]
    public void A_walk_to_a_portal_triggers_nothing_while_the_walk_goes_on_within_2_meters()
    {
        WalkToPortal();

        var step = _request.Update(PortalPosition + new Vector2(0f, 1.9f), true, FindPortal);

        Assert.That(step, Is.EqualTo(SceneEventRequestStep.None));
    }

    [Test]
    public void A_walk_to_a_portal_triggers_its_event_when_the_walk_ends_within_2_meters()
    {
        WalkToPortal();
        _request.Update(PortalPosition + new Vector2(0f, 1.9f), true, FindPortal);

        var step = _request.Update(PortalPosition, false, FindPortal);

        Assert.That(step.Trigger?.TargetId, Is.EqualTo(PortalId));
        Assert.That(step.Trigger?.WorldId, Is.EqualTo(PlayerId));
    }

    [Test]
    public void A_walk_to_a_portal_triggers_its_event_only_once()
    {
        WalkToPortal();
        _request.Update(PortalPosition, false, FindPortal);

        var step = _request.Update(PortalPosition, false, FindPortal);

        Assert.That(step.Trigger, Is.Null);
    }

    [Test]
    public void A_walk_that_stops_further_than_2_meters_from_the_portal_ends_the_request()
    {
        WalkToPortal();
        _request.Update(PortalPosition + new Vector2(0f, 4f), false, FindPortal);

        var step = _request.Update(PortalPosition, false, FindPortal);

        Assert.That(step.Trigger, Is.Null);
    }

    [Test]
    public void A_walk_to_a_portal_that_goes_out_of_sight_ends_the_request()
    {
        WalkToPortal();
        _request.Update(PortalPosition + new Vector2(0f, 5f), true, _ => null);

        var step = _request.Update(PortalPosition, true, FindPortal);

        Assert.That(step.Trigger, Is.Null);
    }

    [Test]
    public void Cancel_during_the_walk_cancels_the_trigger()
    {
        WalkToPortal();
        _request.Cancel();

        var step = _request.Update(PortalPosition, true, FindPortal);

        Assert.That(step.Trigger, Is.Null);
    }

    [Test]
    public void Start_for_a_ship_portal_on_foot_does_nothing_and_ends_the_last_request()
    {
        WalkToPortal();
        var seaPortal = Portal with { Entry = SeaPortalEvent };

        var step = _request.Start(PlayerId, seaPortal, PortalPosition, isOnShip: false, isPlayerMoving: false);

        Assert.That(step, Is.EqualTo(SceneEventRequestStep.None));
        Assert.That(_request.Update(PortalPosition, true, FindPortal).Trigger, Is.Null);
    }

    [Test]
    public void Start_for_a_ship_portal_on_a_ship_triggers_its_event()
    {
        var seaPortal = Portal with { Entry = SeaPortalEvent };

        var step = _request.Start(PlayerId, seaPortal, PortalPosition, isOnShip: true, isPlayerMoving: false);

        Assert.That(step.Trigger?.SceneEventId, Is.EqualTo(4));
    }

    [Test]
    public void Start_for_an_event_that_triggers_by_distance_does_nothing()
    {
        var step = _request.Start(PlayerId, Portal with { Entry = RangeEvent }, PortalPosition, isOnShip: false,
            isPlayerMoving: false);

        Assert.That(step, Is.EqualTo(SceneEventRequestStep.None));
    }

    [Test]
    public void Start_for_a_dock_within_2_meters_on_a_ship_triggers_the_entity_event_of_the_dock()
    {
        var step = _request.Start(ShipId, Dock, DockPosition + new Vector2(1.5f, 0f), isOnShip: true,
            isPlayerMoving: false);

        Assert.That(step.Trigger, Is.Null);
        Assert.That(step.WalkTarget, Is.Null);
        Assert.That(step.EntityTrigger?.EntityId, Is.EqualTo(DockId));
        Assert.That(step.TriggeredSpot, Is.EqualTo(Dock));
    }

    [Test]
    public void Start_for_a_dock_on_foot_does_nothing()
    {
        var step = _request.Start(PlayerId, Dock, DockPosition, isOnShip: false, isPlayerMoving: false);

        Assert.That(step, Is.EqualTo(SceneEventRequestStep.None));
    }

    [Test]
    public void Update_after_the_walk_to_a_dock_ends_within_2_meters_triggers_the_entity_event()
    {
        _request.Start(ShipId, Dock, DockPosition + new Vector2(0f, 10f), isOnShip: true, isPlayerMoving: false);

        var step = _request.Update(DockPosition + new Vector2(0f, 1f), false,
            worldId => worldId == DockId ? Dock : null);

        Assert.That(step.EntityTrigger?.EntityId, Is.EqualTo(DockId));
    }

    [Test]
    public void Start_for_a_survey_entity_event_on_foot_triggers_the_entity_event()
    {
        var step = _request.Start(PlayerId, Portal with { Entry = SurveyEvent }, PortalPosition, isOnShip: false,
            isPlayerMoving: false);

        Assert.That(step.Trigger, Is.Null);
        Assert.That(step.EntityTrigger?.EntityId, Is.EqualTo(PortalId));
    }

    private void WalkToPortal()
    {
        _request.Start(PlayerId, Portal, PortalPosition + new Vector2(0f, 10f), isOnShip: false, isPlayerMoving: false);
    }

    private static SceneEventSpot? FindPortal(uint worldId)
    {
        return worldId == PortalId ? Portal : null;
    }
}
