using System;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Poses;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Tests.Tools.Debug.ServerPaths;

namespace OpenPKO.Client.Tests.Features.Poses;

public class MainCharacterPoseTests
{
    private const uint PlayerId = 12;

    private const int Angle = 135;

    private const float BodyRadius = 0.5f;

    private static readonly CharacterPosture Bench = new(30, 90, new Vector2(10f, 20f), 3.5f);

    private static readonly Vector2 BenchStandOff = new(10.5f, 20f);

    private static readonly CharacterPosture Wall = new(31, 0, new Vector2(30f, 40f), 1.25f);

    private static readonly Vector2 WallStandOff = new(30f, 39.5f);

    private static readonly Vector2 RestPosition = new(10f, 20f);

    private static readonly TimeSpan SitWindow = TimeSpan.FromMilliseconds(500);

    private FakeTimeProvider _time;

    private MainCharacterPose _pose;

    [SetUp]
    public void CreatePose()
    {
        _time = new FakeTimeProvider();
        _pose = new MainCharacterPose(PlayerId, _time);
    }

    [TestCase(11f, 20f, 90)]
    [TestCase(10f, 21f, 180)]
    [TestCase(9f, 20f, 270)]
    public void Click_during_rest_keeps_the_rest_and_sends_the_sit_at_the_angle_to_the_click_point(float x, float y,
        int angle)
    {
        StartRest();
        _time.Advance(TimeSpan.FromSeconds(1));

        var step = _pose.TurnInRest(RestPosition, new Vector2(x, y));

        Assert.That(step.Rest?.WorldId, Is.EqualTo(PlayerId));
        Assert.That(step.Rest?.Angle, Is.EqualTo(angle));
        Assert.That(step.Rest?.IsResting, Is.True);
        Assert.That(_pose.IsResting, Is.True);
    }

    [Test]
    public void Click_during_rest_within_500_ms_of_the_last_sit_does_nothing()
    {
        StartRest();
        _time.Advance(SitWindow);

        var early = _pose.TurnInRest(RestPosition, new Vector2(11f, 20f));

        _time.Advance(TimeSpan.FromMilliseconds(1));

        var late = _pose.TurnInRest(RestPosition, new Vector2(11f, 20f));

        _time.Advance(SitWindow);

        var again = _pose.TurnInRest(RestPosition, new Vector2(10f, 21f));

        Assert.That(early, Is.EqualTo(MainCharacterPoseStep.None));
        Assert.That(late.Rest?.Angle, Is.EqualTo(90));
        Assert.That(again, Is.EqualTo(MainCharacterPoseStep.None));
    }

    [Test]
    public void Click_of_a_standing_player_turns_nothing_and_sends_nothing()
    {
        var step = _pose.TurnInRest(RestPosition, new Vector2(11f, 20f));

        Assert.That(step, Is.EqualTo(MainCharacterPoseStep.None));
        Assert.That(_pose.IsResting, Is.False);
    }

    [Test]
    public void Stand_up_after_a_click_during_rest_sends_the_stand()
    {
        StartRest();
        _time.Advance(TimeSpan.FromSeconds(1));
        _pose.TurnInRest(RestPosition, new Vector2(11f, 20f));

        var step = _pose.StandUp(90);

        Assert.That(step.Rest?.IsResting, Is.False);
        Assert.That(step.Rest?.Angle, Is.EqualTo(90));
        Assert.That(_pose.IsResting, Is.False);
    }

    [Test]
    public void Toggle_rest_of_a_standing_player_on_foot_sends_the_sit_at_the_angle_of_the_player()
    {
        var step = _pose.ToggleRest(Angle, isOnShip: false, isMoving: false, canMove: true);

        Assert.That(step.Rest?.WorldId, Is.EqualTo(PlayerId));
        Assert.That(step.Rest?.Angle, Is.EqualTo(Angle));
        Assert.That(step.Rest?.IsResting, Is.True);
    }

    [Test]
    public void Toggle_rest_during_rest_sends_the_stand()
    {
        StartRest();

        var step = _pose.ToggleRest(Angle, isOnShip: false, isMoving: false, canMove: true);

        Assert.That(step.Rest?.WorldId, Is.EqualTo(PlayerId));
        Assert.That(step.Rest?.Angle, Is.EqualTo(Angle));
        Assert.That(step.Rest?.IsResting, Is.False);
    }

