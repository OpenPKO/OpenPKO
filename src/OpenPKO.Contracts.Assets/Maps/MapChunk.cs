using System.Collections.Generic;

namespace OpenPKO.Contracts.Assets.Maps
{
    public class MapChunk
    {
        public readonly MapTile[] Tiles;
        public readonly List<MapPlacement> Placements = new List<MapPlacement>();

        public MapChunk(int chunkSize)
        {
            Tiles = new MapTile[chunkSize * chunkSize];
        }
    }
}
