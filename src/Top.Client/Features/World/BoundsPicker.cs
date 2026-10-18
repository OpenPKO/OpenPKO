using System;
using System.Collections.Generic;
using Godot;

namespace Top.Client.Features.World;

public static class BoundsPicker
{
    public static T? PickNearest<T>(Camera3D camera, Vector2 onViewport, float reach, IEnumerable<T> candidates,
        Func<T, Aabb?> measureBounds) where T : class
    {
        var origin = camera.ProjectRayOrigin(onViewport);
        var end = origin + (camera.ProjectRayNormal(onViewport) * reach);
        T? nearest = null;
        var nearestDistance = float.MaxValue;

        foreach (var candidate in candidates)
        {
            if (measureBounds(candidate) is not { } bounds || !bounds.IntersectsSegment(origin, end))
            {
                continue;
            }

            var distance = origin.DistanceTo(bounds.GetCenter());

            if (distance < nearestDistance)
            {
                nearest = candidate;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}
