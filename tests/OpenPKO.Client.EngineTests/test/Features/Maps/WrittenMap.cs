using System.IO;
using Top.Client.Features.Maps;
using Top.Contracts.Assets.Maps;

namespace Top.Client.EngineTests.Test.Features.Maps;

public static class WrittenMap
{
    public static MapGrid Read(MapFile map)
    {
        var stream = new MemoryStream();

        map.Write(stream);
        stream.Position = 0;

        return new MapGrid(MapFileReader.Open(stream), chunkCacheCapacity: 16);
    }
}
