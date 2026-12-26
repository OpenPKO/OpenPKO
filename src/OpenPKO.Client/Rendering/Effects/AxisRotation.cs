using System;
using Godot;

namespace OpenPKO.Client.Rendering.Effects;

public readonly record struct AxisRotation(Vector3 Axis, float Speed)
{
    public Basis At(double time)
    {
        return new Basis(Axis, (float)(Speed * time % Math.Tau));
    }
}
