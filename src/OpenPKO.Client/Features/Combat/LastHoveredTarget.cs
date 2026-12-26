using Godot;
using OpenPKO.Client.Features.Characters;

namespace OpenPKO.Client.Features.Combat;

public class LastHoveredTarget(double window, float maximumDistance)
{
    private Character? _target;

    private double _storedTime;

    public void Store(Character target, double now)
    {
        _target = target;
        _storedTime = now;
    }

    public Character? FindNear(Vector2 clickPoint, double now)
    {
        return _target is { } target && now <= _storedTime + window
                                     && GodotObject.IsInstanceValid(target) && target.IsInsideTree()
                                     && clickPoint.DistanceTo(target.Motion.MapPosition) <= maximumDistance
            ? target
            : null;
    }
}
