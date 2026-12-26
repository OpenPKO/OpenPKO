using System.Text;
using System.Threading.Tasks;
using GdUnit4;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Maps.Terrain;
using OpenPKO.Content;
using OpenPKO.Contracts.Tables.World;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Maps.Terrain;

[TestSuite]
[RequireGodotRuntime]
public class TerrainMaterialCacheTests
{
    private const int Sand = 1;

    private const int Grass = 2;

    private const string SandTable = """[{ "id": 1, "texturePath": "textures/terrain/sand.png" }]""";

    private const string SandAndGrassTable = """
        [{ "id": 1, "texturePath": "textures/terrain/sand.png" },
         { "id": 2, "texturePath": "textures/terrain/grass.png" }]
        """;

    [TestCase]
    public async Task A_map_with_known_terrain_ids_uses_the_material_of_the_session()
    {
        var content = CreateContent(SandAndGrassTable);
        var cache = CreateCache(content);

        var first = await cache.Find([Sand]);
        var second = await cache.Find([Sand, Grass]);

        AssertThat(second).IsSame(first);
    }

    [TestCase]
    public async Task A_terrain_id_that_the_terrain_table_now_has_builds_the_array_again()
    {
        var content = CreateContent(SandTable);
        var cache = CreateCache(content);

        var first = await cache.Find([Sand]);

        content.Add(TerrainTable.Path, Encoding.UTF8.GetBytes(SandAndGrassTable));

        var second = await cache.Find([Sand, Grass]);
        var third = await cache.Find([Sand, Grass]);

        AssertThat(second).IsNotSame(first);
        AssertThat(third).IsSame(second);
    }

    [TestCase]
    public async Task A_terrain_id_that_the_terrain_table_does_not_have_keeps_the_array()
    {
        var content = CreateContent(SandTable);
        var cache = CreateCache(content);

        var first = await cache.Find([Sand]);
        var second = await cache.Find([Sand, Grass]);

        AssertThat(second).IsSame(first);
    }

    private static MemoryContentSource CreateContent(string terrainTable)
    {
        var content = new MemoryContentSource();

        content.Add(TerrainTable.Path, Encoding.UTF8.GetBytes(terrainTable));

        return content;
    }

    private static TerrainMaterialCache CreateCache(IContentSource content)
    {
        return new TerrainMaterialCache(content, new TableReader(content));
    }
}
