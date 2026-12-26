using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace OpenPKO.Client.Features.Characters.Movement;

public class FollowController(Pathfinder pathfinder, bool isOnShip)
{
    private readonly List<Vector2> _trail = [];

    private Vector2? _lastKnownPoint;

    private string _targetName = string.Empty;

    private FollowTarget? _lastTarget;

    private TimeSpan _pathCountdown;

    private TimeSpan _returnCountdown;

    public float WalkStopDistance { get; set; } = 1f;

    public float WalkRestartDistance { get; set; } = 2f;

    public float ShipStopDistance { get; set; } = 6f;

    public float ShipRestartDistance { get; set; } = 7f;

    public TimeSpan PathInterval { get; set; } = TimeSpan.FromMilliseconds(500);

    public TimeSpan ReturnWait { get; set; } = TimeSpan.FromSeconds(5);

    public float TrailReach { get; set; } = 24f;

    public int MaximumTrailPointCount { get; set; } = 128;

    public float LeadTime { get; set; } = 1f;

    public uint? TargetId { get; private set; }

    private float StopDistance => isOnShip ? ShipStopDistance : WalkStopDistance;

    private float RestartDistance => isOnShip ? ShipRestartDistance : WalkRestartDistance;

    public void Start(uint targetId, string targetName)
    {
        TargetId = targetId;
        _targetName = targetName;
        _lastTarget = null;
        _pathCountdown = TimeSpan.Zero;
        _returnCountdown = ReturnWait;
        _lastKnownPoint = null;
        _trail.Clear();
    }

    public void Cancel()
    {
        TargetId = null;
    }

    public FollowStep Update(Vector2 position, bool isWalking, bool canWalk, Func<uint, FollowTarget?> findTarget,
        TimeSpan elapsed)
    {
        if (TargetId is not { } targetId)
        {
            return FollowStep.None;
        }

        var target = findTarget(targetId);

        if (target is { IsDead: true })
        {
            Cancel();

            return new FollowStep(StopsWalk: true);
        }

        if (target != null)
        {
            RecordPoint(target.Position);
            _returnCountdown = ReturnWait;
        }

        DropPassedPoints(position);

        _pathCountdown -= elapsed;

        if (!canWalk)
        {
            return FollowStep.None;
        }

        if (target == null && _lastTarget == null && !isWalking)
        {
            _returnCountdown -= elapsed;

            if (_returnCountdown <= TimeSpan.Zero)
            {
                Cancel();

                return new FollowStep(LostName: _targetName);
            }
        }

        if (_pathCountdown > TimeSpan.Zero || (isWalking ? target == _lastTarget : IsClose(position, target)))
        {
            return FollowStep.None;
        }

        _lastTarget = target;
        _pathCountdown = PathInterval;

        return target != null ? WalkToTarget(position, target) : WalkToLastSeenPosition(position);
    }

    private bool IsClose(Vector2 position, FollowTarget? target)
    {
        return target != null && position.DistanceTo(target.Position) <= RestartDistance;
    }

    private FollowStep WalkToTarget(Vector2 position, FollowTarget target)
    {
        var walkPoint = FindWalkPoint(position, target);
        var isAtStop = !target.IsMoving && position.DistanceTo(target.Position) <= StopDistance;

        if (isAtStop || Pathfinder.ToCell(walkPoint) == Pathfinder.ToCell(position))
        {
            return new FollowStep(StopsWalk: true);
        }

        return new FollowStep(pathfinder.FindFirstReachablePoint(position,
            [walkPoint, .. ListTrailPointsInReach(position)]));
    }

    private Vector2 FindWalkPoint(Vector2 position, FollowTarget target)
    {
        var offset = target.IsMoving
            ? target.Velocity * LeadTime
            : (position - target.Position).Normalized() * StopDistance;

        return ClipToWalkableGround(target.Position, target.Position + offset);
    }

    private Vector2 ClipToWalkableGround(Vector2 start, Vector2 end)
    {
        var lastWalkablePoint = pathfinder.FindStraightLine(start, end)[^1];

        return Pathfinder.ToCell(lastWalkablePoint) == Pathfinder.ToCell(end) ? end : lastWalkablePoint;
    }

    private FollowStep WalkToLastSeenPosition(Vector2 position)
    {
        return new FollowStep(pathfinder.FindFirstReachablePoint(position, [.. ListTrailPointsInReach(position)]));
    }

    private void RecordPoint(Vector2 point)
    {
        if (point == _lastKnownPoint)
        {
            return;
        }

        _lastKnownPoint = point;
        _trail.Add(point);

        if (_trail.Count > MaximumTrailPointCount)
        {
            _trail.RemoveAt(0);
        }
    }

    private void DropPassedPoints(Vector2 position)
    {
        _trail.RemoveRange(0, _trail.FindLastIndex(point => HasPassed(position, point)) + 1);
    }

    private bool HasPassed(Vector2 position, Vector2 point)
    {
        return Pathfinder.IsNear(position, point)
               && Pathfinder.ToCell(pathfinder.FindStraightLine(position, point)[^1]) == Pathfinder.ToCell(point);
    }

    private IEnumerable<Vector2> ListTrailPointsInReach(Vector2 position)
    {
        return _trail.AsEnumerable().Reverse().Where(point => position.DistanceTo(point) <= TrailReach);
    }
}
