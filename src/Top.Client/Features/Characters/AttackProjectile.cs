namespace Top.Client.Features.Characters;

public record AttackProjectile(
    int Id,
    bool IsGroup = false,
    uint? ActionDummy = null,
    uint? ItemDummy = null,
    float? Speed = null,
    RangeShape RangeShape = RangeShape.None,
    float FanRadius = 0,
    float FanAngle = 0);