    [Test]
    public void Toggle_rest_after_the_stand_sends_the_sit_again()
    {
        StartRest();
        _pose.ToggleRest(Angle, isOnShip: false, isMoving: false, canMove: true);

        var step = _pose.ToggleRest(Angle, isOnShip: false, isMoving: false, canMove: true);

        Assert.That(step.Rest?.IsResting, Is.True);
    }

    [TestCase(true, false, true)]
    [TestCase(false, true, true)]
    [TestCase(false, false, false)]
    public void Toggle_rest_on_a_ship_while_moving_or_while_the_player_cannot_move_does_nothing(bool isOnShip,
        bool isMoving, bool canMove)
    {
        var step = _pose.ToggleRest(Angle, isOnShip, isMoving, canMove);

        Assert.That(step, Is.EqualTo(MainCharacterPoseStep.None));
        Assert.That(_pose.StandUp(Angle), Is.EqualTo(MainCharacterPoseStep.None));
    }

    [Test]
    public void Toggle_rest_during_rest_while_the_player_cannot_move_keeps_the_rest()
    {
        StartRest();

        var step = _pose.ToggleRest(Angle, isOnShip: false, isMoving: false, canMove: false);

        Assert.That(step, Is.EqualTo(MainCharacterPoseStep.None));
        Assert.That(_pose.StandUp(Angle).Rest?.IsResting, Is.False);
    }

    [Test]
    public void Stand_up_before_an_action_during_rest_sends_the_stand_one_time()
    {
        StartRest();

        var step = _pose.StandUp(Angle);

        Assert.That(step.Rest?.WorldId, Is.EqualTo(PlayerId));
        Assert.That(step.Rest?.Angle, Is.EqualTo(Angle));
        Assert.That(step.Rest?.IsResting, Is.False);
        Assert.That(_pose.StandUp(Angle), Is.EqualTo(MainCharacterPoseStep.None));
    }

    [Test]
    public void Stand_up_before_an_action_of_a_standing_player_does_nothing()
    {
        var step = _pose.StandUp(Angle);

        Assert.That(step, Is.EqualTo(MainCharacterPoseStep.None));
    }

    [Test]
    public void Toggle_rest_after_a_stand_up_before_an_action_sends_the_sit()
    {
        StartRest();
        _pose.StandUp(Angle);

        var step = _pose.ToggleRest(Angle, isOnShip: false, isMoving: false, canMove: true);

        Assert.That(step.Rest?.IsResting, Is.True);
    }

