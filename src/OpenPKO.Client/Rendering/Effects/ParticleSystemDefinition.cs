using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Contracts.Assets.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public record ParticleSystemDefinition
{
    public ParticleSystemDefinition(DrawKey drawKey, IReadOnlyList<ParticleKey> overLife)
    {
        DrawKey = drawKey;
        Billboard = drawKey.Billboard;
        OverLife = overLife.ToArray();
    }

    public ParticleSystemDefinition(ModelEffectDefinition modelEffect, bool billboard,
        IReadOnlyList<ParticleKey> overLife)
    {
        ModelEffect = modelEffect;
        Billboard = billboard;
        OverLife = overLife.ToArray();
    }

    public DrawKey? DrawKey { get; }

    public ModelEffectDefinition? ModelEffect { get; }

    public bool Billboard { get; }

    public IReadOnlyList<ParticleKey> OverLife { get; init; }

    public int ParticleCount { get; init; } = 1;

    public Vector3 Offset { get; init; }

    public float Delay { get; init; }

    public float PlayTime { get; init; }

    public bool EndsWithModelEffect { get; init; }

    public StopBehavior StopBehavior { get; init; }

    public string? HitEffect { get; init; }

    public bool AlignToVelocity { get; init; }

    public bool BindsToDummy { get; init; }

    public bool HasModelDirection { get; init; }

    public bool BindsAtSpawn { get; init; }

    public SpawnKind SpawnKind { get; init; }

    public float SpawnInterval { get; init; }

    public float SpawnDuration { get; init; }

    public bool SpawnAtStart { get; init; }

    public OriginKind OriginKind { get; init; }

    public Vector3 BoxSize { get; init; }

    public float RingRadius { get; init; }

    public VelocityKind? VelocityKind { get; init; }

    public float Speed { get; init; }

    public Vector3 Direction { get; init; }

    public bool RandomSigns { get; init; }

    public int VelocityRangeDivisor { get; init; } = 1;

    public MotionKind MotionKind { get; init; }

    public Vector3 Acceleration { get; init; }

    public Vector3? Jitter { get; init; }

    public float OrbitSpeed { get; init; }

    public IReadOnlyList<Vector3> PathPoints { get; init; } = [];

    public float PathSpeed { get; init; }

    public EndKind? EndKind { get; init; }

    public float EndDistance { get; init; }

    public float Life { get; init; } = 1;

    public int RangeDivisor { get; init; } = 1;

    public bool LifeLoops { get; init; }
}
