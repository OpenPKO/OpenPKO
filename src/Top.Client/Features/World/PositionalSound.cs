using Godot;
using Top.Client.Core;
using Top.Client.Features.Camera;
using Top.Client.Features.Maps;

namespace Top.Client.Features.World;

public class PositionalSound(AudioSystem audio, FollowCamera camera, Node3D worldRoot)
{
    private const int HearingRangeCentimetres = 1400;

    private const float CentimetresPerMetre = 100f;

    public void Play(string? path, Vector2 mapPoint)
    {
        if (path != null && FindFocusPoint() is { } focusPoint
                         && (int)(focusPoint.DistanceTo(mapPoint) * CentimetresPerMetre) <= HearingRangeCentimetres)
        {
            audio.PlaySound(path);
        }
    }

    private Vector2? FindFocusPoint()
    {
        return camera.Target is { } focus && GodotObject.IsInstanceValid(focus) && focus.IsInsideTree()
            ? MapSpace.ToMap(worldRoot.ToLocal(focus.GlobalPosition))
            : null;
    }
}
