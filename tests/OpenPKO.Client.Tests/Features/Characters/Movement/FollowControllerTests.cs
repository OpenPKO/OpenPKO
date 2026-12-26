using System;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Tests.Features.Maps;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Client.Tests.Features.Characters.Movement;

public class FollowControllerTests
{
    private const int MapSize = 64;

    private const ushort LandRegion = 0x1;

    private const byte BlockedCell = 0x80;

    private const uint AnneId = 42;

    private const uint BenId = 43;

    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(100);

    private static readonly TimeSpan PathInterval = TimeSpan.FromMilliseconds(500);

    private static readonly Vector2 AnnePosition = new(30.25f, 30.25f);

    private static readonly Vector2 WalkVelocity = new(4.8f, 0f);

    private MapFile _mapFile;

    private Pathfinder _pathfinder;

    private FollowController _followController;

    private FollowTarget _anne;

    private bool _isWalking;

    private bool _canWalk;

    [SetUp]
    public void CreateFollowController()
    {
        _mapFile = new MapFile(MapSize, MapSize, MapSize);
        _mapFile.Chunks[0, 0] = new MapChunk(MapSize);

        for (var index = 0; index < MapSize * MapSize; index++)
        {
            _mapFile.Chunks[0, 0].Tiles[index].Region = LandRegion;
        }

        _followController = CreateFollowController(isOnShip: false);
        _anne = new FollowTarget(AnnePosition, Vector2.Zero, IsDead: false);
        _isWalking = false;
        _canWalk = true;
    }

    [Test]
    public void With_no_start_a_follow_gives_no_step()
    {
        Assert.That(Update(10f), Is.EqualTo(FollowStep.None));
        Assert.That(_followController.TargetId, Is.Null);
    }

    [TestCase(false, 1f)]
    [TestCase(true, 6f)]
    public void A_far_still_target_gives_a_walk_to_the_stop_distance_from_it(bool isOnShip, float stopDistance)
    {
        _followController = CreateFollowController(isOnShip);
        _followController.Start(AnneId, "Anne");

        Assert.That(Update(10f).WalkTarget, Is.EqualTo(AnnePosition - new Vector2(stopDistance, 0f)));
    }

    [TestCase(false, 2f)]
    [TestCase(true, 7f)]
    public void A_player_that_stands_walks_again_only_when_the_target_is_past_the_restart_distance(bool isOnShip,
        float restartDistance)
    {
        _followController = CreateFollowController(isOnShip);
        _followController.Start(AnneId, "Anne");

        Assert.That(Update(restartDistance), Is.EqualTo(FollowStep.None));
        Assert.That(Update(restartDistance + 0.1f).WalkTarget, Is.Not.Null);
    }

    [Test]
    public void A_target_that_moves_gives_a_new_walk_past_its_last_known_point_only_each_half_second()
    {
        WalkToAnne();
        MoveAnne(1f);

        Assert.That(Update(10f, TimeSpan.FromMilliseconds(400)), Is.EqualTo(FollowStep.None));

        MoveAnne(1f);

        var step = Update(10f);

        Assert.That(step.WalkTarget!.Value.DistanceTo(_anne.Position + WalkVelocity), Is.LessThan(0.001f));
        Assert.That(_followController.TargetId, Is.EqualTo(AnneId));
    }

    [Test]
    public void A_wall_in_front_of_a_moving_target_gives_a_walk_to_the_last_walkable_point_before_the_wall()
    {
        BuildWall(tileX: 33);
        MoveAnne(0f);
        _followController.Start(AnneId, "Anne");

        var walkTarget = Update(10f).WalkTarget!.Value;

        Assert.That(walkTarget.X, Is.InRange(32.5f, 33f));
        Assert.That(walkTarget.Y, Is.EqualTo(AnnePosition.Y));
    }

    [Test]
    public void A_wall_next_to_a_still_target_gives_a_walk_to_a_point_between_the_wall_and_the_target()
    {
        BuildWall(tileX: 29, gapTileY: 35);
        _followController.Start(AnneId, "Anne");

        var walkTarget = Update(10f).WalkTarget!.Value;

        Assert.That(walkTarget.X, Is.InRange(29.5f, 30f));
        Assert.That(walkTarget.Y, Is.EqualTo(AnnePosition.Y));
    }

