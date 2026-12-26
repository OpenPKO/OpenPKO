using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Rendering.Lights;
using OpenPKO.Client.Features.Maps.SceneObjects;
using OpenPKO.Client.Rendering.Models;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Maps.SceneObjects;

[TestSuite]
[RequireGodotRuntime]
public class SceneObjectFactoryTests
{
    private const int Lamp07 = 406;

    private const int Lamp08 = 407;

    private const int Lamp09 = 408;

    private const int Sound = 480;

    private const int IcicleCastle = 168;

    private const string IcicleCastleModel = "models/scene/bl-bd013.glb";

    private const int CastleWall = 529;

    private const string CastleWallModel = "models/scene/cc-bd007.glb";

    [TestCase]
    public async Task A_point_light_scene_object_is_an_omni_light_with_the_color_and_range_of_its_first_key()
    {
        var content = TestContent.ServerContent;
        var factory = new SceneObjectFactory(await content.TableReader.ReadSceneObjects(), content.ModelFactory);

        var light = AutoFree(factory.Instantiate(Lamp09)!) as OmniLight3D;

        AssertThat(light).IsNotNull();
        AssertThat(light!.LightColor).IsEqual(Color.Color8(24, 162, 110) * 0.7f);
        AssertThat(light.LightEnergy).IsEqual(1f);
        AssertThat(light.OmniRange).IsEqual(4.5f);
        AssertThat(light.OmniAttenuation).IsEqual(0f);
    }

    [TestCase]
    public async Task A_point_light_plays_the_color_and_range_keys_of_its_animation_in_a_loop_that_ends_on_its_first_key()
    {
        var content = TestContent.ServerContent;
        var factory = new SceneObjectFactory(await content.TableReader.ReadSceneObjects(), content.ModelFactory);
        var light = (SceneLight)AutoFree(factory.Instantiate(Lamp08)!)!;

        AssertThat(light.LightColor).IsEqual(Color.Color8(185, 93, 35) * 0.7f);
        AssertThat(light.OmniRange).IsEqual(8f);

        light._Process(50 / 30.0);

        AssertThat(light.LightColor.IsEqualApprox(Color.Color8(185, 93, 35).Lerp(Color.Color8(191, 104, 41), 0.5f) * 0.7f))
            .IsTrue();

        light._Process(150 / 30.0);

        AssertThat(light.LightColor.IsEqualApprox(Color.Color8(185, 93, 35) * 0.7f)).IsTrue();
    }

    [TestCase]
    public async Task A_point_light_fades_from_its_last_key_back_to_its_first_key_over_one_key_step()
    {
        var content = TestContent.ServerContent;
        var factory = new SceneObjectFactory(await content.TableReader.ReadSceneObjects(), content.ModelFactory);
        var light = (SceneLight)AutoFree(factory.Instantiate(Lamp07)!)!;

        light._Process(44 / 30.0);

        AssertThat(light.LightColor.IsEqualApprox(Color.Color8(253, 156, 70).Lerp(Color.Color8(248, 228, 137), 0.5f) * 0.7f))
            .IsTrue();
        AssertThat(light.OmniRange).IsEqualApprox(3.5f, 0.0001f);

        light._Process(4 / 30.0);

        AssertThat(light.LightColor.IsEqualApprox(Color.Color8(248, 228, 137) * 0.7f)).IsTrue();
        AssertThat(light.OmniRange).IsEqualApprox(3f, 0.0001f);
    }

    [TestCase]
    public async Task A_scene_object_with_no_model_and_no_light_is_nothing()
    {
        var content = TestContent.ServerContent;
        var factory = new SceneObjectFactory(await content.TableReader.ReadSceneObjects(), content.ModelFactory);

        AssertThat(factory.Instantiate(Sound)).IsNull();
    }

    [TestCase]
    public async Task Removing_the_old_map_models_keeps_the_new_map_models_other_models_and_placed_objects()
    {
        var content = TestContent.ServerContent;
        var modelFactory = new ModelFactory(content.ContentRoot.Folder);
        var factory = new SceneObjectFactory(await content.TableReader.ReadSceneObjects(), modelFactory);

        await Task.WhenAll(factory.Import(IcicleCastle, default), factory.Import(CastleWall, default),
            modelFactory.Import(IcicleCastleModel, ImportLevel.Needed, default));

        var placed = AutoFree(factory.Instantiate(IcicleCastle)!)!;

        factory.RemoveModelsExcept([CastleWall]);

        AssertThat(modelFactory.InstantiateSceneObject(IcicleCastleModel)).IsNull();
        AssertThat(AutoFree(modelFactory.InstantiateSceneObject(CastleWallModel)!)).IsNotNull();
        AssertThat(AutoFree(modelFactory.Instantiate(IcicleCastleModel)!)).IsNotNull();
        var placedMeshes = placed.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>()
            .ToList();

        AssertThat(placedMeshes).IsNotEmpty();
        AssertThat(placedMeshes.All(mesh => mesh.Mesh.GetSurfaceCount() > 0)).IsTrue();
    }
}
