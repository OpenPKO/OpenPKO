using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using OpenPKO.Contracts.Assets.Maps;

namespace OpenPKO.Client.Features.Maps;

public class MapChunkCache(MapFileReader file, int capacity)
{
    private readonly ConcurrentDictionary<int, CachedChunk> _chunks = [];

    private readonly Lock _lock = new();

    private readonly ThreadLocal<CachedChunk?> _lastChunk = new();

    public MapChunk Find(int chunkX, int chunkY)
    {
        var key = (chunkY * file.ChunkCountX) + chunkX;

        if (_lastChunk.Value is { } lastChunk && lastChunk.Key == key)
        {
            return lastChunk.Chunk;
        }

        if (_chunks.TryGetValue(key, out var cached))
        {
            return Use(cached);
        }

        var chunk = file.ReadChunk(chunkX, chunkY);

        lock (_lock)
        {
            if (_chunks.TryGetValue(key, out cached))
            {
                return Use(cached);
            }

            if (_chunks.Count >= capacity)
            {
                _chunks.TryRemove(_chunks.Values.MinBy(entry => entry.LastUse)!.Key, out _);
            }

            _chunks[key] = new CachedChunk(key, chunk);

            return Use(_chunks[key]);
        }
    }

    private MapChunk Use(CachedChunk cached)
    {
        cached.LastUse = Stopwatch.GetTimestamp();
        _lastChunk.Value = cached;

        return cached.Chunk;
    }

    private record CachedChunk(int Key, MapChunk Chunk)
    {
        public long LastUse { get; set; }
    }
}
