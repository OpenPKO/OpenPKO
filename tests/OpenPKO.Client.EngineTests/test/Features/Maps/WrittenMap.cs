using System.IO;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Contracts.Assets.Maps;

namespace OpenPKO.Client.EngineTests.Test.Features.Maps;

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
