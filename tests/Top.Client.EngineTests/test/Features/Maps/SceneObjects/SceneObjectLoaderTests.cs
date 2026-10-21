using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Features.Maps;
using Top.Client.Features.Maps.SceneObjects;
using Top.Contracts.Assets.Maps;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Maps.SceneObjects;

[TestSuite]
[RequireGodotRuntime]
public class SceneObjectLoaderTests
{
    private const int ChunkSize = 16;

    private const int Lamp06 = 405;

    [TestCase]
    public async Task A_point_light_lies_on_the_ground_also_with_a_height_offset()
    {
        var content = TestContent.ServerContent;
        var map = new MapFile(ChunkSize, ChunkSize, ChunkSize);

        map.Chunks[0, 0] = new MapChunk(ChunkSize);
        map.Chunks[0, 0].Placements.Add(new MapPlacement
        {
            Kind = PlacementKind.Model, Id = Lamp06, X = 4.5f, Y = 6.5f, HeightOffset = 3.28f,
        });

        var mapGrid = new MapGrid(map);
        var loader = AutoFree(new SceneObjectLoader())!;
        var tree = (SceneTree)Engine.GetMainLoop();

        loader.Initialize(mapGrid,
            new SceneObjectFactory(await content.TableReader.ReadSceneObjects(), content.ModelFactory));
        tree.Root.AddChild(loader);
        loader.Load(Vector2I.Zero);

        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        var light = loader.GetChildren().SelectMany(group => group.GetChildren()).OfType<OmniLight3D>().Single();

        AssertThat(light.Position).IsEqual(MapSpace.ToWorld(4.5f, 6.5f, mapGrid.GroundHeightAt(4.5f, 6.5f)));
    }
}
