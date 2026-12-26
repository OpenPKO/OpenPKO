using System.IO;
using System.Text;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    internal static class WaveBytes
    {
        public const ushort PcmFormat = 1;

        public const ushort AdpcmFormat = 2;

        public static byte[] Write(ushort formatTag, byte[] lastChunk = null)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            byte[] samples = [0, 0, 1, 0, 2, 0, 3, 0];
            var lastChunkLength = lastChunk == null ? 0 : 8 + lastChunk.Length;

            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(4 + 8 + 16 + 8 + samples.Length + lastChunkLength);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write(formatTag);
            writer.Write((ushort)1);
            writer.Write(22050);
            writer.Write(44100);
            writer.Write((ushort)2);
            writer.Write((ushort)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples.Length);
            writer.Write(samples);

            if (lastChunk != null)
            {
                writer.Write(Encoding.ASCII.GetBytes("bext"));
                writer.Write(lastChunk.Length);
                writer.Write(lastChunk);
            }

            writer.Flush();

            return stream.ToArray();
        }
    }
}