    [Test]
    public void A_walk_to_a_target_that_does_not_move_gives_no_new_walk()
    {
        WalkToAnne();

        Assert.That(Update(8f, PathInterval), Is.EqualTo(FollowStep.None));
        Assert.That(Update(5f, PathInterval), Is.EqualTo(FollowStep.None));
    }

    [Test]
    public void A_walk_that_ends_too_far_from_a_still_target_gives_a_new_walk_after_half_a_second()
    {
        WalkToAnne();
        _isWalking = false;

        Assert.That(Update(5f), Is.EqualTo(FollowStep.None));
        Assert.That(Update(5f, PathInterval).WalkTarget, Is.EqualTo(AnnePosition - new Vector2(1f, 0f)));
    }

    [Test]
    public void A_target_that_stops_gives_a_walk_to_the_stop_distance_from_it()
    {
        MoveAnne(0f);
        WalkToAnne();
        _anne = _anne with { Velocity = Vector2.Zero };

        Assert.That(Update(4f, PathInterval).WalkTarget, Is.EqualTo(AnnePosition - new Vector2(1f, 0f)));
    }

    [Test]
    public void A_target_that_stops_next_to_the_player_stops_the_walk_one_time()
    {
        MoveAnne(0f);
        WalkToAnne();
        _anne = _anne with { Velocity = Vector2.Zero };

        Assert.That(Update(0.8f, PathInterval), Is.EqualTo(new FollowStep(StopsWalk: true)));
        Assert.That(Update(0.8f, PathInterval), Is.EqualTo(FollowStep.None));
    }

    [Test]
    public void A_state_that_stops_the_walk_pauses_the_follow_until_the_state_ends()
    {
        WalkToAnne();
        _isWalking = false;
        _canWalk = false;
        MoveAnne(3f);

        Assert.That(Update(5f, PathInterval), Is.EqualTo(FollowStep.None));
        Assert.That(_followController.TargetId, Is.EqualTo(AnneId));

        _canWalk = true;

        Assert.That(Update(5f).WalkTarget, Is.Not.Null);
    }

    [Test]
    public void A_cancel_while_a_state_stops_the_walk_ends_the_follow_with_no_walk_when_the_state_ends()
    {
        WalkToAnne();
        _isWalking = false;
        _canWalk = false;
        Update(10f, PathInterval);
        _followController.Cancel();
        _canWalk = true;

        Assert.That(Update(10f, PathInterval), Is.EqualTo(FollowStep.None));
        Assert.That(_followController.TargetId, Is.Null);
    }

    [Test]
    public void A_target_that_leaves_view_gives_one_walk_to_its_last_seen_position()
    {
        MoveAnne(0f);
        WalkToAnne();
        _anne = null;

        Assert.That(Update(8f), Is.EqualTo(FollowStep.None));
        Assert.That(Update(8f, PathInterval), Is.EqualTo(new FollowStep(AnnePosition)));
        Assert.That(Update(6f, PathInterval), Is.EqualTo(FollowStep.None));
        Assert.That(_followController.TargetId, Is.EqualTo(AnneId));
    }

    [Test]
    public void A_target_that_leaves_view_behind_a_wall_gives_a_walk_along_its_points_to_the_last_one()
    {
        var position = new Vector2(21.75f, 30.25f);
        var lastSeenPosition = new Vector2(22.75f, 30.25f);

        BuildWall(tileX: 22, gapTileY: 36);
        _pathfinder.WindowSize = 20;
        _followController.Start(AnneId, "Anne");
        _isWalking = true;

        foreach (var point in new Vector2[]
                 {
                     new(21.75f, 33.25f), new(21.75f, 36.25f), new(23.25f, 36.25f), new(23.25f, 33.25f),
                     lastSeenPosition
                 })
        {
            SeeAnneAt(point, position);
        }

        _anne = null;
        _isWalking = false;

        var step = UpdateAt(position, PathInterval);

        for (var walkCount = 0; step.WalkTarget is { } walkTarget && walkCount < 6; walkCount++)
        {
            position = walkTarget;
            step = UpdateAt(position, PathInterval);
        }

        Assert.That(position, Is.EqualTo(lastSeenPosition));
    }

