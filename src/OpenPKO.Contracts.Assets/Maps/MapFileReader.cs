using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using K4os.Compression.LZ4;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Contracts.Assets.Maps
{
    public class MapFileReader : IDisposable
    {
        private const int TileLength = 22;

        private const int PlacementLength = 21;

        private const int HeaderBufferSize = 1 << 16;

        private const int CellLength = 2 * sizeof(ushort);

        private const int EdgeLength = (2 * sizeof(int)) + CellLength;

        private readonly Stream _stream;

        private readonly Blob[] _blobs;

        private readonly Blob _graphBlob;

        private MapFileReader(Stream stream)
        {
            _stream = stream;

            using var reader = new BinaryReader(new BufferedStream(stream, HeaderBufferSize), Encoding.UTF8,
                leaveOpen: true);

            var version = reader.ReadInt32();

            if (version != MapFile.Version)
            {
                throw new InvalidDataException(
                    $"Unknown map format version {version}, expected {MapFile.Version}.");
            }

            Width = reader.ReadInt32();
            Height = reader.ReadInt32();
            ChunkSize = reader.ReadInt32();

            if (Width <= 0 || Height <= 0 || ChunkSize <= 0)
            {
                throw new InvalidDataException(
                    $"The map size {Width} x {Height} with chunk size {ChunkSize} is not valid.");
            }

            AreaRules = reader.ReadBytes(MapFile.AreaCount).Select(rule => (AreaRule)rule).ToArray();
            AreaLabels = ReadAreaLabels(reader);
            ModelIds = ReadIds(reader);
            EffectIds = ReadIds(reader);
            TerrainIds = ReadIds(reader);

            if ((long)ChunkCountX * ChunkCountY * 2 * sizeof(uint) > stream.Length)
            {
                throw new InvalidDataException($"The map size {Width} x {Height} is larger than the file.");
            }

            _blobs = new Blob[ChunkCountX * ChunkCountY];

            for (var i = 0; i < _blobs.Length; i++)
            {
                _blobs[i] = new Blob(reader.ReadUInt32(), reader.ReadUInt32());
            }

            _graphBlob = new Blob(reader.ReadUInt32(), reader.ReadUInt32());
        }

        public int Width { get; }
        public int Height { get; }
        public int ChunkSize { get; }
        public int ChunkCountX => (Width + ChunkSize - 1) / ChunkSize;
        public int ChunkCountY => (Height + ChunkSize - 1) / ChunkSize;
        public IReadOnlyList<AreaRule> AreaRules { get; }
        public IReadOnlyList<AreaLabel> AreaLabels { get; }
        public IReadOnlyList<int> ModelIds { get; }
        public IReadOnlyList<int> EffectIds { get; }
        public IReadOnlyList<int> TerrainIds { get; }

        public static MapFileReader Open(Stream stream)
        {
            try
            {
                return new MapFileReader(stream);
            }
            catch
            {
                stream.Dispose();

                throw;
            }
        }

        public bool HasChunk(int chunkX, int chunkY)
        {
            return chunkX >= 0 && chunkY >= 0 && chunkX < ChunkCountX && chunkY < ChunkCountY
                   && _blobs[(chunkY * ChunkCountX) + chunkX].Length > 0;
        }

        public MapChunk ReadChunk(int chunkX, int chunkY)
        {
            if (!HasChunk(chunkX, chunkY))
            {
                return null;
            }

            var body = ReadBlob(_blobs[(chunkY * ChunkCountX) + chunkX], $"The chunk {chunkX}, {chunkY}");

            return DecodeChunk(body, chunkX, chunkY);
        }

        public NavigationGraph ReadNavigationGraph(MovementTerrain terrain)
        {
            if (terrain is not (MovementTerrain.Land or MovementTerrain.Sea) || _graphBlob.Length == 0)
            {
                return null;
            }

            var body = ReadBlob(_graphBlob, "The navigation graph");

            using var reader = new BinaryReader(new MemoryStream(body), Encoding.UTF8);

            var land = DecodeGraph(reader);

            return terrain == MovementTerrain.Land ? land : DecodeGraph(reader);
        }

        public void Dispose()
        {
            lock (_stream)
            {
                _stream.Dispose();
            }
        }

        private byte[] ReadBlob(Blob blob, string name)
        {
            var compressed = new byte[blob.Length];

            lock (_stream)
            {
                if ((long)blob.Offset + blob.Length > _stream.Length)
                {
                    throw new InvalidDataException($"{name} ends past the end of the map file.");
                }

                _stream.Position = blob.Offset;
                _stream.ReadExactly(compressed);
            }

            return LZ4Pickler.Unpickle(compressed);
        }

        private NavigationGraph DecodeGraph(BinaryReader reader)
        {
            var counts = ReadNodeCounts(reader, ChunkCountX * ChunkCountY);
            var nodeCount = counts.Sum(count => count);

            if (Remaining(reader) < ((long)CellLength * nodeCount) + sizeof(int))
            {
                throw new InvalidDataException("The navigation graph is shorter than its nodes.");
            }

            var centers = Enumerable.Range(0, nodeCount).Select(_ => ReadCell(reader)).ToArray();
            var edgeCount = reader.ReadInt32();

            if (edgeCount < 0 || Remaining(reader) < (long)EdgeLength * edgeCount)
            {
                throw new InvalidDataException($"The navigation graph is shorter than its {edgeCount} edges.");
            }

            var edges = Enumerable.Range(0, edgeCount)
                .Select(_ => new NavigationEdge(reader.ReadInt32(), reader.ReadInt32(), ReadCell(reader)))
                .ToArray();

            if (edges.Any(edge => edge.First < 0 || edge.Second < 0 || edge.First >= nodeCount
                                  || edge.Second >= nodeCount))
            {
                throw new InvalidDataException("A navigation graph edge joins a node that does not exist.");
            }

            return new NavigationGraph(counts, centers, edges);
        }

        private static byte[] ReadNodeCounts(BinaryReader reader, int length)
        {
            var bytes = reader.ReadBytes(length);

            if (bytes.Length != length)
            {
                throw new InvalidDataException("The navigation graph is shorter than its chunk counts.");
            }

            return bytes;
        }

        private static long Remaining(BinaryReader reader)
        {
            return reader.BaseStream.Length - reader.BaseStream.Position;
        }

        private static MapCell ReadCell(BinaryReader reader)
        {
            return new MapCell(reader.ReadUInt16(), reader.ReadUInt16());
        }

        private static AreaLabel[] ReadAreaLabels(BinaryReader reader)
        {
            var count = reader.ReadInt32();

            if (count < 0 || count > MapFile.AreaCount)
            {
                throw new InvalidDataException($"The area label count {count} is not valid.");
            }

            return Enumerable.Range(0, count)
                .Select(_ => new AreaLabel(reader.ReadByte(), reader.ReadUInt16(), reader.ReadUInt16()))
                .ToArray();
        }

        private static int[] ReadIds(BinaryReader reader)
        {
            var count = reader.ReadInt32();

            if (count < 0)
            {
                throw new InvalidDataException($"The id list length {count} is not valid.");
            }

            return Enumerable.Range(0, count).Select(_ => reader.ReadInt32()).ToArray();
        }

        private MapChunk DecodeChunk(byte[] body, int chunkX, int chunkY)
        {
            using var reader = new BinaryReader(new MemoryStream(body), Encoding.UTF8);

            var chunk = new MapChunk(ChunkSize);
            var tilesLength = TileLength * chunk.Tiles.Length;

            if (body.Length < tilesLength + sizeof(int))
            {
                throw new InvalidDataException($"The chunk {chunkX}, {chunkY} is shorter than its tiles.");
            }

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

            if (placementCount < 0 || body.Length != tilesLength + sizeof(int) + (PlacementLength * placementCount))
            {
                throw new InvalidDataException(
                    $"The chunk {chunkX}, {chunkY} length does not match its {placementCount} placements.");
            }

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

        private readonly record struct Blob(uint Offset, uint Length);
    }
}
