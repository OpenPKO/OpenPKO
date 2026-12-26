using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Characters.Movement;

public class PredictedMotion
{
    private const float NormalRate = 0.95f;

    private const float RateRisePerSecond = 0.15f;

    private const float RateFallPerSecond = 1.5f;

    private readonly Character _character;

    private readonly CharacterMotion _motion;

    private readonly IServerConnection _connection;

    private readonly Pathfinder _pathfinder;

    private readonly uint _worldId;

    private readonly string _name;

    private Vector2 _serverPosition;

    private Vector2 _target;

    private Vector2? _returnPoint;

    private float _targetRate = NormalRate;

    private float _answerCountdown;

    private bool _isAwaitingServerEnd;

    private bool _isStopSent;

    private bool _isSendPending;

    private bool _isAttacking;

    private bool _isFighting;

    private AttackRequest? _pendingAttack;

    private PathMode _pathMode;

    public PredictedMotion(Character character, IServerConnection connection, Pathfinder pathfinder,
        float movingTurnScale = 0.75f)
    {
        _character = character;
        _motion = character.Motion;
        _connection = connection;
        _pathfinder = pathfinder;
        _worldId = character.State.WorldId;
        _name = character.State.Name;
        _serverPosition = _motion.MapPosition;
        _target = _motion.MapPosition;

        _motion.MovingTurnScale = movingTurnScale;
    }

    public event Action<MoveStates>? AttackWalkEnded;

    public Character Character => _character;

    public float SnapDistance { get; set; } = 20f;

    public float MinimumPathLengthGap { get; set; } = 10f;

    public float PathLengthGapTime { get; set; } = 2f;

    public float AnswerTimeout { get; set; } = 3f;

    public float MinimumRate { get; set; } = 0.85f;

    public float MaximumRate { get; set; } = 10.3f;

    public float ServerArrivalDistance { get; set; } = 0.8f;

    public float PreMoveTime { get; set; } = 0.5f;

    public bool IsMoving => _motion.IsMoving || _isAwaitingServerEnd || _isSendPending;

    public bool IsAttacking => _isAttacking || PendingAttack != null;

    public float LeadTime { get; set; } = 1f;

    public Vector2? WalkTarget => IsMoving && !IsAttacking ? _target : null;

    public bool CanMove => _motion.Speed > 0f && !_character.IsDead;

    private AttackRequest? PendingAttack
    {
        get => _pendingAttack;
        set
        {
            _pendingAttack = value;
            _motion.IsWalkDue = value != null;
        }
    }

    public void MoveTo(Vector2 target)
    {
        if (!CanMove)
        {
            return;
        }

        _pathMode = PathMode.Search;

        SnapBackIfDrifted();
        StartMove(target);
    }

    public void MoveOnCompletePath(Vector2 target)
    {
        if (!CanMove)
        {
            return;
        }

        _pathMode = PathMode.CompleteSearch;

        SnapBackIfDrifted();
        StartMove(target);
    }

    public void MoveOnCompletePathInWindow(Vector2 target)
    {
        if (!CanMove)
        {
            return;
        }

        _pathMode = PathMode.CompleteWindowSearch;

        SnapBackIfDrifted();
        StartMove(target);
    }

    public void RunToward(Vector2 point)
    {
        if (!CanMove)
        {
            return;
        }

        _pathMode = PathMode.StraightLine;

        SnapBackIfDrifted();

        var position = _motion.MapPosition;
        var leadDistance = (_motion.Speed * LeadTime) + position.DistanceTo(_serverPosition);
        var offset = point - position;

        StartMove(offset.Length() < leadDistance ? position + (offset.Normalized() * leadDistance) : point);
    }

    public void MoveToAttack(Character target, int skillId, float range)
    {
        var targetPosition = target == _character
            ? (Vector2?)null
            : target.Motion.RemainingPoints.LastOrDefault(target.Motion.MapPosition);

        RequestAttack(new AttackRequest(targetPosition, target.State.WorldId, target.State.Handle, skillId, range,
            IsOnGround: false));
    }

    public void MoveToAttack(Vector2 groundPoint, int skillId, float range)
    {
        RequestAttack(new AttackRequest(groundPoint, _worldId, 0, skillId, range, IsOnGround: true));
    }

    public bool IsInRange(Vector2 point, float range)
    {
        return _pathfinder.FindPath(_serverPosition, point)[^1].DistanceTo(point) <= range;
    }

    public Vector2[] FindAttackPath(Vector2 target, float range)
    {
        return AttackRange.CutPath(_pathfinder.FindPath(_motion.MapPosition, target), target, range);
    }

    public void CastAtServerPosition(int skillId)
    {
        RequestAttack(new AttackRequest(null, _worldId, 0, skillId, 0f, IsOnGround: true));
    }

    public void EndAttack()
    {
        if (_isAttacking)
        {
            AcceptServerEnd(MoveStates.None);
        }
    }

