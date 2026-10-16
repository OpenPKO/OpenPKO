using System.IO;
using System.IO.Compression;
using System.Text;

namespace Top.Contracts.Assets.Maps
{
    public class MapFile
    {
        public const int Version = 1;

        public readonly int Width;
        public readonly int Height;
        public readonly int ChunkSize;
        public readonly MapChunk[,] Chunks;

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
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(Version);
            }

            using var body = new MemoryStream();

            WriteBody(body);

            body.Position = 0;

            using var deflated = new GZipStream(stream, CompressionLevel.Optimal, leaveOpen: true);

            body.CopyTo(deflated);
        }

        private void WriteBody(Stream stream)
        {
            using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

            writer.Write(Width);
            writer.Write(Height);
            writer.Write(ChunkSize);

            var tablePosition = stream.Position;

            for (var i = 0; i < ChunkCountX * ChunkCountY; i++)
            {
                writer.Write(0L);
            }

            var offsets = new long[ChunkCountX * ChunkCountY];

            for (var chunkY = 0; chunkY < ChunkCountY; chunkY++)
            {
                for (var chunkX = 0; chunkX < ChunkCountX; chunkX++)
                {
                    var chunk = Chunks[chunkX, chunkY];

                    if (chunk == null)
                    {
                        continue;
                    }

                    offsets[chunkY * ChunkCountX + chunkX] = stream.Position;
                    WriteChunk(writer, chunk);
                }
            }

            var end = stream.Position;
            stream.Position = tablePosition;

            foreach (var offset in offsets)
            {
                writer.Write(offset);
            }

            stream.Position = end;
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

        public static MapFile Read(Stream stream)
        {
            return MapFileReader.Read(stream).ReadAll();
        }
    }
}
