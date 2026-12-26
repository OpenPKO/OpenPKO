using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Client.Rendering.Effects;

public class ParticleEffectDefinition(
    IReadOnlyList<ParticleSystemDefinition> systems,
    IReadOnlyList<StripDefinition>? strips = null)
{
    public IReadOnlyList<ParticleSystemDefinition> Systems { get; } = systems;

    public IReadOnlyList<StripDefinition> Strips { get; } = strips ?? [];

    public int ParticleCount { get; } = systems.Sum(system => system.ParticleCount);
}
