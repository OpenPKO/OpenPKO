using System.Collections.Generic;
using System.IO;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// Finds the content path of a musicinfo sound or music track for the table units that keep a file path. An id
    /// of 0 or less is no sound. A missing musicinfo row or file, or a sound that the audio kind skips, gives no path
    /// and a warning.
    /// </summary>
    public class SoundFileLookup(ClientTables tables, SourcePaths source)
    {
        private const int NoSound = 0;

        private readonly Dictionary<string, bool> _skippedFiles = new();

        public string Find(int soundId, string row, string consequence)
        {
            if (soundId <= NoSound)
            {
                return null;
            }

            var path = tables.FindSoundPath(soundId);

            if (string.IsNullOrEmpty(path))
            {
                Log.Warning($"{row}: sound {soundId} has no musicinfo row, {consequence}");

                return null;
            }

            var contentPath = path.Replace('\\', '/').ToLowerInvariant();
            var file = source.File(contentPath);

            if (!File.Exists(file))
            {
                Log.Warning($"{row}: no sound file '{contentPath}', {consequence}");

                return null;
            }

            if (IsSkipped(contentPath, file))
            {
                Log.Warning($"{row}: sound file '{contentPath}' is not PCM and is not converted, {consequence}");

                return null;
            }

            return contentPath;
        }

        private bool IsSkipped(string contentPath, string file)
        {
            if (!_skippedFiles.TryGetValue(contentPath, out var skipped))
            {
                skipped = AudioConverter.SkipsSound(contentPath, File.ReadAllBytes(file));
                _skippedFiles[contentPath] = skipped;
            }

            return skipped;
        }
    }
}
