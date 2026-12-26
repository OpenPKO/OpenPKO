using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Client.Features.Characters.Movement;

public partial class CharacterMotion : Node
{
    private const int WaitingAction = 1;

    private const int RunAction = 5;

    private const float HalfTurn = 180f;

    private const float FullTurn = 360f;

    private const float PushSpeedScale = 0.95f;

    private const float LongArcDistance = 1f;

    private const float ShortArcHeight = 0.3f;

    private const float ShortArcAngularSpeed = 5f;

    private const float LongArcHeight = 0.5f;

    private const float LongArcAngularSpeed = 8f;

    private readonly Queue<Vector2> _points = new Queue<Vector2>();

    private Character _character = null!;

    private MapGrid _mapGrid = null!;

    private float _yaw;

    private float _targetYaw;

    private Vector2? _facePoint;

    private Action? _arrived;

    private float _arrivalYaw;

    private bool _isRunning;

    private Vector2I _tile;

    private bool _isPathOpen;

    private Vector2 _arcStart;

    private Vector2? _arcEnd;

    private float _arcHeight;

    private float _arcAngularSpeed;

    private float _arcAngle;

    private Vector2? _pushPoint;

    public float TurnRate { get; set; } = 600f;

    public float MovingTurnScale { get; set; } = 1f;

    public float Crossfade { get; set; } = 0.15f;

    public float RunReferenceSpeed { get; set; } = 4.8f;

    public Vector2 MapPosition { get; private set; }

    public float Speed { get; private set; }

    public float Yaw => _yaw;

    public float Rate { get; set; } = 1f;

    public IReadOnlyCollection<Vector2> RemainingPoints => _points;

    public bool IsMoving => _points.Count > 0;

    public bool IsWalkingOnto => _arrived != null;

    public bool IsTurning => _facePoint != null || _yaw != _targetYaw;

    public bool IsWalkDue { get; set; }

    public bool IsPathOpen
    {
        get => _isPathOpen;
        set
        {
            _isPathOpen = value;
            SetProcess(true);
        }
    }

    public float RemainingDistance
    {
        get
        {
            var distance = 0f;
            var from = MapPosition;

            foreach (var point in _points)
            {
                distance += from.DistanceTo(point);
                from = point;
            }

            return distance;
        }
    }

    private bool IsWalking => IsMoving || IsPathOpen || _arrived != null;

    private bool IsSettled => !IsWalking && !_isRunning && _yaw == _targetYaw && _facePoint == null && _arcEnd == null
                             && _pushPoint == null;

    public static CharacterMotion Create(Character character, MapGrid mapGrid)
    {
        var state = character.State;
        var motion = new CharacterMotion
        {
            Name = nameof(CharacterMotion),
            _character = character,
            _mapGrid = mapGrid,
            _yaw = state.Angle,
            _targetYaw = state.Angle,
            MapPosition = new Vector2(state.Position.X, state.Position.Y),
            Speed = state.MoveSpeed,
        };

        motion._tile = ToTile(motion.MapPosition);

        motion.Place();
        motion.SetProcess(false);

        return motion;
    }

    public override void _Process(double delta)
    {
        if (IsSettled)
        {
            SetProcess(false);

            return;
        }

        var seconds = (float)delta;

        AdvanceArc(seconds);
        AdvancePush(seconds);
        Advance(seconds);
        Turn(seconds);
        Arrive();
        Animate();
        Place();
        CheckTile();
    }

    public void Walk(IEnumerable<Vector2> points)
    {
        if (_character.IsDead)
        {
            return;
        }

        _points.Clear();
        _facePoint = null;
        _arrived = null;
        _pushPoint = null;
        SetProcess(true);

        Append(points);
    }

    public void WalkOnto(Vector2 point, float yaw, Action arrived)
    {
        if (_character.IsDead)
        {
            return;
        }

        Walk([point]);

        _arrivalYaw = Mathf.PosMod(yaw, FullTurn);
        _arrived = arrived;
    }

    public void Append(IEnumerable<Vector2> points)
    {
        if (_character.IsDead)
        {
            return;
        }

        foreach (var point in points)
        {
            _points.Enqueue(point);
        }

        SetProcess(true);
    }

    public void ArcTo(Vector2 end)
    {
        Stop();

        var isLong = MapPosition.DistanceTo(end) >= LongArcDistance;

        _arcStart = MapPosition;
        _arcEnd = end;
        _arcHeight = isLong ? LongArcHeight : ShortArcHeight;
        _arcAngularSpeed = isLong ? LongArcAngularSpeed : ShortArcAngularSpeed;
        _arcAngle = 0f;
        SetProcess(true);
    }

    public void PushTo(Vector2 point)
    {
        if (_arcEnd != null)
        {
            return;
        }

        _pushPoint = point;
        SetProcess(true);
    }

    public void Stop()
    {
        _points.Clear();
        _pushPoint = null;
        _facePoint = null;
        _arrived = null;
        IsPathOpen = false;
    }

    public void FaceToward(Vector2 point)
    {
        _facePoint = point;
        SetProcess(true);
    }

