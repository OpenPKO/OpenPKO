using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.Maps.SceneObjects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Contracts.Assets.Maps;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Maps.SceneObjects;

[TestSuite]
[RequireGodotRuntime]
public class SceneObjectLoaderTests
{
    private const int ChunkSize = 16;

    private const int Lamp06 = 405;

    private const int HarborBuilding = 449;

    private const string HarborBuildingModel = "models/scene/by-bd041.glb";

    private const double FadeSeconds = 1.4;

    private static readonly Vector3 Inside = MapSpace.ToWorld(8f, 8f, 0f);

    private static readonly Vector3 Outside = MapSpace.ToWorld(100f, 100f, 0f);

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

    [TestCase]
    public async Task A_placement_counts_as_unplaced_until_its_scene_object_shows()
    {
        var modelFactory = new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);
        var loader = await CreateLoader(WrittenMap.Read(CreateMap(CreateIcicleCastle())), modelFactory);

        loader.Load(Vector2I.Zero);

        AssertThat(loader.UnplacedCount).IsEqual(1);

        await modelFactory.ImportSceneObject(IcicleCastleModel, ImportLevel.Needed);
        await WaitFrames(3);

        AssertThat(ListInstances(loader)).HasSize(1);
        AssertThat(loader.UnplacedCount).IsEqual(0);
    }

    [TestCase]
    public async Task A_chunk_that_unloads_before_its_model_is_ready_leaves_no_unplaced_placement()
    {
        var modelFactory = new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);
        var loader = await CreateLoader(WrittenMap.Read(CreateMap(CreateIcicleCastle())), modelFactory);

        loader.Load(Vector2I.Zero);
        loader.Unload(Vector2I.Zero);

        await modelFactory.ImportSceneObject(IcicleCastleModel, ImportLevel.Needed);
        await WaitFrames(3);

        AssertThat(loader.UnplacedCount).IsEqual(0);
    }

    [TestCase]
    public async Task A_fade_building_has_one_empty_box_node_under_each_primitive_after_import()
    {
        var modelFactory = new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);

        await modelFactory.ImportSceneObject(HarborBuildingModel, ImportLevel.Needed);

        var building = AutoFree(modelFactory.InstantiateSceneObject(HarborBuildingModel)!)!;
        var boxes = building.FindChildren("bounds_*", owned: false);

        AssertThat(boxes).IsNotEmpty();
        AssertThat(boxes.All(box => box.GetClass() == nameof(Node3D) && box.GetParent() is MeshInstance3D)).IsTrue();
    }

    [TestCase]
    public async Task The_fade_meshes_of_a_building_fade_out_to_only_their_shadow_under_the_character_and_come_back()
    {
        var loader = await LoadPlaced(HarborBuilding, HarborBuildingModel);
        var instance = ListInstances(loader).Cast<Node3D>().Single();
        var fading = loader.FadingObjects.Single();
        var roof = (MeshInstance3D)instance.FindChild("geom_16", owned: false);
        var wall = (MeshInstance3D)instance.FindChild("geom_0", owned: false);

        fading.Update(Inside, FadeSeconds / 2);

        AssertThat(roof.Transparency).IsEqualApprox(0.5f, 0.001f);
        AssertThat(roof.CastShadow).IsEqual(GeometryInstance3D.ShadowCastingSetting.On);

        fading.Update(Inside, FadeSeconds / 2);

        AssertThat(roof.CastShadow).IsEqual(GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
        AssertThat(wall.CastShadow).IsEqual(GeometryInstance3D.ShadowCastingSetting.On);
        AssertThat(wall.Transparency).IsEqual(0f);

        fading.Update(Outside, FadeSeconds);

        AssertThat(roof.CastShadow).IsEqual(GeometryInstance3D.ShadowCastingSetting.On);
        AssertThat(roof.Transparency).IsEqual(0f);
    }

    [TestCase]
    public async Task Fading_meshes_draw_their_surfaces_in_order_and_solid_meshes_get_their_own_materials_back()
    {
        var loader = await LoadPlaced(HarborBuilding, HarborBuildingModel);
        var instance = ListInstances(loader).Cast<Node3D>().Single();
        var fading = loader.FadingObjects.Single();
        var roof = (MeshInstance3D)instance.FindChild("geom_16", owned: false);
        var surfaces = Enumerable.Range(0, roof.Mesh.GetSurfaceCount()).ToList();

        fading.Update(Inside, FadeSeconds / 2);

        AssertThat(surfaces.Count).IsGreater(1);
        AssertThat(surfaces.All(surface => roof.GetActiveMaterial(surface).RenderPriority == surface)).IsTrue();

        fading.Update(Outside, FadeSeconds);

        AssertThat(surfaces.All(surface => roof.GetSurfaceOverrideMaterial(surface) == null)).IsTrue();
    }

    [TestCase]
    public async Task A_scene_object_with_no_fade_list_is_not_a_fading_object()
    {
        var loader = await LoadPlaced(IcicleCastle, IcicleCastleModel);

        AssertThat(ListInstances(loader)).HasSize(1);
        AssertThat(loader.FadingObjects).IsEmpty();
    }

    private static async Task<SceneObjectLoader> LoadPlaced(int id, string model)
    {
        var modelFactory = new ModelFactory(TestContent.ServerContent.ContentRoot.Folder);
        var loader = await CreateLoader(
            WrittenMap.Read(CreateMap(new MapPlacement { Kind = PlacementKind.Model, Id = id, X = 8f, Y = 8f })),
            modelFactory);

        loader.Load(Vector2I.Zero);

        await modelFactory.ImportSceneObject(model, ImportLevel.Needed);
        await WaitFrames(3);

        return loader;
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
