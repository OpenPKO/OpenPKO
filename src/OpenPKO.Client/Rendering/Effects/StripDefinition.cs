using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public record StripDefinition(
    DrawKey Key,
    uint StartDummy,
    uint EndDummy,
    int MaxSamples,
    float Interval,
    float Life,
    Color Color);
