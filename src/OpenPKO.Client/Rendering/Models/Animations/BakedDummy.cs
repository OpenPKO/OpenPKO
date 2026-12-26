using Godot;

namespace OpenPKO.Client.Rendering.Models.Animations;

public record BakedDummy(int Bind, Transform3D BoneOffset, Transform3D BindOffset, Transform3D[] Rows);
