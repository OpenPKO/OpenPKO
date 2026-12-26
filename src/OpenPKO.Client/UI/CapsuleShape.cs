using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.UI;

public static class CapsuleShape
{
    private const int EndSegments = 8;

    public static Vector2[] Build(Rect2 area)
    {
        var radius = new Vector2(Mathf.Min(area.Size.X, area.Size.Y) / 2f, area.Size.Y / 2f);
        var hasStraightEdge = area.Size.X - (2f * radius.X) > Mathf.Epsilon;
        var rightCentre = new Vector2(area.End.X - radius.X, area.Position.Y + radius.Y);
        var leftCentre = area.Position + radius;
        var points = new List<Vector2>((2 * EndSegments) + 2);

        for (var index = 0; index <= EndSegments; index++)
        {
            points.Add(rightCentre + (MeasureEndDirection(index) * radius));
        }

        for (var index = 0; index <= EndSegments; index++)
        {
            if (!hasStraightEdge && (index == 0 || index == EndSegments))
            {
                continue;
            }

            points.Add(leftCentre - (MeasureEndDirection(index) * radius));
        }

        return points.ToArray();
    }

    public static Vector2[] Clip(Vector2[] polygon, Vector2 normal, float limit)
    {
        var clipped = new List<Vector2>(polygon.Length + 1);

        for (var index = 0; index < polygon.Length; index++)
        {
            var current = polygon[index];
            var next = polygon[(index + 1) % polygon.Length];
            var currentDistance = current.Dot(normal) - limit;
            var nextDistance = next.Dot(normal) - limit;

            if (currentDistance <= 0f)
            {
                clipped.Add(current);
            }

            if ((currentDistance < 0f && nextDistance > 0f) || (currentDistance > 0f && nextDistance < 0f))
            {
                clipped.Add(current.Lerp(next, currentDistance / (currentDistance - nextDistance)));
            }
        }

        return clipped.ToArray();
    }

    private static Vector2 MeasureEndDirection(int index)
    {
        var angle = Mathf.Pi * index / EndSegments;

        return new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
    }
}
