using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Features.Maps;
using Top.Client.Features.Maps.SceneObjects;
using Top.Client.Rendering.Models;
using Top.Contracts.Assets.Maps;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Maps.SceneObjects;

[TestSuite]
[RequireGodotRuntime]
public class SceneObjectLoaderTests
{
    private const int ChunkSize = 16;

    private const int Lamp06 = 405;

    private const int IcicleCastle = 168;

    private const string IcicleCastleModel = "models/scene/bl-bd013.glb";

    [TestCase]
    public async Task A_point_light_lies_on_the_ground_also_with_a_height_offset()
    {
        var content = TestContent.ServerContent;
        var mapGrid = WrittenMap.Read(CreateMap(new MapPlacement
        {
            Kind = PlacementKind.Model, Id = Lamp06, X = 4.5f, Y = 6.5f, HeightOffset = 3.28f,
        }));
        var loader = await CreateLoader(mapGrid, content.ModelFactory);

        loader.Load(Vector2I.Zero);

        await WaitFrames(2);

        var light = ListInstances(loader).OfType<OmniLight3D>().Single();

        AssertThat(light.Position).IsEqual(MapSpace.ToWorld(4.5f, 6.5f, mapGrid.GroundHeightAt(4.5f, 6.5f)));
    }

    [TestCase]
    public async Task A_scene_object_shows_when_its_model_is_ready()
    {
        var modelFactory = new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);
        var loader = await CreateLoader(WrittenMap.Read(CreateMap(CreateIcicleCastle())), modelFactory);

        loader.Load(Vector2I.Zero);

        AssertThat(ListInstances(loader)).IsEmpty();

        await modelFactory.ImportSceneObject(IcicleCastleModel, ImportLevel.Needed);
        await WaitFrames(3);

        AssertThat(ListInstances(loader)).HasSize(1);
    }

    [TestCase]
    public async Task A_chunk_that_unloads_before_its_model_is_ready_creates_no_node()
    {
        using var log = new CaptureLog();
        var modelFactory = new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);
        var loader = await CreateLoader(WrittenMap.Read(CreateMap(CreateIcicleCastle())), modelFactory);

        loader.Load(Vector2I.Zero);
        loader.Unload(Vector2I.Zero);

        await modelFactory.ImportSceneObject(IcicleCastleModel, ImportLevel.Needed);
        await WaitFrames(3);

        AssertThat(loader.GetChildren()).IsEmpty();
        AssertThat(log.Errors).IsEmpty();
    }

    private static MapPlacement CreateIcicleCastle()
    {
        return new MapPlacement { Kind = PlacementKind.Model, Id = IcicleCastle, X = 8f, Y = 8f };
    }

    private static MapFile CreateMap(MapPlacement placement)
    {
        var map = new MapFile(ChunkSize, ChunkSize, ChunkSize);

        map.Chunks[0, 0] = new MapChunk(ChunkSize);
        map.Chunks[0, 0].Placements.Add(placement);

        return map;
    }

    private static async Task<SceneObjectLoader> CreateLoader(MapGrid mapGrid, ModelFactory modelFactory)
    {
        var loader = AutoFree(new SceneObjectLoader())!;
        var sceneObjects = await TestContent.ServerContent.TableReader.ReadSceneObjects();

        loader.Initialize(mapGrid, new SceneObjectFactory(sceneObjects, modelFactory));
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(loader);

        return loader;
    }

    private static List<Node> ListInstances(SceneObjectLoader loader)
    {
        return loader.GetChildren().SelectMany(group => group.GetChildren()).ToList();
    }

    private static async Task WaitFrames(int count)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
