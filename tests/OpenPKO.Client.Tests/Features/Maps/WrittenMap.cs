using System.IO;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Contracts.Assets.Maps;

namespace OpenPKO.Client.Tests.Features.Maps;

public static class WrittenMap
{
    public static MapGrid Read(MapFile map, int chunkCacheCapacity = 64)
    {
        var stream = new MemoryStream();

        map.Write(stream);
        stream.Position = 0;

        return new MapGrid(MapFileReader.Open(stream), chunkCacheCapacity);
    }
}