    public void ReturnTo(Vector2 point)
    {
        _returnPoint = point;
        _motion.Walk([point]);
    }

    public void ChangeSpeed(float speed)
    {
        _motion.ChangeSpeed(speed);

        if (speed <= 0f)
        {
            _isSendPending = false;
            PendingAttack = null;
        }
    }

    public void Halt()
    {
        _isSendPending = false;
        PendingAttack = null;
        _motion.Stop();
        _target = _motion.MapPosition;
    }

    public void Stop()
    {
        _isSendPending = false;
        PendingAttack = null;

        if (_isAwaitingServerEnd && !_isStopSent)
        {
            SendStop();
        }
    }

    public void Process(double delta)
    {
        var seconds = (float)delta;

        EaseRate(seconds);

        if (!_motion.IsMoving)
        {
            _returnPoint = null;
        }

        if (!_isAwaitingServerEnd || (_isFighting && !_isStopSent))
        {
            return;
        }

        _answerCountdown -= seconds;

        if (_answerCountdown <= 0f)
        {
            AbandonMove("the server did not answer the move");
        }
    }

    public void Correct(System.Numerics.Vector2 serverPosition, MoveStates moveState)
    {
        _serverPosition = ToMapPoint(serverPosition);

        var isAttackWalkEnd = _isAttacking && moveState != MoveStates.None;

        if (!_isStopSent)
        {
            _answerCountdown = AnswerTimeout;
        }

        if ((moveState & (MoveStates.Block | MoveStates.CannotMove)) != 0)
        {
            AbandonMove($"the server ended the move with {moveState}");
        }
        else
        {
            if (SnapBackIfDrifted())
            {
                _motion.Walk(FindPath(_serverPosition, _target).Skip(1));
            }

            if (_isAttacking && (moveState & (MoveStates.InRange | MoveStates.Cancel)) == MoveStates.InRange)
            {
                _isFighting = true;

                if (!_isSendPending)
                {
                    WalkToServerStop();
                }
            }
            else if (moveState != MoveStates.None)
            {
                AcceptServerEnd(moveState);
            }
        }

        RefreshTargetRate();

        if (isAttackWalkEnd)
        {
            AttackWalkEnded?.Invoke(moveState);
        }
    }

    public void RecoverFromFailedAction(ActionFailureReason reason)
    {
        AbandonMove($"the server refused the action ({reason})");
    }

    private static float MeasureLength(IReadOnlyList<Vector2> path)
    {
        var length = 0f;

        for (var point = 1; point < path.Count; point++)
        {
            length += path[point - 1].DistanceTo(path[point]);
        }

        return length;
    }

    private static Vector2 ToMapPoint(System.Numerics.Vector2 contractPoint)
    {
        return new Vector2(contractPoint.X, contractPoint.Y);
    }

    private static System.Numerics.Vector2 ToContractPoint(Vector2 mapPoint)
    {
        return new System.Numerics.Vector2(mapPoint.X, mapPoint.Y);
    }

    private void RequestAttack(AttackRequest attack)
    {
        if (_character.IsDead)
        {
            return;
        }

        _pathMode = PathMode.Search;

        _motion.Stop();
        _target = _motion.MapPosition;

        if (!_isAwaitingServerEnd)
        {
            SendAttack(attack);

            return;
        }

        PendingAttack = attack;
        _isSendPending = true;

        if (!_isStopSent)
        {
            SendStop();
        }
    }

    private Vector2[] FindPath(Vector2 start, Vector2 target)
    {
        return _pathMode switch
        {
            PathMode.StraightLine => _pathfinder.FindStraightLine(start, target),
            PathMode.CompleteSearch => _pathfinder.FindCompletePath(start, target),
            PathMode.CompleteWindowSearch => _pathfinder.FindCompletePathInWindow(start, target),
            _ => _pathfinder.FindPath(start, target)
        };
    }

    private void StartMove(Vector2 target)
    {
        PendingAttack = null;

        var localPath = FindPath(_returnPoint ?? _motion.MapPosition, target);

        if (localPath.Length < 2)
        {
            return;
        }

        _target = localPath[^1];
        _motion.Walk(_returnPoint != null ? localPath : localPath.Skip(1));
        _returnPoint = null;

        if (!_isAwaitingServerEnd)
        {
            SendMove();

            return;
        }

        _isSendPending = true;

        if (!_isStopSent)
        {
            SendStop();
        }

        RefreshTargetRate();
    }

    private void SendStop()
    {
        _isStopSent = true;
        _answerCountdown = AnswerTimeout;

        _connection.Send(new StopMoveCommand());
    }

