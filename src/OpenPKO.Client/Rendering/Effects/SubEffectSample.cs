using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public readonly record struct SubEffectSample(
    Vector3 Scale,
    Vector3 Angle,
    Vector3 Position,
    Color Color,
    Vector4 Custom,
    int TextureFrame);
