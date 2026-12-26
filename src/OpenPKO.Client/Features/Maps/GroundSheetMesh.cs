using System;
using Godot;

namespace OpenPKO.Client.Features.Maps;

public class GroundSheetMesh
{
    private Vector2I _cellCount;

    private Vector3[] _vertices = [];

    private Vector2[] _uvs = [];

    private int[] _indices = [];

    public ArrayMesh Mesh { get; } = new();

    public void Rebuild(Vector2 center, Vector2 size, Vector2 direction, Vector2I cellCount,
        Func<Vector2, float> heightAt)
    {
        if (cellCount != _cellCount)
        {
            _cellCount = cellCount;

            BuildCells();
        }

        var side = new Vector2(-direction.Y, direction.X);

        for (var index = 0; index < _vertices.Length; index++)
        {
            var offset = (_uvs[index] - (Vector2.One * 0.5f)) * size;
            var point = center + (direction * offset.X) + (side * offset.Y);

            _vertices[index] = MapSpace.ToWorld(point.X, point.Y, heightAt(point));
        }

        using var arrays = new Godot.Collections.Array();

        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = _vertices;
        arrays[(int)Godot.Mesh.ArrayType.TexUV] = _uvs;
        arrays[(int)Godot.Mesh.ArrayType.Index] = _indices;

        Mesh.ClearSurfaces();
        Mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
    }

    private void BuildCells()
    {
        var verticesPerRow = _cellCount.X + 1;

        _vertices = new Vector3[verticesPerRow * (_cellCount.Y + 1)];
        _uvs = new Vector2[_vertices.Length];
        _indices = new int[_cellCount.X * _cellCount.Y * 6];

        for (var index = 0; index < _uvs.Length; index++)
        {
            _uvs[index] = new Vector2(index % verticesPerRow, index / verticesPerRow) / _cellCount;
        }

        var next = 0;

        for (var row = 0; row < _cellCount.Y; row++)
        {
            for (var column = 0; column < _cellCount.X; column++)
            {
                var topLeft = (row * verticesPerRow) + column;
                var bottomLeft = topLeft + verticesPerRow;

                _indices[next++] = topLeft;
                _indices[next++] = topLeft + 1;
                _indices[next++] = bottomLeft;
                _indices[next++] = topLeft + 1;
                _indices[next++] = bottomLeft + 1;
                _indices[next++] = bottomLeft;
            }
        }
    }
}