    public void TurnTo(float yaw)
    {
        _facePoint = null;
        _targetYaw = Mathf.PosMod(yaw, FullTurn);
        SetProcess(true);
    }

    public void ChangeSpeed(float speed)
    {
        Speed = speed;
        SetProcess(true);

        if (Speed <= 0f)
        {
            _points.Clear();
            IsPathOpen = false;
        }
        else if (_isRunning)
        {
            PlayRun();
        }
    }

    public void SnapTo(Vector2 position, float yaw)
    {
        _facePoint = null;
        _yaw = Mathf.PosMod(yaw, FullTurn);
        _targetYaw = _yaw;

        SnapTo(position);
    }

    public void SnapTo(Vector2 position)
    {
        _points.Clear();
        _arrived = null;
        _arcEnd = null;
        _pushPoint = null;
        SetProcess(true);

        MapPosition = position;

        Place();
        CheckTile();
    }

    public void Place()
    {
        _character.Position = MapSpace.ToWorld(MapPosition.X, MapPosition.Y, MeasureHeight());
        _character.Rotation = new Vector3(0f, MapSpace.ToWorldYaw(_yaw), 0f);
    }

    private static float MeasureYaw(Vector2 direction)
    {
        return Mathf.PosMod(HalfTurn - Mathf.RadToDeg(Mathf.Atan2(direction.X, direction.Y)), FullTurn);
    }

    private static float MeasureTurn(float from, float to)
    {
        return Mathf.PosMod(to - from + HalfTurn, FullTurn) - HalfTurn;
    }

    private static Vector2I ToTile(Vector2 mapPosition)
    {
        return new Vector2I(Mathf.FloorToInt(mapPosition.X), Mathf.FloorToInt(mapPosition.Y));
    }

    private void AdvanceArc(float seconds)
    {
        if (_arcEnd is not { } arcEnd)
        {
            return;
        }

        _arcAngle = Mathf.Min(_arcAngle + (_arcAngularSpeed * seconds), Mathf.Pi);

        if (_arcAngle < Mathf.Pi)
        {
            MapPosition = _arcStart.Lerp(arcEnd, (1f - Mathf.Cos(_arcAngle)) / 2f);
        }
        else
        {
            MapPosition = arcEnd;
            _arcEnd = null;
        }
    }

    private void AdvancePush(float seconds)
    {
        if (_pushPoint is not { } pushPoint)
        {
            return;
        }

        MapPosition = MapPosition.MoveToward(pushPoint, Speed / PushSpeedScale * seconds);

        if (MapPosition == pushPoint)
        {
            _pushPoint = null;
        }
    }

    private void Advance(float seconds)
    {
        var distance = Speed * Rate * seconds;

        while (_points.TryPeek(out var point))
        {
            var remaining = MapPosition.DistanceTo(point);

            if (remaining > 0f)
            {
                _targetYaw = MeasureYaw(point - MapPosition);
            }

            if (remaining > distance)
            {
                MapPosition = MapPosition.MoveToward(point, distance);

                return;
            }

            MapPosition = point;
            distance -= remaining;
            _points.Dequeue();
        }

        if (_arrived != null)
        {
            _targetYaw = _arrivalYaw;
        }

        if (_facePoint is { } facePoint)
        {
            _facePoint = null;

            if (facePoint != MapPosition)
            {
                _targetYaw = MeasureYaw(facePoint - MapPosition);
            }
        }
    }

    private void Turn(float seconds)
    {
        var turn = MeasureTurn(_yaw, _targetYaw);
        var step = TurnRate * (IsMoving ? MovingTurnScale : 1f) * seconds;

        _yaw = Mathf.Abs(turn) <= step ? _targetYaw : Mathf.PosMod(_yaw + (Mathf.Sign(turn) * step), FullTurn);
    }

    private void Arrive()
    {
        if (_arrived is not { } arrived || IsMoving || _yaw != _targetYaw)
        {
            return;
        }

        _arrived = null;
        _isRunning = false;

        arrived();
    }

    private void Animate()
    {
        if (IsWalking == _isRunning)
        {
            return;
        }

        _isRunning = IsWalking;

        if (_isRunning)
        {
            PlayRun();
        }
        else
        {
            _character.PlayAction(WaitingAction, PlayMode.Loop, Crossfade);
        }
    }

    private void PlayRun()
    {
        _character.PlayAction(RunAction, PlayMode.Loop, Crossfade, Speed / RunReferenceSpeed);
    }

    private void CheckTile()
    {
        var tile = ToTile(MapPosition);

        if (tile == _tile)
        {
            return;
        }

        _tile = tile;
        _character.CheckFightZone();
    }

    private float MeasureHeight()
    {
        if (_character.State.Posture is { } posture)
        {
            return posture.Height;
        }

        var entry = _character.Entry;
        var ground = entry.Movement.Terrain == MovementTerrain.Sea
            ? entry.Movement.SeaLevelOffset
            : _mapGrid.GroundHeightAt(MapPosition.X, MapPosition.Y);

        return ground + _character.HeightOffset + _character.RideHeight
               + (_arcEnd != null ? _arcHeight * Mathf.Sin(_arcAngle) : 0f);
    }
}