    [Test]
    public void A_target_that_is_not_back_5_seconds_after_the_walk_ends_is_lost_one_time()
    {
        LoseAnne();
        Update(5f, TimeSpan.FromSeconds(20));
        _isWalking = false;

        Assert.That(Update(0f, TimeSpan.FromSeconds(4.9)), Is.EqualTo(FollowStep.None));
        Assert.That(_followController.TargetId, Is.EqualTo(AnneId));
        Assert.That(Update(0f, TimeSpan.FromSeconds(0.1)), Is.EqualTo(new FollowStep(LostName: "Anne")));
        Assert.That(_followController.TargetId, Is.Null);
        Assert.That(Update(0f), Is.EqualTo(FollowStep.None));
    }

    [Test]
    public void The_wait_for_a_lost_target_is_a_setting()
    {
        _followController.ReturnWait = TimeSpan.FromSeconds(2);
        LoseAnne();
        _isWalking = false;

        Assert.That(Update(0f, TimeSpan.FromSeconds(2)).LostName, Is.EqualTo("Anne"));
    }

    [Test]
    public void A_target_that_is_back_in_view_during_the_walk_is_followed_again()
    {
        LoseAnne();
        _anne = new FollowTarget(AnnePosition + new Vector2(5f, 0f), Vector2.Zero, IsDead: false);

        Assert.That(Update(5f, PathInterval).WalkTarget, Is.EqualTo(AnnePosition + new Vector2(4f, 0f)));
    }

    [Test]
    public void A_target_that_is_back_in_view_during_the_wait_is_followed_again_and_gets_a_full_wait_the_next_time()
    {
        LoseAnne();
        _isWalking = false;
        Update(0f, TimeSpan.FromSeconds(4));
        _anne = new FollowTarget(AnnePosition + new Vector2(1.5f, 0f), Vector2.Zero, IsDead: false);

        Assert.That(Update(0f), Is.EqualTo(FollowStep.None));

        _anne = _anne with { Position = AnnePosition + new Vector2(5f, 0f) };

        Assert.That(Update(0f, PathInterval).WalkTarget, Is.EqualTo(AnnePosition + new Vector2(4f, 0f)));

        _anne = null;

        Assert.That(Update(0f, PathInterval).WalkTarget, Is.EqualTo(AnnePosition + new Vector2(5f, 0f)));
        Assert.That(Update(-5f, TimeSpan.FromSeconds(4)), Is.EqualTo(FollowStep.None));
        Assert.That(Update(-5f, TimeSpan.FromSeconds(1)).LostName, Is.EqualTo("Anne"));
    }

    [Test]
    public void A_state_that_stops_the_walk_pauses_the_walk_to_the_last_seen_position_and_the_wait()
    {
        LoseAnne();
        _isWalking = false;
        _canWalk = false;

        Assert.That(Update(5f, TimeSpan.FromSeconds(20)), Is.EqualTo(FollowStep.None));

        _canWalk = true;

        Assert.That(Update(5f).WalkTarget, Is.EqualTo(AnnePosition));

        Update(0f, TimeSpan.FromSeconds(4));
        _canWalk = false;
        Update(0f, TimeSpan.FromSeconds(20));
        _canWalk = true;

        Assert.That(Update(0f), Is.EqualTo(FollowStep.None));
        Assert.That(Update(0f, TimeSpan.FromSeconds(1)).LostName, Is.EqualTo("Anne"));
    }

    [Test]
    public void A_target_with_a_last_seen_position_that_the_player_cannot_reach_is_lost_after_the_wait()
    {
        BuildWall(tileX: 25);
        WalkToAnne();
        _isWalking = false;
        _anne = null;

        Assert.That(Update(10f, PathInterval), Is.EqualTo(FollowStep.None));
        Assert.That(Update(10f, TimeSpan.FromSeconds(4.9)), Is.EqualTo(FollowStep.None));
        Assert.That(Update(10f).LostName, Is.EqualTo("Anne"));
    }

