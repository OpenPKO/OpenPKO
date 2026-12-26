using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Contracts.Tables.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public class ProjectilePlayback : EffectPlayback
{
    public const float DefaultFanAngle = 0.75f;

    private const float SequenceInterval = 0.2f;

    private readonly ProjectileFlight[] _flights;

    private readonly bool _isGroup;

    private float _age;

    public ProjectilePlayback(IReadOnlyList<ProjectileDefinition> projectiles, ProjectileEmission? emission,
        Vector3 start, Vector3 target, float? speed, float? distance, float fanAngle, IRandomSource random,
        Func<DrawKey, EffectBatch> findBatch)
    {
        _isGroup = emission != null;
        _flights = new ProjectileFlight[projectiles.Count];

        if (emission == ProjectileEmission.Fan)
        {
            var end = new Vector3(target.X, start.Y, target.Z);
            var toEnd = end - start;
            var turnStep = projectiles.Count > 1 ? fanAngle / (projectiles.Count - 1) : 0;

            for (var i = 0; i < _flights.Length; i++)
            {
                var turned = projectiles.Count > 1
                    ? new Basis(Vector3.Up, (fanAngle / 2) - (turnStep * i)) * toEnd
                    : toEnd;

                _flights[i] = new ProjectileFlight(projectiles[i], start, start + turned, speed, distance, 0, random,
                    findBatch);
            }

            return;
        }

        for (var i = 0; i < _flights.Length; i++)
        {
            _flights[i] = new ProjectileFlight(projectiles[i], start, target, speed, distance, i * SequenceInterval,
                random, findBatch);
        }
    }

    public Vector3? TargetPosition { get; set; }

    public bool HasLanded => Array.TrueForAll(_flights, flight => !flight.IsFlying);

    public override bool Step(float delta, in Transform3D emitter, in Basis board, IRandomSource random,
        ITerrain? terrain)
    {
        _age += delta;

        var isPlaying = false;

        foreach (var flight in _flights)
        {
            isPlaying |= flight.Step(delta, board, random, terrain, TargetPosition, _age, _isGroup);
        }

        return isPlaying;
    }

    public bool IsInShowArea(Vector3 centre, float size)
    {
        foreach (var flight in _flights)
        {
            if (flight.IsInShowArea(centre, size))
            {
                return true;
            }
        }

        return false;
    }

    public void FinishStep(IRandomSource random)
    {
        foreach (var flight in _flights)
        {
            flight.StartResult(random);
            flight.ReserveAfterimages();
        }
    }

    public override void MoveHits(List<HitEffectEvent> hits)
    {
        foreach (var flight in _flights)
        {
            flight.MoveHits(hits);
        }
    }

    public override void MergeBounds()
    {
        foreach (var flight in _flights)
        {
            flight.MergeBounds();
        }
    }

    public override void Release()
    {
        foreach (var flight in _flights)
        {
            flight.Release();
        }
    }
}
