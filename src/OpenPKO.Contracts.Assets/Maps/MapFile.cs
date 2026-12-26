using System.Collections.Generic;
using System.IO;
using System.Text;
using K4os.Compression.LZ4;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Contracts.Assets.Maps
{
    public class MapFile
    {
        public const int Version = 1;

        public const int AreaCount = 256;

        private const int AreaLabelLength = sizeof(byte) + (2 * sizeof(ushort));

        public readonly int Width;
        public readonly int Height;
        public readonly int ChunkSize;
        public readonly MapChunk[,] Chunks;
        public readonly AreaRule[] AreaRules = new AreaRule[AreaCount];
        public readonly List<AreaLabel> AreaLabels = new List<AreaLabel>();
        public readonly List<int> ModelIds = new List<int>();
        public readonly List<int> EffectIds = new List<int>();
        public readonly List<int> TerrainIds = new List<int>();

        public MapFile(int width, int height, int chunkSize)
        {
            Width = width;
            Height = height;
            ChunkSize = chunkSize;
            Chunks = new MapChunk[ChunkCountX, ChunkCountY];
        }

        public int ChunkCountX => (Width + ChunkSize - 1) / ChunkSize;
        public int ChunkCountY => (Height + ChunkSize - 1) / ChunkSize;

        public void Write(Stream stream)
        {
            var blobs = new byte[ChunkCountX * ChunkCountY][];

            for (var chunkY = 0; chunkY < ChunkCountY; chunkY++)
            {
                for (var chunkX = 0; chunkX < ChunkCountX; chunkX++)
                {
                    var chunk = Chunks[chunkX, chunkY];

                    if (chunk != null)
                    {
                        blobs[(chunkY * ChunkCountX) + chunkX] = Compress(chunk);
                    }
                }
            }

            var graphBlob = CompressGraphs();

            using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

            writer.Write(Version);
            writer.Write(Width);
            writer.Write(Height);
            writer.Write(ChunkSize);

            foreach (var rule in AreaRules)
            {
                writer.Write((byte)rule);
            }

            writer.Write(AreaLabels.Count);

            foreach (var label in AreaLabels)
            {
                writer.Write(label.AreaId);
                writer.Write(label.X);
                writer.Write(label.Y);
            }

            WriteIds(writer, ModelIds);
            WriteIds(writer, EffectIds);
            WriteIds(writer, TerrainIds);

            var offset = (long)(4 * sizeof(int)) + AreaCount + sizeof(int) + (AreaLabelLength * AreaLabels.Count)
                         + (sizeof(int) * (3 + ModelIds.Count + EffectIds.Count + TerrainIds.Count))
                         + (2L * sizeof(uint) * (blobs.Length + 1));

            foreach (var blob in blobs)
            {
                writer.Write(blob == null ? 0u : checked((uint)offset));
                writer.Write(blob == null ? 0u : (uint)blob.Length);

                offset += blob?.Length ?? 0;
            }

            writer.Write(checked((uint)offset));
            writer.Write((uint)graphBlob.Length);

            foreach (var blob in blobs)
            {
                if (blob != null)
                {
                    writer.Write(blob);
                }
            }

            writer.Write(graphBlob);
        }

        private static void WriteGraph(BinaryWriter writer, NavigationGraph graph)
        {
            foreach (var count in graph.NodeCounts)
            {
                writer.Write(count);
            }

            foreach (var center in graph.Centers)
            {
                WriteCell(writer, center);
            }

            writer.Write(graph.Edges.Count);

            foreach (var edge in graph.Edges)
            {
                writer.Write(edge.First);
                writer.Write(edge.Second);
                WriteCell(writer, edge.Crossing);
            }
        }

        private static void WriteCell(BinaryWriter writer, MapCell cell)
        {
            writer.Write(cell.X);
            writer.Write(cell.Y);
        }

        private static void WriteIds(BinaryWriter writer, List<int> ids)
        {
            writer.Write(ids.Count);

            foreach (var id in ids)
            {
                writer.Write(id);
            }
        }

        private byte[] CompressGraphs()
        {
            using var body = new MemoryStream();

            using (var writer = new BinaryWriter(body, Encoding.UTF8, leaveOpen: true))
            {
                WriteGraph(writer, new NavigationGraphBuilder(this, MovementTerrain.Land).Build());
                WriteGraph(writer, new NavigationGraphBuilder(this, MovementTerrain.Sea).Build());
            }

            return LZ4Pickler.Pickle(body.GetBuffer(), 0, (int)body.Length, LZ4Level.L12_MAX);
        }

        private static byte[] Compress(MapChunk chunk)
        {
            using var body = new MemoryStream();

            using (var writer = new BinaryWriter(body, Encoding.UTF8, leaveOpen: true))
            {
                WriteChunk(writer, chunk);
            }

            return LZ4Pickler.Pickle(body.GetBuffer(), 0, (int)body.Length, LZ4Level.L12_MAX);
        }

        private static void WriteChunk(BinaryWriter writer, MapChunk chunk)
        {
            foreach (var tile in chunk.Tiles)
            {
                writer.Write(tile.Height);
                writer.Write(tile.ColorR);
                writer.Write(tile.ColorG);
                writer.Write(tile.ColorB);
                WriteLayer(writer, tile.Layer0);
                WriteLayer(writer, tile.Layer1);
                WriteLayer(writer, tile.Layer2);
                WriteLayer(writer, tile.Layer3);
                writer.Write(tile.Region);
                writer.Write(tile.Island);
                writer.Write(tile.Cell00);
                writer.Write(tile.Cell10);
                writer.Write(tile.Cell01);
                writer.Write(tile.Cell11);
            }

            writer.Write(chunk.Placements.Count);

            foreach (var placement in chunk.Placements)
            {
                writer.Write((byte)placement.Kind);
                writer.Write(placement.Id);
                writer.Write(placement.X);
                writer.Write(placement.Y);
                writer.Write(placement.HeightOffset);
                writer.Write(placement.Yaw);
            }
        }

        private static void WriteLayer(BinaryWriter writer, MapTileLayer layer)
        {
            writer.Write(layer.TerrainId);
            writer.Write(layer.MaskIndex);
        }
    }
}
