using System.IO;
using System.IO.Compression;
using System.Text;

namespace Top.Contracts.Assets.Maps
{
    public class MapFileReader
    {
        private readonly byte[] _body;

        private readonly long[] _offsets;

        private readonly int _width;

        private readonly int _height;

        private readonly int _chunkSize;

        private MapFileReader(byte[] body)
        {
            _body = body;

            using var reader = new BinaryReader(new MemoryStream(body), Encoding.UTF8);

            _width = reader.ReadInt32();
            _height = reader.ReadInt32();
            _chunkSize = reader.ReadInt32();

            if (_width <= 0 || _height <= 0 || _chunkSize <= 0)
            {
                throw new InvalidDataException(
                    $"The map size {_width} x {_height} with chunk size {_chunkSize} is not valid.");
            }

            var map = CreateMap();

            _offsets = new long[map.ChunkCountX * map.ChunkCountY];

            for (var i = 0; i < _offsets.Length; i++)
            {
                _offsets[i] = reader.ReadInt64();
            }
        }

        public static MapFileReader Read(Stream stream)
        {
            int version;

            using (var header = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true))
            {
                version = header.ReadInt32();
            }

            if (version != MapFile.Version)
            {
                throw new InvalidDataException(
                    $"Unknown map format version {version}, expected {MapFile.Version}.");
            }

            using var body = new MemoryStream();

            using (var deflated = new GZipStream(stream, CompressionMode.Decompress, leaveOpen: true))
            {
                deflated.CopyTo(body);
            }

            return new MapFileReader(body.ToArray());
        }

        public MapFile ReadChunkAt(int tileX, int tileY)
        {
            var map = CreateMap();

            if (tileX < 0 || tileY < 0 || tileX >= _width || tileY >= _height)
            {
                return map;
            }

            ReadChunkInto(map, tileX / _chunkSize, tileY / _chunkSize);

            return map;
        }

        public MapFile ReadAll()
        {
            var map = CreateMap();

            for (var chunkY = 0; chunkY < map.ChunkCountY; chunkY++)
            {
                for (var chunkX = 0; chunkX < map.ChunkCountX; chunkX++)
                {
                    ReadChunkInto(map, chunkX, chunkY);
                }
            }

            return map;
        }

        private MapFile CreateMap()
        {
            return new MapFile(_width, _height, _chunkSize);
        }

        private void ReadChunkInto(MapFile map, int chunkX, int chunkY)
        {
            var offset = _offsets[chunkY * map.ChunkCountX + chunkX];

            if (offset == 0)
            {
                return;
            }

            using var reader = new BinaryReader(new MemoryStream(_body), Encoding.UTF8);

            reader.BaseStream.Position = offset;

            map.Chunks[chunkX, chunkY] = ReadChunk(reader);
        }

        private MapChunk ReadChunk(BinaryReader reader)
        {
            var chunk = new MapChunk(_chunkSize);

            for (var i = 0; i < chunk.Tiles.Length; i++)
            {
                chunk.Tiles[i] = new MapTile
                {
                    Height = reader.ReadSingle(),
                    ColorR = reader.ReadByte(),
                    ColorG = reader.ReadByte(),
                    ColorB = reader.ReadByte(),
                    Layer0 = ReadLayer(reader),
                    Layer1 = ReadLayer(reader),
                    Layer2 = ReadLayer(reader),
                    Layer3 = ReadLayer(reader),
                    Region = reader.ReadUInt16(),
                    Island = reader.ReadByte(),
                    Cell00 = reader.ReadByte(),
                    Cell10 = reader.ReadByte(),
                    Cell01 = reader.ReadByte(),
                    Cell11 = reader.ReadByte(),
                };
            }

            var placementCount = reader.ReadInt32();

            for (var i = 0; i < placementCount; i++)
            {
                chunk.Placements.Add(new MapPlacement
                {
                    Kind = (PlacementKind)reader.ReadByte(),
                    Id = reader.ReadInt32(),
                    X = reader.ReadSingle(),
                    Y = reader.ReadSingle(),
                    HeightOffset = reader.ReadSingle(),
                    Yaw = reader.ReadSingle(),
                });
            }

            return chunk;
        }

        private static MapTileLayer ReadLayer(BinaryReader reader)
        {
            return new MapTileLayer
            {
                TerrainId = reader.ReadByte(),
                MaskIndex = reader.ReadByte(),
            };
        }
    }
}
