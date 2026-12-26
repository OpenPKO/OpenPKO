using System;
using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Rendering.Models.Animations;

public record RigFrames(
    int Width,
    int Height,
    Half[] Texels,
    IReadOnlyDictionary<string, BakedClip> Clips,
    IReadOnlyDictionary<uint, BakedDummy> Dummies,
    Aabb RestBounds,
    Aabb Bounds);