    [Test]
    public void A_target_is_lost_also_when_each_walk_to_its_last_seen_position_ends_at_once()
    {
        LoseAnne();
        _isWalking = false;

        var step = FollowStep.None;

        for (var updateCount = 0; updateCount < 12 && step.LostName == null; updateCount++)
        {
            step = Update(5f, PathInterval);
        }

        Assert.That(step.LostName, Is.EqualTo("Anne"));
    }

    [Test]
    public void A_cancel_during_the_walk_to_the_last_seen_position_or_the_wait_ends_the_follow_with_no_step()
    {
        LoseAnne();
        _followController.Cancel();

        Assert.That(Update(5f, TimeSpan.FromSeconds(10)), Is.EqualTo(FollowStep.None));

        _anne = new FollowTarget(AnnePosition, Vector2.Zero, IsDead: false);
        LoseAnne();
        _isWalking = false;
        Update(0f);
        _followController.Cancel();

        Assert.That(Update(0f, TimeSpan.FromSeconds(10)), Is.EqualTo(FollowStep.None));
    }

    [Test]
    public void The_death_of_the_target_ends_the_follow_and_stops_the_walk()
    {
        WalkToAnne();
        _anne = _anne with { IsDead = true };

        Assert.That(Update(5f), Is.EqualTo(new FollowStep(StopsWalk: true)));
        Assert.That(_followController.TargetId, Is.Null);
    }

    [Test]
    public void A_cancel_ends_the_follow_with_no_step()
    {
        WalkToAnne();
        _followController.Cancel();

        Assert.That(_followController.TargetId, Is.Null);
        Assert.That(Update(10f, PathInterval), Is.EqualTo(FollowStep.None));
    }

    [Test]
    public void A_start_with_a_second_player_replaces_the_first_one_and_walks_at_once()
    {
        var ben = new FollowTarget(new Vector2(40.25f, 30.25f), Vector2.Zero, IsDead: false);

        WalkToAnne();
        _followController.Start(BenId, "Ben");

        var step = _followController.Update(AnnePosition, _isWalking, _canWalk, id => id == BenId ? ben : _anne, Frame);

        Assert.That(_followController.TargetId, Is.EqualTo(BenId));
        Assert.That(step.WalkTarget, Is.EqualTo(new Vector2(39.25f, 30.25f)));
    }

    [Test]
    public void With_no_direct_path_in_the_search_window_the_walk_goes_along_the_points_of_the_target()
    {
        var position = new Vector2(20.25f, 30.25f);

        BuildWall(tileX: 22, gapTileY: 45);
        _pathfinder.WindowSize = 32;
        _followController.Start(AnneId, "Anne");
        _isWalking = true;

        foreach (var point in new Vector2[]
                 {
                     new(21.25f, 30.25f), new(21.25f, 37.25f), new(21.25f, 41.25f), new(21.25f, 45.25f),
                     new(24.25f, 45.25f), new(24.25f, 37.25f), new(24.25f, 30.25f)
                 })
        {
            SeeAnneAt(point, position);
        }

        _isWalking = false;

        var step = UpdateAt(position, PathInterval);

        Assert.That(step.WalkTarget, Is.EqualTo(new Vector2(21.25f, 37.25f)));

        for (var walkCount = 0; step.WalkTarget is { } walkTarget && walkCount < 6; walkCount++)
        {
            Assert.That(_pathfinder.FindCompletePathInWindow(position, walkTarget), Has.Length.GreaterThan(1));

            position = walkTarget;
            step = UpdateAt(position, PathInterval);
        }

        Assert.That(position.DistanceTo(_anne.Position), Is.EqualTo(1f).Within(0.01f));
    }

