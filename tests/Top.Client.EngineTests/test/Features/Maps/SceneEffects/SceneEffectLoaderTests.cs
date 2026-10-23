using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Features.Maps;
using Top.Client.Features.Maps.SceneEffects;
using Top.Client.Rendering.Effects;
using Top.Contracts.Assets.Maps;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Maps.SceneEffects;

[TestSuite]
[RequireGodotRuntime]
public class SceneEffectLoaderTests
{
    private const int ChunkSize = 16;

    private const int FramesToLoad = 120;

    private const int SeaWave = 1;

    private static readonly Vector2I Chunk = Vector2I.Zero;

    private static readonly MapPlacement Placement = new MapPlacement
    {
        Kind = PlacementKind.Effect, Id = SeaWave, X = 4.5f, Y = 6.5f, HeightOffset = 1.5f, Yaw = 90f,
    };

    private EffectRenderer _renderer = null!;

    private SceneEffectLoader _loader = null!;

    [BeforeTest]
    public void AddRenderer()
    {
        var content = TestContent.ServerContent;

        _renderer = AutoFree(new EffectRenderer())!;
        _renderer.Setup(content.TextureCache, content.ModelFactory, content.EffectLibrary, content.TableReader);

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_renderer);

        var map = new MapFile(ChunkSize, ChunkSize, ChunkSize);

        map.Chunks[Chunk.X, Chunk.Y] = new MapChunk(ChunkSize);
        map.Chunks[Chunk.X, Chunk.Y].Placements.Add(Placement);
        map.Chunks[Chunk.X, Chunk.Y].Placements.Add(Placement with { Kind = PlacementKind.Model, X = 12f });

        _loader = new SceneEffectLoader(WrittenMap.Read(map), _renderer);
    }

    private async Task WaitFor(Func<bool> condition)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < FramesToLoad && !condition(); frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private int InstanceCount()
    {
        return _renderer.Manager.Batches.Sum(batch => batch.Count);
    }

    [TestCase]
    public async Task An_effect_placement_plays_its_table_effect_at_the_placement()
    {
        _loader.Load(Chunk);

        await WaitFor(() => InstanceCount() > 0);

        var position = MapSpace.ToWorld(Placement.X, Placement.Y, Placement.HeightOffset);
        var drawn = _renderer.Manager.Batches.Where(batch => batch.Count > 0).ToArray();

        AssertThat(drawn.Length).IsGreater(0);
        AssertThat(drawn.All(batch => batch.Bounds.Grow(0.5f).HasPoint(position))).IsTrue();
        AssertThat(drawn.All(batch => batch.Bounds.End.X < 12f)).IsTrue();
    }

    [TestCase]
    public async Task Unloading_the_chunk_stops_its_effects()
    {
        _loader.Load(Chunk);

        await WaitFor(() => InstanceCount() > 0);

        _loader.Unload(Chunk);

        await WaitFor(() => InstanceCount() == 0);

        AssertThat(InstanceCount()).IsEqual(0);
    }
}
