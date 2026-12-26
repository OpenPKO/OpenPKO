using System.Linq;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Contracts.Assets.Maps;

namespace OpenPKO.Client.Tests.Features.Maps;

public class ChunkStreamerTests
{
    private const int ChunkSize = 4;

    private const int MapSize = 32;

    private static readonly Vector2 FirstCenter = new Vector2(6f, 6f);

    private static readonly Vector2I[] ChunksAroundFirstCenter = ChunkBlockAround(new Vector2I(1, 1));

    private static readonly Vector2 SecondCenter = new Vector2(26f, 26f);

    private static readonly Vector2I[] ChunksAroundSecondCenter = ChunkBlockAround(new Vector2I(6, 6));

    private RecordingChunkLoader _firstLoader;

    private ChunkStreamer _streamer;

    [SetUp]
    public void CreateStreamer()
    {
        _firstLoader = new RecordingChunkLoader();
        _streamer = CreateStreamer(viewRadius: 0f, _firstLoader);
    }

    [Test]
    public void A_chunk_one_chunk_size_past_the_view_radius_loads()
    {
        var loader = new RecordingChunkLoader();

        CreateStreamer(viewRadius: 2f, loader).SetCenter(FirstCenter);

        Assert.That(loader.Loads, Does.Contain(new Vector2I(3, 1)));
        Assert.That(loader.Loads, Does.Not.Contain(new Vector2I(4, 1)));
    }

    [Test]
    public void Chunks_load_nearest_to_the_center_first()
    {
        var loader = new RecordingChunkLoader();

        CreateStreamer(viewRadius: 8f, loader).SetCenter(FirstCenter);

        Assert.That(loader.Loads.Select(chunk => DistanceToCenter(chunk, FirstCenter)), Is.Ordered);
        Assert.That(loader.Loads[0], Is.EqualTo(new Vector2I(1, 1)));
    }

    [Test]
    public void A_loader_added_while_chunks_are_loaded_receives_a_load_for_each_loaded_chunk()
    {
        _streamer.SetCenter(FirstCenter);

        var lateLoader = new RecordingChunkLoader();

        _streamer.AddLoader(lateLoader);

        Assert.That(lateLoader.Loads, Is.EquivalentTo(ChunksAroundFirstCenter));
        Assert.That(lateLoader.Unloads, Is.Empty);
    }

    [Test]
    public void A_loader_added_late_receives_the_loads_and_unloads_of_later_moves()
    {
        _streamer.SetCenter(FirstCenter);

        var lateLoader = new RecordingChunkLoader();

        _streamer.AddLoader(lateLoader);
        lateLoader.Forget();

        _streamer.SetCenter(SecondCenter);

        Assert.That(lateLoader.Unloads, Is.EquivalentTo(ChunksAroundFirstCenter));
        Assert.That(lateLoader.Loads, Is.EquivalentTo(ChunksAroundSecondCenter));
    }

    [Test]
    public void A_removed_loader_receives_an_unload_for_each_loaded_chunk()
    {
        _streamer.SetCenter(FirstCenter);
        _firstLoader.Forget();

        _streamer.RemoveLoader(_firstLoader);

        Assert.That(_firstLoader.Unloads, Is.EquivalentTo(ChunksAroundFirstCenter));
        Assert.That(_firstLoader.Loads, Is.Empty);
    }

    [Test]
    public void A_removed_loader_receives_no_more_calls()
    {
        _streamer.SetCenter(FirstCenter);
        _streamer.RemoveLoader(_firstLoader);
        _firstLoader.Forget();

        _streamer.SetCenter(SecondCenter);
        _streamer.UnloadAll();

        Assert.That(_firstLoader.Loads, Is.Empty);
        Assert.That(_firstLoader.Unloads, Is.Empty);
    }

    private static ChunkStreamer CreateStreamer(float viewRadius, RecordingChunkLoader loader)
    {
        return new ChunkStreamer(WrittenMap.Read(new MapFile(MapSize, MapSize, ChunkSize)), viewRadius, loader);
    }

    private static Vector2I[] ChunkBlockAround(Vector2I middle)
    {
        return Enumerable.Range(-1, 3)
            .SelectMany(y => Enumerable.Range(-1, 3).Select(x => middle + new Vector2I(x, y)))
            .ToArray();
    }

    private static float DistanceToCenter(Vector2I chunk, Vector2 center)
    {
        return ((new Vector2(chunk.X + 0.5f, chunk.Y + 0.5f) * ChunkSize) - center).Length();
    }
}
