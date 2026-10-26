using Godot;
using NUnit.Framework;
using Top.Client.Features.Maps;
using Top.Contracts.Assets.Maps;
using Top.Contracts.Tables.Characters;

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

    [Test]
    public void Tile_of_a_chunk_that_the_map_file_does_not_have_is_open_sea()
    {
        var map = new MapFile(2 * ChunkSize, ChunkSize, ChunkSize);

        map.Chunks[0, 0] = ChunkWithHeight(5f);

        var grid = WrittenMap.Read(map);
        var cell = ChunkSize * MapTile.CellsPerTile;

        Assert.That(grid.IsWalkable(cell, 0, MovementTerrain.Sea), Is.True);
        Assert.That(grid.IsWalkable(cell, 0, MovementTerrain.Land), Is.False);
        Assert.That(grid.RegionAt(ChunkSize, 0), Is.Zero);
        Assert.That(grid.IsWalkable(2 * cell, 0, MovementTerrain.Sea), Is.False, "a cell outside the map");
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
