using System;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.Features.Maps;

namespace OpenPKO.Client.Features.World;

public class PositionalSound(AudioSystem audio, FollowCamera camera, Node3D worldRoot)
{
    private const int HearingRangeCentimetres = 1400;

    private const float CentimetresPerMetre = 100f;

    private const float PitchVariation = 0.05f;

    /// <summary>Returns how long the sound plays in seconds, 0 when it does not play.</summary>
    public double Play(string? path, Vector2 mapPoint)
    {
        var isInRange = FindFocusPoint() is { } focusPoint
                        && (int)(focusPoint.DistanceTo(mapPoint) * CentimetresPerMetre) <= HearingRangeCentimetres;

        return isInRange ? audio.PlaySound(path, SelectPitchScale()) : 0;
    }

    private static float SelectPitchScale()
    {
        return 1 + (((Random.Shared.NextSingle() * 2) - 1) * PitchVariation);
    }

    private Vector2? FindFocusPoint()
    {
        return camera.Target is { } focus && GodotObject.IsInstanceValid(focus) && focus.IsInsideTree()
            ? MapSpace.ToMap(worldRoot.ToLocal(focus.GlobalPosition))
            : null;
    }
}
