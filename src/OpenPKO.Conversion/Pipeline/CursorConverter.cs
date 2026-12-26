using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OpenPKO.Conversion.Textures;
using OpenPKO.Legacy.MindPower;
using OpenPKO.Legacy.MindPower.Cursors;
using OpenPKO.Legacy.MindPower.Textures;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline
{
    /// <summary>
    /// What converting one cursor came to.
    /// </summary>
    public class CursorResult(string key, ConversionOutcome outcome) : UnitResult(0, key, outcome)
    {
        public override IEnumerable<ModelArtifact> Artifacts => [];
    }

    /// <summary>
    /// Converts the original client's .ani cursors into one PNG sprite sheet for each
    /// cursor key, each unique frame once from left to right, with steps for
    /// the play order when the file has a seq chunk, the duration of each step
    /// in milliseconds and a hotspot for each frame when they differ, and
    /// replaces the cursors group of the theme.json beside them, and nothing
    /// else in that file. The output root is the theme folder, so image paths
    /// are relative to it.
    /// </summary>
    public class CursorConverter(ConversionSettings settings)
    {
        private const string Extension = ".ani";

        private const string GroupName = "cursors";

        private const double MillisecondsPerJiffy = 1000.0 / 60;

        private static readonly IReadOnlyList<CursorUnit> Units =
        [
            new("normal", "normal"),
            new("mouseon", "active"),
            new("mouseclick", "click"),
            new("drag", "drag"),
            new("vertical", "vertical"),
            new("wait", "wait"),
            new("forbid", "forbid"),
            new("attack", "attack"),
            new("skill", "skill"),
            new("land", "land"),
            new("sail", "board"),
            new("pick", "pick"),
            new("camera", "camera"),
            new("chat", "chat"),
            new("mouseright", "player"),
            new("hide", "hide"),
            new("search", "search"),
            new("block", "block"),
            new("repair", "repair"),
            new("feed", "feed"),
            new("vertical", "horizontal", 90),
            new("vertical", "forward-diagonal", 45),
            new("vertical", "backward-diagonal", -45)
        ];

        public IEnumerable<CursorResult> ConvertAll(IProgress<ConversionProgress> progress = null,
            CancellationToken cancellation = default)
        {
            var entries = new List<(string Key, JObject Entry)>();

            foreach (var result in Batch.Run(Units,
                         unit => $"cursor {unit.File}",
                         unit => Convert(unit, entries),
                         unit => new CursorResult(unit.Key, ConversionOutcome.Failed),
                         progress, cancellation))
            {
                yield return result;
            }

            if (!cancellation.IsCancellationRequested)
            {
                WriteMetadata(entries);
            }
        }

        private CursorResult Convert(CursorUnit unit, List<(string Key, JObject Entry)> entries)
        {
            var (file, key, rotation) = unit;
            var source = settings.Source.Cursor(file + Extension);

            if (!File.Exists(source))
            {
                Log.Error($"no source file for cursor '{file}'");

                return new CursorResult(key, ConversionOutcome.Failed);
            }

            Log.Info($"converting cursor '{file}' as '{key}'");

            AnimatedCursor cursor;

            try
            {
                cursor = AnimatedCursorReader.Read(File.ReadAllBytes(source));
            }
            catch (InvalidDataException exception)
            {
                Log.Error($"cursor '{source}'", exception);

                return new CursorResult(key, ConversionOutcome.Failed);
            }

            var contentPath = OutputPaths.CursorContentPath(key);
            var (unique, steps) = FindUniqueFrames(cursor);

            if (rotation != 0)
            {
                unique = CursorRotation.Rotate(unique, rotation);
            }

            entries.Add((key, CreateEntry(contentPath, unique, steps, cursor.StepDurations)));

            var path = settings.Output.At(contentPath);

            if (!settings.Overwrite && File.Exists(path))
            {
                return new CursorResult(key, ConversionOutcome.Skipped);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, PngWriter.Write(BuildSpriteSheet(unique)));

            return new CursorResult(key, ConversionOutcome.Converted);
        }

        private static (IReadOnlyList<CursorFrame> Unique, IReadOnlyList<int> Steps) FindUniqueFrames(
            AnimatedCursor cursor)
        {
            if (cursor.Steps == null)
            {
                return (cursor.Frames, null);
            }

            var unique = new List<CursorFrame>();
            var uniqueIndexes = new List<int>();

            foreach (var frame in cursor.Frames)
            {
                var index = unique.FindIndex(other => IsSameFrame(other, frame));

                if (index < 0)
                {
                    index = unique.Count;
                    unique.Add(frame);
                }

                uniqueIndexes.Add(index);
            }

            return (unique, cursor.Steps.Select(step => uniqueIndexes[step]).ToArray());
        }

        private static bool IsSameFrame(CursorFrame first, CursorFrame second)
        {
            return first.HotspotX == second.HotspotX && first.HotspotY == second.HotspotY &&
                   first.Image.Pixels.AsSpan().SequenceEqual(second.Image.Pixels);
        }

        private static JObject CreateEntry(string contentPath, IReadOnlyList<CursorFrame> frames,
            IReadOnlyList<int> steps, IReadOnlyList<int> stepDurations)
        {
            var first = frames[0];
            var entry = new JObject
            {
                ["image"] = contentPath,
                ["frame"] = new JArray(first.Image.Width, first.Image.Height),
                ["hotspot"] = CreateHotspot(frames)
            };

            if (steps is { Count: > 1 })
            {
                entry["steps"] = new JArray(steps);
            }

            if (stepDurations.Count > 1)
            {
                entry["ms"] = CreateDurations(stepDurations);
            }

            return entry;
        }

        private static JToken CreateHotspot(IReadOnlyList<CursorFrame> frames)
        {
            var hotspots = frames.Select(frame => new JArray(frame.HotspotX, frame.HotspotY)).ToArray();

            return hotspots.All(hotspot => JToken.DeepEquals(hotspot, hotspots[0]))
                ? hotspots[0]
                : new JArray(hotspots);
        }

        private static JToken CreateDurations(IReadOnlyList<int> stepDurations)
        {
            var milliseconds = stepDurations
                .Select(jiffies => (int)Math.Round(jiffies * MillisecondsPerJiffy, MidpointRounding.AwayFromZero))
                .ToArray();

            return milliseconds.All(duration => duration == milliseconds[0])
                ? new JValue(milliseconds[0])
                : new JArray(milliseconds);
        }

        private static RgbaImage BuildSpriteSheet(IReadOnlyList<CursorFrame> frames)
        {
            var width = frames[0].Image.Width;
            var height = frames[0].Image.Height;
            var stripWidth = width * frames.Count;
            var pixels = new Rgba32[stripWidth * height];

            for (var i = 0; i < frames.Count; i++)
            {
                for (var y = 0; y < height; y++)
                {
                    Array.Copy(frames[i].Image.Pixels, y * width, pixels, (y * stripWidth) + (i * width), width);
                }
            }

            return new RgbaImage(stripWidth, height, pixels);
        }


        private void WriteMetadata(IReadOnlyList<(string Key, JObject Entry)> entries)
        {
            var path = settings.Output.ThemeFile;
            var text = File.Exists(path) ? File.ReadAllText(path) : "{\n}\n";
            var lines = entries.Select(entry =>
                $"\t{JsonConvert.ToString(entry.Key)}: {entry.Entry.ToString(Formatting.None)}");
            var group = "{\n" + string.Join(",\n", lines) + "\n  }";

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, ReplaceGroup(text, group));
        }

        private static string ReplaceGroup(string text, string group)
        {
            using var reader = new JsonTextReader(new StringReader(text));

            while (reader.Read())
            {
                if (reader.TokenType != JsonToken.PropertyName || reader.Depth != 1 ||
                    (string)reader.Value != GroupName)
                {
                    continue;
                }

                reader.Read();

                if (reader.TokenType != JsonToken.StartObject)
                {
                    throw new InvalidDataException($"the {GroupName} property of the theme file is not an object");
                }

                var start = IndexAfterToken(text, reader) - 1;

                reader.Skip();

                return text.Substring(0, start) + group + text.Substring(IndexAfterToken(text, reader));
            }

            var close = text.LastIndexOf('}');

            if (close < 0)
            {
                throw new InvalidDataException("the theme file is not a JSON object");
            }

            var before = text.Substring(0, close).TrimEnd();
            var separator = before.EndsWith("{") ? "" : ",";

            return $"{before}{separator}\n  \"{GroupName}\": {group}\n{text.Substring(close)}";
        }

        private static int IndexAfterToken(string text, JsonTextReader reader)
        {
            var lineStart = 0;

            for (var line = 1; line < reader.LineNumber; line++)
            {
                lineStart = text.IndexOf('\n', lineStart) + 1;
            }

            return lineStart + reader.LinePosition;
        }

        private record CursorUnit(string File, string Key, int Rotation = 0);
    }
}