    [Test]
    public void Take_posture_walks_to_the_stand_off_point_at_body_radius_along_the_object_angle()
    {
        var bench = _pose.TakePosture(Bench, BodyRadius, isOnShip: false, isAnchorTaken: false);
        var wall = new MainCharacterPose(PlayerId, _time).TakePosture(Wall, BodyRadius, isOnShip: false,
            isAnchorTaken: false);

        AssertClose(bench.WalkTarget, BenchStandOff);
        AssertClose(wall.WalkTarget, WallStandOff);
        Assert.That(bench.Posture, Is.Null);
        Assert.That(bench.ReturnPoint, Is.Null);
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    public void Take_posture_on_a_ship_or_on_an_anchor_that_another_character_stands_on_does_nothing(bool isOnShip,
        bool isAnchorTaken)
    {
        var step = _pose.TakePosture(Bench, BodyRadius, isOnShip, isAnchorTaken);

        Assert.That(step, Is.EqualTo(MainCharacterPoseStep.None));
        Assert.That(_pose.Update(BenchStandOff, isMoving: false), Is.EqualTo(MainCharacterPoseStep.None));
    }

    [Test]
    public void Arrival_near_the_anchor_sends_the_posture_one_time()
    {
        WalkToBench();

        var walking = _pose.Update(new Vector2(14f, 20f), isMoving: true);
        var arrived = _pose.Update(BenchStandOff, isMoving: false);

        Assert.That(walking, Is.EqualTo(MainCharacterPoseStep.None));
        Assert.That(arrived.Posture?.WorldId, Is.EqualTo(PlayerId));
        Assert.That(arrived.Posture?.Posture, Is.EqualTo(Bench));
        Assert.That(_pose.Update(BenchStandOff, isMoving: false), Is.EqualTo(MainCharacterPoseStep.None));
    }

    [Test]
    public void Arrival_farther_than_body_radius_and_one_meter_from_the_anchor_does_nothing()
    {
        WalkToBench();

        var arrived = _pose.Update(new Vector2(11.6f, 20f), isMoving: false);

        Assert.That(arrived, Is.EqualTo(MainCharacterPoseStep.None));
        Assert.That(_pose.StandUp(Angle), Is.EqualTo(MainCharacterPoseStep.None));
    }

    [Test]
    public void Stand_up_before_an_action_during_the_posture_ends_it_and_walks_back_to_the_stand_off_point()
    {
        SitOnBench();

        var step = _pose.StandUp(Angle);

        AssertClose(step.ReturnPoint, BenchStandOff);
        Assert.That(step.Rest, Is.Null);
        Assert.That(step.WalkTarget, Is.Null);
        Assert.That(_pose.StandUp(Angle), Is.EqualTo(MainCharacterPoseStep.None));
    }

    [Test]
    public void Stand_up_before_an_action_during_the_walk_to_a_posture_object_cancels_the_posture()
    {
        WalkToBench();

        var step = _pose.StandUp(Angle);

        Assert.That(step, Is.EqualTo(MainCharacterPoseStep.None));
        Assert.That(_pose.Update(BenchStandOff, isMoving: false), Is.EqualTo(MainCharacterPoseStep.None));
    }

    [Test]
    public void Take_posture_on_the_same_object_during_its_posture_does_nothing()
    {
        SitOnBench();

        var step = _pose.TakePosture(Bench, BodyRadius, isOnShip: false, isAnchorTaken: false);

        Assert.That(step, Is.EqualTo(MainCharacterPoseStep.None));
        AssertClose(_pose.StandUp(Angle).ReturnPoint, BenchStandOff);
    }

    [Test]
    public void Take_posture_on_another_object_during_a_posture_walks_back_and_then_to_the_other_object()
    {
        SitOnBench();

        var step = _pose.TakePosture(Wall, BodyRadius, isOnShip: false, isAnchorTaken: false);
        var arrived = _pose.Update(WallStandOff, isMoving: false);

        AssertClose(step.ReturnPoint, BenchStandOff);
        AssertClose(step.WalkTarget, WallStandOff);
        Assert.That(arrived.Posture?.Posture, Is.EqualTo(Wall));
    }

    [Test]
    public void Toggle_rest_during_a_posture_walks_back_and_then_sends_the_sit()
    {
        SitOnBench();

        var step = _pose.ToggleRest(Angle, isOnShip: false, isMoving: false, canMove: true);
        var walking = _pose.Update(new Vector2(10.2f, 20f), isMoving: true);
        var returned = _pose.Update(BenchStandOff, isMoving: false);

        AssertClose(step.ReturnPoint, BenchStandOff);
        Assert.That(step.Rest, Is.Null);
        Assert.That(walking, Is.EqualTo(MainCharacterPoseStep.None));
        Assert.That(returned.Rest?.IsResting, Is.True);
        Assert.That(returned.Rest?.Angle, Is.EqualTo(Angle));
        Assert.That(_pose.StandUp(Angle).Rest?.IsResting, Is.False);
    }

    [Test]
    public void Take_posture_during_rest_sends_the_stand_and_walks_to_the_stand_off_point()
    {
        StartRest();

        var step = _pose.TakePosture(Bench, BodyRadius, isOnShip: false, isAnchorTaken: false);

        Assert.That(step.Rest?.IsResting, Is.False);
        AssertClose(step.WalkTarget, BenchStandOff);
    }

    private static void AssertClose(Vector2? actual, Vector2 expected)
    {
        Assert.That(actual, Is.Not.Null);
        Assert.That(Vector2.Distance(actual!.Value, expected), Is.LessThan(0.001f), $"{actual} is not {expected}");
    }

    private void WalkToBench()
    {
        _pose.TakePosture(Bench, BodyRadius, isOnShip: false, isAnchorTaken: false);
    }

    private void SitOnBench()
    {
        WalkToBench();
        _pose.Update(BenchStandOff, isMoving: false);
    }

    private void StartRest()
    {
        _pose.ToggleRest(Angle, isOnShip: false, isMoving: false, canMove: true);
    }
}
