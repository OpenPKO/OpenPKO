using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Maps.Terrain;
using OpenPKO.Contracts.Assets.Maps;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Maps.Terrain;

[TestSuite]
[RequireGodotRuntime]
public class TerrainLoaderTests
{
    private const int ChunkSize = 16;

    private const int FrameLimit = 100;

    [TestCase]
    public async Task A_loaded_chunk_shows_in_a_later_frame()
    {
        var loader = CreateLoader();

        loader.Load(Vector2I.Zero);

        AssertThat(loader.GetChildCount()).IsEqual(0);

        for (var frame = 0; frame < FrameLimit && loader.GetChildCount() == 0; frame++)
        {
            await NextFrame();
        }

        AssertThat(loader.GetChildCount()).IsEqual(1);
    }

    [TestCase]
    public void A_chunk_whose_mesh_is_created_at_once_is_present_before_the_next_frame()
    {
        var loader = CreateLoader();

        loader.Load(Vector2I.Zero);
        loader.CreateMeshes([Vector2I.Zero]);

        AssertThat(loader.GetChildCount()).IsEqual(1);
    }

    [TestCase]
    public async Task A_chunk_unloaded_before_its_mesh_shows_creates_no_node()
    {
        var loader = CreateLoader();

        loader.Load(Vector2I.Zero);
        loader.Unload(Vector2I.Zero);
        loader.Load(Vector2I.Right);

        for (var frame = 0; frame < FrameLimit && loader.GetChildCount() == 0; frame++)
        {
            await NextFrame();
        }

        AssertThat(loader.GetChildCount()).OverrideFailureMessage("the chunk loaded after the unload did not show")
            .IsEqual(1);
        AssertThat(loader.GetChild(0).Name.ToString()).IsEqual($"chunk_{Vector2I.Right.X}_{Vector2I.Right.Y}");
    }

    private static TerrainLoader CreateLoader()
    {
        var loader = AutoFree(new TerrainLoader())!;

        loader.Initialize(WrittenMap.Read(new MapFile(2 * ChunkSize, 2 * ChunkSize, ChunkSize)), new ShaderMaterial());
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(loader);

        return loader;
    }

    private static async Task NextFrame()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }
}
