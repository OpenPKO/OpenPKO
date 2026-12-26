using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline
{
    /// <summary>
    /// What copying one audio file came to.
    /// </summary>
    public class AudioResult(string name, ConversionOutcome outcome) : UnitResult(0, name, outcome)
    {
        public override IEnumerable<ModelArtifact> Artifacts => [];
    }

    /// <summary>
    /// Copies the original music tracks (music/*.ogg) and the sounds under
    /// music/sound unchanged, in the original folder layout. A sound that is
    /// not PCM is skipped with a warning, because the original sound loader
    /// rejects it (DSoundManager.cpp). A sound whose last chunk has an odd
    /// size and no pad byte gets the pad byte, because Godot reads past the
    /// end of the file without it.
    /// </summary>
    public class AudioConverter(ConversionSettings settings)
    {
        private const string MusicFolder = "music";

        private const string SoundFolder = "sound";

        private const string MusicExtension = ".ogg";

        private const string SoundExtension = ".wav";

        private const ushort PcmFormat = 1;

        public IEnumerable<AudioResult> ConvertAll(IProgress<ConversionProgress> progress = null,
            CancellationToken cancellation = default)
        {
            return Batch.Run(FindUnits(),
                unit => $"audio {unit.ContentPath}",
                Convert,
                unit => new AudioResult(unit.ContentPath, ConversionOutcome.Failed),
                progress, cancellation);
        }

        private IReadOnlyList<AudioUnit> FindUnits()
        {
            var musicFolder = settings.Source.File(MusicFolder);

            if (!Directory.Exists(musicFolder))
            {
                return [];
            }

            var soundFolder = CaseInsensitivePath.Find(musicFolder, SoundFolder);
            var tracks = FindFiles(musicFolder, MusicExtension, SearchOption.TopDirectoryOnly);
            var sounds = Directory.Exists(soundFolder)
                ? FindFiles(soundFolder, SoundExtension, SearchOption.AllDirectories)
                : [];

            return tracks.Concat(sounds)
                .Select(source => new AudioUnit(source, ContentPath(source)))
                .OrderBy(unit => unit.ContentPath, StringComparer.Ordinal)
                .ToArray();
        }

        private static IEnumerable<string> FindFiles(string folder, string extension, SearchOption option)
        {
            return Directory.EnumerateFiles(folder, "*", option)
                .Where(file => Path.GetExtension(file).Equals(extension, StringComparison.OrdinalIgnoreCase));
        }

        private string ContentPath(string source)
        {
            return Path.GetRelativePath(settings.ClientRoot, source)
                .Replace(Path.DirectorySeparatorChar, '/')
                .ToLowerInvariant();
        }

        private AudioResult Convert(AudioUnit unit)
        {
            var path = settings.Output.At(unit.ContentPath);

            if (!settings.Overwrite && File.Exists(path))
            {
                return new AudioResult(unit.ContentPath, ConversionOutcome.Skipped);
            }

            var bytes = File.ReadAllBytes(unit.Source);

            if (SkipsSound(unit.ContentPath, bytes))
            {
                Log.Warning($"skipped sound '{unit.ContentPath}': it is not PCM "
                            + $"(format {ReadWaveFormat(bytes)?.ToString() ?? "unknown"}), "
                            + "and the original does not play it");

                return new AudioResult(unit.ContentPath, ConversionOutcome.Skipped);
            }

            if (unit.ContentPath.EndsWith(SoundExtension, StringComparison.Ordinal))
            {
                bytes = PadLastChunk(bytes);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);

            return new AudioResult(unit.ContentPath, ConversionOutcome.Converted);
        }

        public static bool SkipsSound(string contentPath, byte[] bytes)
        {
            return contentPath.EndsWith(SoundExtension, StringComparison.Ordinal) && ReadWaveFormat(bytes) != PcmFormat;
        }

        private static ushort? ReadWaveFormat(byte[] bytes)
        {
            if (bytes.Length < 12 || Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF"
                                  || Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE")
            {
                return null;
            }

            var offset = 12;

            while (offset + 8 <= bytes.Length)
            {
                var chunkType = Encoding.ASCII.GetString(bytes, offset, 4);
                var chunkSize = BitConverter.ToInt32(bytes, offset + 4);

                if (chunkType == "fmt " && offset + 10 <= bytes.Length)
                {
                    return BitConverter.ToUInt16(bytes, offset + 8);
                }

                if (chunkSize < 0)
                {
                    return null;
                }

                offset += 8 + chunkSize + (chunkSize & 1);
            }

            return null;
        }

        private static byte[] PadLastChunk(byte[] bytes)
        {
            var offset = 12;

            while (offset + 8 <= bytes.Length)
            {
                var chunkSize = BitConverter.ToInt32(bytes, offset + 4);

                if (chunkSize < 0)
                {
                    return bytes;
                }

                var end = offset + 8 + chunkSize;

                if (end == bytes.Length && (chunkSize & 1) == 1)
                {
                    var padded = new byte[bytes.Length + 1];

                    bytes.CopyTo(padded, 0);
                    BitConverter.GetBytes(padded.Length - 8).CopyTo(padded, 4);

                    return padded;
                }

                offset = end + (chunkSize & 1);
            }

            return bytes;
        }

        private record AudioUnit(string Source, string ContentPath);
    }
}