    private void SendMove()
    {
        var serverPath = FindPath(_serverPosition, _target);

        _isSendPending = false;

        if (serverPath.Length < 2)
        {
            RefreshTargetRate(serverPath);

            return;
        }

        _connection.Send(new MoveCommand(_worldId, serverPath.Select(ToContractPoint).ToArray()));

        if (serverPath[^1] != _target)
        {
            _target = serverPath[^1];
            _motion.Walk(FindPath(_motion.MapPosition, _target).Skip(1));
        }

        _isAwaitingServerEnd = true;
        _answerCountdown = AnswerTimeout;

        if (Mathf.Abs(_motion.RemainingDistance - MeasureLength(serverPath)) <= MeasurePathLengthGap())
        {
            RefreshTargetRate(serverPath);

            return;
        }

        SnapToServer("its path and the server path differ too much in length");

        _motion.Walk(serverPath.Skip(1));
        _motion.Rate = NormalRate;
        _targetRate = NormalRate;
    }

    private void SendAttack(AttackRequest attack)
    {
        PendingAttack = null;
        _isSendPending = false;

        var target = attack.Target ?? _serverPosition;
        var serverPath = attack.Target == null ? [_serverPosition, _serverPosition] : FindPath(_serverPosition, target);

        if (serverPath.Length < 2)
        {
            serverPath = [_serverPosition, target];
        }

        var path = serverPath.Select(ToContractPoint).ToArray();

        _connection.Send(attack.IsOnGround
            ? new CastSkillOnGroundCommand(_worldId, path, attack.SkillId, ToContractPoint(target))
            : new CastSkillCommand(_worldId, path, attack.SkillId, attack.TargetId, attack.TargetHandle));

        var localPath = AttackRange.CutPath(serverPath, target, attack.Range);

        _target = localPath[^1];
        _motion.Walk(localPath.Skip(1));

        _isAwaitingServerEnd = true;
        _isAttacking = true;
        _isFighting = false;
        _answerCountdown = AnswerTimeout;

        RefreshTargetRate(localPath);
    }

    private void WalkToServerStop()
    {
        if (!_motion.IsMoving && _motion.MapPosition.DistanceTo(_serverPosition) <= ServerArrivalDistance)
        {
            return;
        }

        _target = _serverPosition;
        _motion.Walk(FindPath(_motion.MapPosition, _target).Skip(1));
    }

    private void SendPending()
    {
        if (PendingAttack is { } attack)
        {
            SendAttack(attack);
        }
        else
        {
            SendMove();
        }
    }

    private void AcceptServerEnd(MoveStates moveState)
    {
        _isAwaitingServerEnd = false;
        _isStopSent = false;
        _isAttacking = false;
        _isFighting = false;

        if (_isSendPending)
        {
            SendPending();
        }
        else if ((moveState & MoveStates.Cancel) != 0)
        {
            _target = _serverPosition;
            _motion.Walk([_target]);
        }
    }

    private void AbandonMove(string reason)
    {
        _isAwaitingServerEnd = false;
        _isStopSent = false;
        _isAttacking = false;
        _isFighting = false;

        SnapToServer(reason);

        if (!_isSendPending)
        {
            _target = _serverPosition;
            _targetRate = NormalRate;

            return;
        }

        _isSendPending = false;

        if (PendingAttack is { } attack)
        {
            SendAttack(attack);
        }
        else
        {
            StartMove(_target);
        }
    }

    private void RefreshTargetRate(Vector2[]? serverPath = null)
    {
        if (_serverPosition.DistanceTo(_target) <= ServerArrivalDistance)
        {
            _targetRate = NormalRate;

            return;
        }

        serverPath ??= FindPath(_serverPosition, _target);

        _targetRate = MeasureRate(_motion.RemainingDistance, MeasureLength(serverPath));
    }

    private void EaseRate(float seconds)
    {
        _motion.Rate = _motion.Rate > _targetRate
            ? Mathf.Max(_motion.Rate - (RateFallPerSecond * seconds), _targetRate)
            : Mathf.Min(_motion.Rate + (RateRisePerSecond * seconds), _targetRate);
    }

    private float MeasureRate(float localLength, float serverLength)
    {
        return serverLength > 0f
            ? Mathf.Clamp(localLength / serverLength / NormalRate, MinimumRate, MaximumRate)
            : NormalRate;
    }

    private float MeasurePathLengthGap()
    {
        return Mathf.Max(MinimumPathLengthGap, _motion.Speed * (PathLengthGapTime + PreMoveTime));
    }

    private bool SnapBackIfDrifted()
    {
        if (_motion.MapPosition.DistanceTo(_serverPosition) <= SnapDistance)
        {
            return false;
        }

        SnapToServer("it drifted too far from the server");

        return true;
    }

    private void SnapToServer(string reason)
    {
        Log.Info($"{_name} snapped {_motion.MapPosition.DistanceTo(_serverPosition):0.00} m back to the server "
                 + $"position, because {reason}");

        _motion.SnapTo(_serverPosition);
    }

    private record AttackRequest(Vector2? Target, uint TargetId, int TargetHandle, int SkillId, float Range,
        bool IsOnGround);
}
