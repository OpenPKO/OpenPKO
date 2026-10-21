using System.Collections.Generic;
using Godot;

namespace Top.Client.Rendering.Models.Animations;

public record BakedLoop(Texture2D Frames, float Length, IReadOnlyList<MeshInstance3D> Meshes);
