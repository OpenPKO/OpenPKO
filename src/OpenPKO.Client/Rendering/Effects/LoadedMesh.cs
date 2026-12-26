using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public record LoadedMesh(Mesh Mesh, Aabb Bounds, EffectMeshClip? Clip = null, bool IsDoubleSided = false);
