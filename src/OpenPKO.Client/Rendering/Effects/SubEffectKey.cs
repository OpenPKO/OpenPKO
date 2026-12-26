using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public readonly record struct SubEffectKey(
    float Time,
    Vector3 Scale,
    Vector3 Angle,
    Vector3 Position,
    Color Color,
    Vector3 Shape = default);
