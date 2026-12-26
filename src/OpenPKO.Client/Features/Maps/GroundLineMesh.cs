using System;
using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Features.Maps;

public class GroundLineMesh
{
    private readonly List<Vector3> _vertices = [];

    public ArrayMesh Mesh { get; } = new();

    public void AddLine(Vector2 from, Vector2 to, float width, Func<Vector2, float> heightAt)
    {
        var side = (to - from).Orthogonal().Normalized() * (width / 2f);
        var fromLeft = ToWorld(from + side, heightAt);
        var fromRight = ToWorld(from - side, heightAt);
        var toLeft = ToWorld(to + side, heightAt);
        var toRight = ToWorld(to - side, heightAt);

        _vertices.AddRange([fromLeft, toLeft, fromRight, fromRight, toLeft, toRight]);
    }

    public void AddCircle(Vector2 center, float radius, float width, int segmentCount, Func<Vector2, float> heightAt)
    {
        for (var index = 0; index < segmentCount; index++)
        {
            AddLine(center + (Vector2.Right.Rotated(Mathf.Tau * index / segmentCount) * radius),
                center + (Vector2.Right.Rotated(Mathf.Tau * (index + 1) / segmentCount) * radius), width, heightAt);
        }
    }

    public void Rebuild()
    {
        Mesh.ClearSurfaces();

        if (_vertices.Count == 0)
        {
            return;
        }

        using var arrays = new Godot.Collections.Array();

        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = _vertices.ToArray();
        Mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);

        _vertices.Clear();
    }

    private static Vector3 ToWorld(Vector2 point, Func<Vector2, float> heightAt)
    {
        return MapSpace.ToWorld(point.X, point.Y, heightAt(point));
    }
}
