using System.Collections.Generic;
using Godot;
using Array = Godot.Collections.Array;

namespace OpenPKO.Client.Features.Maps.Water;

public partial class WaterLoader : ChunkMeshLoader
{
    private const int QuadTiles = 4;
    private const float FadeDepth = -0.5f;

    private static readonly Color WaterColor = Color.Color8(140, 140, 220, 207);
    private static readonly Color FadedColor = Color.Color8(255, 255, 255, 0);

    protected override Array? BuildArrays(MapGrid mapGrid, Vector2I chunk)
    {
        var quadsPerEdge = mapGrid.ChunkSize / QuadTiles;
        var verticesPerRow = quadsPerEdge + 1;
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        var visible = false;

        for (var y = 0; y <= quadsPerEdge; y++)
        {
            for (var x = 0; x <= quadsPerEdge; x++)
            {
                var mapX = ((chunk.X * quadsPerEdge) + x) * QuadTiles;
                var mapY = ((chunk.Y * quadsPerEdge) + y) * QuadTiles;
                var color = ReadVertexColor(mapGrid, mapX, mapY);

                visible |= color.A != 0f;

                vertices.Add(MapSpace.ToWorld(x * QuadTiles, y * QuadTiles, 0f));
                colors.Add(color);
                uv.Add(new Vector2(mapX / (float)QuadTiles, mapY / (float)QuadTiles));
            }
        }

        if (!visible)
        {
            return null;
        }

        for (var y = 0; y < quadsPerEdge; y++)
        {
            for (var x = 0; x < quadsPerEdge; x++)
            {
                var firstVertex = (y * verticesPerRow) + x;

                indices.Add(firstVertex);
                indices.Add(firstVertex + 1);
                indices.Add(firstVertex + verticesPerRow);
                indices.Add(firstVertex + 1);
                indices.Add(firstVertex + verticesPerRow + 1);
                indices.Add(firstVertex + verticesPerRow);
            }
        }

        var arrays = new Array();

        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();

        return arrays;
    }

    private static Color ReadVertexColor(MapGrid mapGrid, int mapX, int mapY)
    {
        return mapGrid.HeightAt(mapX, mapY) > FadeDepth ? FadedColor : WaterColor;
    }
}
