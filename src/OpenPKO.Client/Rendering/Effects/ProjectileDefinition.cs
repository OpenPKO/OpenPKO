using System.Collections.Generic;
using OpenPKO.Contracts.Tables.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public class ProjectileDefinition(
    ProjectileMotion motion,
    float speed,
    IReadOnlyList<ModelEffectDefinition> modelEffects,
    IReadOnlyList<ParticleEffectDefinition>? particleEffects = null,
    ParticleEffectDefinition? result = null)
{
    public ProjectileMotion Motion { get; } = motion;

    public float Speed { get; } = speed;

    public IReadOnlyList<ModelEffectDefinition> ModelEffects { get; } = modelEffects;

    public IReadOnlyList<ParticleEffectDefinition> ParticleEffects { get; } = particleEffects ?? [];

    public ParticleEffectDefinition? Result { get; } = result;
}
