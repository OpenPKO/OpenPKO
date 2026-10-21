using System.Collections.Generic;

namespace Top.Client.Features.Characters;

public record AttackEffect(
    IReadOnlyList<LinkedEffect> ActionEffects,
    AttackProjectile? Projectile = null,
    int? TargetEffectId = null,
    uint? TargetDummy = null);
