using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Client.Rendering.Effects;

public class ModelEffectDefinition(IReadOnlyList<SubEffectDefinition> subEffects, AxisRotation? rotation = null)
{
    public IReadOnlyList<SubEffectDefinition> SubEffects { get; } = subEffects;

    public AxisRotation? Rotation { get; } = rotation;

    public float Length { get; } = subEffects.Count == 0 ? 0f : subEffects.Max(subEffect => subEffect.Length);
}
