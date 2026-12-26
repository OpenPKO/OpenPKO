using Godot;

namespace Top.Client.Rendering.Effects;

public record LoadedMesh(Mesh Mesh, Aabb Bounds, EffectMeshClip? Clip = null, bool IsDoubleSided = false);
