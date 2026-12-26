using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Features.Combat;

public static class AttackRange
{
    public static float Measure(float casterRadius, float skillDistance, float targetRadius = 0f)
    {
        return casterRadius + targetRadius + skillDistance;
    }

    public static Vector2[] CutPath(IReadOnlyList<Vector2> path, Vector2 target, float range, float stepLength = 1.5f)
    {
        var position = path[0];
        var cutPath = new List<Vector2> { position };
        var squaredRange = range * range;

        if (position.DistanceSquaredTo(target) <= squaredRange)
        {
            return cutPath.ToArray();
        }

        for (var next = 1; next < path.Count; next++)
        {
            while (position != path[next])
            {
                position = position.MoveToward(path[next], stepLength);

                if (position.DistanceSquaredTo(target) < squaredRange)
                {
                    cutPath.Add(position);

                    return cutPath.ToArray();
                }
            }

            cutPath.Add(position);
        }

        return cutPath.ToArray();
    }
}
