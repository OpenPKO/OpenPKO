using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public readonly record struct EffectDecal(DrawKey Key, Vector3 Position, float Size, Color Color);
