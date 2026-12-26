using Godot;
using OpenPKO.Contracts.Assets.Effects;

namespace OpenPKO.Client.Rendering.Effects;

public readonly record struct DrawKey(
    string Mesh,
    string Texture,
    BlendClass Blend,
    bool Billboard,
    BaseMaterial3D.TextureFilterEnum Filter,
    bool Alpha = true,
    int Segments = 0,
    bool DepthTest = true)
{
    public const string StripMesh = "Strip";

    public const string DecalMesh = "Decal";

    public bool IsShape => Segments > 0;

    public bool IsStrip => Mesh == StripMesh;

    public bool IsDecal => Mesh == DecalMesh;

    public bool IsBuiltInMesh => EffectMesh.Contains(Mesh);
}
