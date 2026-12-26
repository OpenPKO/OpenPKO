using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Contracts.Assets.Maps
{
    public struct MapTile
    {
        public const byte UnderwaterTerrain = 22;

        public const int CellsPerTile = 2;

        public const byte BlockedBit = 0x80;

        public const ushort LandRegion = 0x1;

        public const ushort BridgeRegion = 0x8;

        public static readonly MapTile Underwater = new MapTile
        {
            Height = -2f,
            ColorR = byte.MaxValue,
            ColorG = byte.MaxValue,
            ColorB = byte.MaxValue,
            Layer0 = new MapTileLayer
            {
                TerrainId = UnderwaterTerrain,
                MaskIndex = 15,
            }
        };

        public float Height;
        public byte ColorR;
        public byte ColorG;
        public byte ColorB;
        public MapTileLayer Layer0;
        public MapTileLayer Layer1;
        public MapTileLayer Layer2;
        public MapTileLayer Layer3;
        public ushort Region;
        public byte Island;
        public byte Cell00;
        public byte Cell10;
        public byte Cell01;
        public byte Cell11;

        public readonly byte CellAt(int cellX, int cellY)
        {
            return cellX % CellsPerTile == 0
                ? (cellY % CellsPerTile == 0 ? Cell00 : Cell01)
                : (cellY % CellsPerTile == 0 ? Cell10 : Cell11);
        }

        public readonly bool IsWalkable(int cellX, int cellY, MovementTerrain terrain)
        {
            return (CellAt(cellX, cellY) & BlockedBit) == 0 && IsTerrainAllowed(terrain);
        }

        private readonly bool IsTerrainAllowed(MovementTerrain terrain)
        {
            return terrain switch
            {
                MovementTerrain.Any => true,
                MovementTerrain.Land => (Region & (LandRegion | BridgeRegion)) != 0,
                MovementTerrain.Sea => (Region & LandRegion) == 0,
                _ => false
            };
        }
    }
}
