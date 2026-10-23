using System.IO;
using Top.Client.Features.Maps;
using Top.Contracts.Assets.Maps;

namespace Top.Client.Tests.Features.Maps;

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
