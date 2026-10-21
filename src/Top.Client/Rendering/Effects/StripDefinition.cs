using Godot;

namespace Top.Client.Rendering.Effects;

public record StripDefinition(
    DrawKey Key,
    uint StartDummy,
    uint EndDummy,
    int MaxSamples,
    float Interval,
    float Life,
    Color Color);
