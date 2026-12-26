using System;
using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Features.World;

public static class BoundsPicker
{
    public static T? PickNearest<T>(PickRay ray, float rayLength, IEnumerable<T> candidates,
        Func<T, Aabb?> measureBounds, Func<T, int>? measurePriority = null) where T : class
    {
        var end = ray.Origin + (ray.Direction * rayLength);
        T? nearest = null;
        var nearestPriority = int.MinValue;
        var nearestDistance = float.MaxValue;

        foreach (var candidate in candidates)
        {
            if (measureBounds(candidate) is not { } bounds || !bounds.IntersectsSegment(ray.Origin, end))
            {
                continue;
            }

            var priority = measurePriority?.Invoke(candidate) ?? 0;
            var distance = ray.Origin.DistanceTo(bounds.GetCenter());

            if (priority > nearestPriority || (priority == nearestPriority && distance < nearestDistance))
            {
                nearest = candidate;
                nearestPriority = priority;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}
