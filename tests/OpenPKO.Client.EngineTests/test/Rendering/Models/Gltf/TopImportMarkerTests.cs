using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Gltf;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Rendering.Models.Gltf;

[TestSuite]
[RequireGodotRuntime]
public class TopImportMarkerTests
{
    [TestCase]
    public void Scene_without_stamp_is_not_stamped()
    {
        AssertThat(TopImportMarker.IsStamped(Pack(new Node3D()))).IsFalse();
    }

    [TestCase("models/scene/bl-bd001.glb")]
    [TestCase("models/character/0000000000.glb")]
    public async Task Models_loaded_through_the_extensions_are_stamped(string contentPath)
    {
        await TestContent.ServerContent.ModelFactory.Import(contentPath, ImportLevel.Needed, default);

        var model = AutoFree(TestContent.ServerContent.ModelFactory.Instantiate(contentPath)!)!;

        AssertThat(TopImportMarker.IsStamped(Pack(model))).IsTrue();
    }

    private static PackedScene Pack(Node root)
    {
        var scene = new PackedScene();

        scene.Pack(root);
        root.Free();

        return scene;
    }
}
