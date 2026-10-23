using Godot;
using NUnit.Framework;
using Top.Client.Features.Maps;
using Top.Contracts.Assets.Maps;

namespace Top.Client.Tests.Features.Maps;

public class MapGridTests
{
    private const int ChunkSize = 4;

    [Test]
    public void Chunk_bounds_cover_the_tiles_of_the_chunk_the_next_chunks_and_the_water_level()
    {
        var map = new MapFile(3 * ChunkSize, 3 * ChunkSize, ChunkSize);

        map.Chunks[1, 1] = ChunkWithHeight(5f);
        map.Chunks[2, 2] = ChunkWithHeight(9f);
        map.Chunks[0, 0] = ChunkWithHeight(20f);

        var bounds = WrittenMap.Read(map).MeasureChunkBounds(1, 1);

        Assert.That(bounds, Is.EqualTo(new Aabb(new Vector3(4f, MapTile.Underwater.Height, 4f),
            new Vector3(4f, 9f - MapTile.Underwater.Height, 4f))));
    }

    private static MapChunk ChunkWithHeight(float height)
    {
        var chunk = new MapChunk(ChunkSize);

        for (var i = 0; i < chunk.Tiles.Length; i++)
        {
            chunk.Tiles[i].Height = height;
        }

        return chunk;
    }
}