    [Test]
    public void The_walk_does_not_go_back_to_a_point_that_the_player_passed()
    {
        BuildWall(tileX: 40);
        WalkToAnne();
        SeeAnneAt(new Vector2(35.25f, 30.25f), AnnePosition);
        SeeAnneAt(new Vector2(35.25f, 30.25f), new Vector2(34.75f, 30.25f));
        SeeAnneAt(new Vector2(45.25f, 30.25f), new Vector2(37.75f, 30.25f));
        _isWalking = false;

        Assert.That(UpdateAt(new Vector2(37.75f, 30.25f), PathInterval), Is.EqualTo(FollowStep.None));
        Assert.That(_followController.TargetId, Is.EqualTo(AnneId));
    }

    [Test]
    public void A_target_that_jumps_behind_a_wall_gives_a_walk_to_the_last_point_before_the_jump()
    {
        BuildWall(tileX: 40);
        WalkToAnne();
        SeeAnneAt(new Vector2(35.25f, 30.25f), AnnePosition);
        SeeAnneAt(new Vector2(45.25f, 30.25f), AnnePosition);

        Assert.That(UpdateAt(AnnePosition, PathInterval).WalkTarget, Is.EqualTo(new Vector2(35.25f, 30.25f)));
    }

    [Test]
    public void The_walk_along_the_points_goes_no_farther_than_the_trail_reach_in_one_step()
    {
        BuildWall(tileX: 40);
        _followController.TrailReach = 10f;
        WalkToAnne();
        SeeAnneAt(new Vector2(38.25f, 30.25f), new Vector2(25.25f, 30.25f));
        SeeAnneAt(new Vector2(45.25f, 30.25f), new Vector2(25.25f, 30.25f));

        Assert.That(UpdateAt(new Vector2(25.25f, 30.25f), PathInterval).WalkTarget, Is.EqualTo(AnnePosition));
    }

    [Test]
    public void The_oldest_points_are_dropped_when_there_are_too_many()
    {
        BuildWall(tileX: 40);
        _followController.MaximumTrailPointCount = 2;
        WalkToAnne();
        SeeAnneAt(new Vector2(45.25f, 30.25f), new Vector2(25.25f, 30.25f));
        SeeAnneAt(new Vector2(46.25f, 30.25f), new Vector2(25.25f, 30.25f));

        Assert.That(UpdateAt(new Vector2(25.25f, 30.25f), PathInterval), Is.EqualTo(FollowStep.None));
    }

    private FollowController CreateFollowController(bool isOnShip)
    {
        _pathfinder = new Pathfinder(new Walkability(WrittenMap.Read(_mapFile), CharacterControlType.Player,
            MovementTerrain.Land));

        return new FollowController(_pathfinder, isOnShip);
    }

    private void BuildWall(int tileX, int? gapTileY = null)
    {
        for (var tileY = 0; tileY < MapSize; tileY++)
        {
            if (tileY == gapTileY)
            {
                continue;
            }

            ref var tile = ref _mapFile.Chunks[0, 0].Tiles[(tileY * MapSize) + tileX];

            tile.Cell00 = BlockedCell;
            tile.Cell01 = BlockedCell;
        }

        _followController = CreateFollowController(isOnShip: false);
    }

    private void WalkToAnne()
    {
        _followController.Start(AnneId, "Anne");
        Update(10f);
        _isWalking = true;
    }

    private void LoseAnne()
    {
        WalkToAnne();
        _anne = null;
        Update(8f, PathInterval);
    }

    private void MoveAnne(float distance)
    {
        _anne = new FollowTarget(_anne.Position + new Vector2(distance, 0f), WalkVelocity, IsDead: false);
    }

    private void SeeAnneAt(Vector2 annePosition, Vector2 position)
    {
        _anne = new FollowTarget(annePosition, Vector2.Zero, IsDead: false);
        UpdateAt(position, TimeSpan.Zero);
    }

    private FollowStep Update(float distance, TimeSpan? elapsed = null)
    {
        return UpdateAt(AnnePosition - new Vector2(distance, 0f), elapsed);
    }

    private FollowStep UpdateAt(Vector2 position, TimeSpan? elapsed = null)
    {
        return _followController.Update(position, _isWalking, _canWalk, id => id == AnneId ? _anne : null,
            elapsed ?? Frame);
    }
}
