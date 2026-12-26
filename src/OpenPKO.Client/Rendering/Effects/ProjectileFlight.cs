using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Contracts.Tables.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public class ProjectileFlight
{
    private const float MaxHomingStep = 1.5f;

    private const float HomingHitDistance = 1f;

    private const float HomingTargetHeight = 1f;

    private const float TargetHitDistance = 0.5f;

    private const float AfterimageSpacing = 0.5f;

    private const float AfterimageInterval = 0.6f;

    private const float AfterimageScale = 3f;

    private const float ArcTimeLimit = 10f;

    private readonly ProjectileDefinition _projectile;

    private readonly float _speed;

    private readonly float _delay;

    private readonly Func<DrawKey, EffectBatch> _findBatch;

    private readonly ModelEffectPlayback[] _modelEffects;

    private readonly bool[] _isModelEffectPlaying;

    private readonly ParticleEffectPlayback[] _particleEffects;

    private Vector3[] _positions;

    private float[] _alphas;

    private Transform3D[] _emitters;

    private readonly Vector3 _start;

    private readonly Vector3 _aimPoint;

    private readonly float _distance;

    private readonly Vector3 _arcCentre;

    private readonly float _arcRadius;

    private ParticleEffectPlayback? _result;

    private FlightState _state;

    private Vector3 _position;

    private Vector3 _direction;

    private Vector3 _trackedTarget;

    private float _trackedTargetDistanceSquared;

    private Basis _basis;

    private float _travel;

    private float _waited;

    private float _firstModelEffectScale = 1;

    private int _afterimageCount = 1;

    private float _afterimageTime;

    public ProjectileFlight(ProjectileDefinition projectile, Vector3 start, Vector3 target, float? speed,
        float? distance, float delay, IRandomSource random, Func<DrawKey, EffectBatch> findBatch)
    {
        _projectile = projectile;
        _speed = speed ?? projectile.Speed;
        _delay = delay;
        _findBatch = findBatch;

        var instanceCount = projectile.Motion == ProjectileMotion.Afterimage ? _afterimageCount + 1 : 1;

        _modelEffects = projectile.ModelEffects
            .Select(modelEffect => new ModelEffectPlayback(modelEffect,
                loops: projectile.Motion != ProjectileMotion.DirectionLight, instanceCount, findBatch))
            .ToArray();
        _isModelEffectPlaying = Enumerable.Repeat(true, _modelEffects.Length).ToArray();
        _particleEffects = projectile.ParticleEffects
            .Select(particleEffect => new ParticleEffectPlayback(particleEffect, loops: true, start, random,
                findBatch))
            .ToArray();
        _positions = new Vector3[instanceCount];
        _alphas = new float[instanceCount];
        _emitters = new Transform3D[instanceCount];

        var toTarget = target - start;
        var length = toTarget.Length();

        _start = start;
        _position = start;
        _trackedTarget = target;
        _trackedTargetDistanceSquared = toTarget.LengthSquared();
        _arcCentre = start + (toTarget.Normalized() * (length / 2)) + (Vector3.Down * (length / 2));
        _arcRadius = (start - _arcCentre).Length();
        _aimPoint = projectile.Motion == ProjectileMotion.DirectionLight
            ? new Vector3(target.X, start.Y, target.Z)
            : target;
        _distance = projectile.Motion == ProjectileMotion.Distance && distance is > 0 and var fixedDistance
            ? fixedDistance
            : (_aimPoint - start).Length();
        _direction = (_aimPoint - start).Normalized();
        _basis = Orient(_direction);
    }

    public bool IsFlying => _state == FlightState.Flying;

    private readonly record struct FlightStep(float Delta, Basis Board, IRandomSource Random, ITerrain? Terrain);

    private enum FlightState
    {
        Flying,
        Stopped,
        Ended,
    }

    private static Basis Orient(Vector3 direction)
    {
        var pitch = direction.Y == 0 ? 0 : Mathf.Asin(Mathf.Clamp(direction.Y, -1, 1));
        var horizontal = new Vector2(direction.X, direction.Z).Length();
        var yaw = horizontal == 0
            ? 0
            : Mathf.Acos(Mathf.Clamp(direction.Z / horizontal, -1, 1)) * (direction.X >= 0 ? 1 : -1);

        return new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, -pitch);
    }

    public bool Step(float delta, in Basis board, IRandomSource random, ITerrain? terrain, Vector3? homingTarget,
        float age, bool isGroupMember)
    {
        if (_state == FlightState.Ended)
        {
            return false;
        }

        if (_state == FlightState.Stopped)
        {
            if (_result != null
                && !_result.Step(delta, new Transform3D(Basis.Identity, _position), board, random, terrain))
            {
                _state = FlightState.Ended;
            }

            return _state != FlightState.Ended;
        }

        if (_waited < _delay)
        {
            _waited += delta;

            if (_waited < _delay)
            {
                return true;
            }
        }
        else
        {
            for (var i = 0; i < _modelEffects.Length; i++)
            {
                _isModelEffectPlaying[i] = _isModelEffectPlaying[i] && _modelEffects[i].Advance(delta);
            }
        }

        var step = new FlightStep(delta, board, random, terrain);

        switch (_projectile.Motion)
        {
            case ProjectileMotion.Drop:
                MoveStraight(step, hitsGround: true);
                break;
            case ProjectileMotion.Fly:
                MoveStraight(step, hitsGround: false);
                break;
            case ProjectileMotion.Homing:
                MoveHoming(step, homingTarget);
                break;
            case ProjectileMotion.Afterimage:
                MoveWithAfterimages(step);
                break;
            case ProjectileMotion.Arc:
                MoveOnArc(step, age, isGroupMember);
                break;
            case ProjectileMotion.DirectionLight:
                ShowDirectionLight();
                break;
            case ProjectileMotion.Distance:
                MoveDistance(step);
                break;
        }

        return _state != FlightState.Ended;
    }

    public bool IsInShowArea(Vector3 centre, float size)
    {
        var half = size / 2;

        return _state != FlightState.Ended
               && Mathf.Abs(_position.X - centre.X) <= half
               && Mathf.Abs(_position.Z - centre.Z) <= half;
    }

    public void StartResult(IRandomSource random)
    {
        if (_state == FlightState.Stopped && _result == null)
        {
            _result = new ParticleEffectPlayback(_projectile.Result!, loops: false, _position, random, _findBatch)
            {
                Direction = Orient(_direction),
            };
        }
    }

    public void ReserveAfterimages()
    {
        var instanceCount = _afterimageCount + 1;

        if (_projectile.Motion != ProjectileMotion.Afterimage || instanceCount <= _positions.Length)
        {
            return;
        }

        foreach (var modelEffect in _modelEffects)
        {
            modelEffect.Reserve(instanceCount - _positions.Length);
        }

        Array.Resize(ref _positions, instanceCount);
        Array.Resize(ref _alphas, instanceCount);
        Array.Resize(ref _emitters, instanceCount);
    }

    public void MoveHits(List<HitEffectEvent> hits)
    {
        foreach (var particleEffect in _particleEffects)
        {
            particleEffect.MoveHits(hits);
        }

        _result?.MoveHits(hits);
    }

    public void MergeBounds()
    {
        foreach (var modelEffect in _modelEffects)
        {
            modelEffect.MergeBounds();
        }

        foreach (var particleEffect in _particleEffects)
        {
            particleEffect.MergeBounds();
        }

        _result?.MergeBounds();
    }

    public void Release()
    {
        foreach (var modelEffect in _modelEffects)
        {
            modelEffect.Release();
        }

        foreach (var particleEffect in _particleEffects)
        {
            particleEffect.Release();
        }

        _result?.Release();
    }

    private void MoveStraight(in FlightStep step, bool hitsGround)
    {
        Draw(step);

        var move = _speed * step.Delta;

        _travel += move;

        if (_travel > _distance)
        {
            _position = _trackedTarget;
            Stop();

            return;
        }

        _position += _direction * move;

        if (hitsGround && IsUnderGround(step.Terrain))
        {
            Stop();
        }
    }

    private void MoveHoming(in FlightStep step, Vector3? homingTarget)
    {
        Draw(step);

        var move = _speed * step.Delta;

        if (_distance < HomingHitDistance || move * move > _trackedTargetDistanceSquared)
        {
            _position = _trackedTarget;
            Stop();

            return;
        }

        move = Mathf.Min(move, MaxHomingStep);
        _position += _direction * move;

        if (IsWithin(_position, _trackedTarget, HomingHitDistance) || IsUnderGround(step.Terrain))
        {
            Stop();

            return;
        }

        var target = homingTarget is { } followed ? followed + (Vector3.Up * HomingTargetHeight) : _trackedTarget;

        if (IsWithin(target, _trackedTarget, HomingHitDistance))
        {
            return;
        }

        _basis = Orient((target - _position).Normalized());

        var targetMove = target - _trackedTarget;

        _position += targetMove.Normalized() * (targetMove.LengthSquared() / _trackedTargetDistanceSquared * move);
        _trackedTarget = target;

        var toTarget = target - _position;

        _trackedTargetDistanceSquared = toTarget.LengthSquared();
        _direction = toTarget.Normalized();
    }

    private void MoveWithAfterimages(in FlightStep step)
    {
        Draw(step);

        if (IsWithin(_position, _aimPoint, TargetHitDistance))
        {
            Stop();

            return;
        }

        _position += _direction * (_speed * step.Delta);

        if (IsUnderGround(step.Terrain))
        {
            _position = _trackedTarget;
            Stop();

            return;
        }

        var count = _afterimageCount;

        for (var i = 0; i < count; i++)
        {
            _positions[i] = _position - (_direction * (AfterimageSpacing * (i + 1)));
            _alphas[i] = 1 - ((i + 1) / (float)_afterimageCount);
        }

        DrawModelEffects(count);
        _firstModelEffectScale = AfterimageScale;
        _afterimageTime += step.Delta;

        if (_afterimageTime > AfterimageInterval)
        {
            _afterimageTime = 0;
            _afterimageCount++;
        }
    }

    private void MoveOnArc(in FlightStep step, float age, bool isGroupMember)
    {
        if (!isGroupMember && age > ArcTimeLimit)
        {
            Stop();

            return;
        }

        Draw(step);

        _travel += _speed * step.Delta;

        var point = _start + (_direction * _travel);

        _position = _arcCentre + ((point - _arcCentre).Normalized() * _arcRadius);

        if (IsWithin(_position, _aimPoint, TargetHitDistance))
        {
            Stop();
        }
    }

    private void ShowDirectionLight()
    {
        _position = _start;
        SetSingleInstance();
        DrawModelEffects(1);

        if (Array.IndexOf(_isModelEffectPlaying, true) < 0)
        {
            Stop();
        }
    }

    private void MoveDistance(in FlightStep step)
    {
        Draw(step);

        var move = _speed * step.Delta;

        _travel += move;
        _position += _direction * move;

        if (_travel > _distance)
        {
            Stop();
        }
    }

    private void Draw(in FlightStep step)
    {
        SetSingleInstance();
        DrawModelEffects(1);

        var emitter = new Transform3D(Basis.Identity, _position);

        foreach (var particleEffect in _particleEffects)
        {
            particleEffect.Step(step.Delta, emitter, step.Board, step.Random, step.Terrain);
        }
    }

    private void SetSingleInstance()
    {
        _positions[0] = _position;
        _alphas[0] = 1;
    }

    private void DrawModelEffects(int count)
    {
        for (var i = 0; i < _modelEffects.Length; i++)
        {
            if (!_isModelEffectPlaying[i])
            {
                continue;
            }

            var basis = i == 0 ? _basis.Scaled(Vector3.One * _firstModelEffectScale) : _basis;

            for (var j = 0; j < count; j++)
            {
                _emitters[j] = new Transform3D(basis, _positions[j]);
            }

            _modelEffects[i].Emit(new ReadOnlySpan<Transform3D>(_emitters, 0, count),
                new ReadOnlySpan<float>(_alphas, 0, count));
        }
    }

    private void Stop()
    {
        _state = _projectile.Result != null ? FlightState.Stopped : FlightState.Ended;
    }

    private bool IsUnderGround(ITerrain? terrain)
    {
        return _position.Y < (terrain?.GroundHeightAt(_position.X, _position.Z) ?? 0);
    }

    private static bool IsWithin(Vector3 point, Vector3 target, float distance)
    {
        return Mathf.Abs(point.X - target.X) < distance && Mathf.Abs(point.Z - target.Z) < distance;
    }
}
