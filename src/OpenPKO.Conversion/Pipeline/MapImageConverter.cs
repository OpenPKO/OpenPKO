using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Conversion.Pipeline.Maps;
using OpenPKO.Logging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace OpenPKO.Conversion.Pipeline
{
    public class MapImageResult(string name, ConversionOutcome outcome) : UnitResult(0, name, outcome)
    {
        public override IEnumerable<ModelArtifact> Artifacts => [];
    }

    public class MapImageConverter(ConversionSettings settings)
    {
        private const int PartTiles = MapImageRenderer.PartTiles;

        private const int PixelsPerMeter = MapImageRenderer.PixelsPerMeter;

        private const int OverviewMetersPerPixel = 4;

        private const string SceneModelFolder = "models/scene";

        private const string OverviewFile = "overview.webp";

        private const string HashFile = "map.sha256";

        private static readonly WebpEncoder Encoder = new WebpEncoder
        {
            FileFormat = WebpFileFormatType.Lossless, Method = WebpEncodingMethod.Fastest,
        };

        private readonly TableFormat _format = new TableFormat();

        public IEnumerable<MapImageResult> ConvertAll(IProgress<ConversionProgress> progress = null,
            CancellationToken cancellation = default)
        {
            if (FindMissingOutput() is { } missing)
            {
                Log.Error($"missing '{settings.Output.At(missing.Path)}', convert --kinds {missing.Kind} first");

                return [new MapImageResult(ContentKind.MapImage, ConversionOutcome.Failed)];
            }

            var terrains = new TerrainTable(ReadTable<TerrainEntry>(TerrainTable.Path));
            var sceneObjects = new SceneObjectTable(ReadTable<SceneObjectEntry>(SceneObjectTable.Path));
            var maps = ReadTable<MapEntry>(MapTable.Path);
            var withFile = maps.Where(HasMapFile).ToList();

            if (withFile.Count == 0)
            {
                Log.Error($"no map file in '{settings.Output.At("maps")}', convert --kinds {ContentKind.Map} first");

                return [new MapImageResult(ContentKind.MapImage, ConversionOutcome.Failed)];
            }

            if (withFile.Count < maps.Count)
            {
                Log.Warning($"no map file for {string.Join(", ", maps.Except(withFile).Select(entry => entry.Name))}");
            }

            return Batch.Run(withFile,
                entry => $"map images {entry.Name}",
                entry => Convert(entry, terrains, sceneObjects, cancellation),
                entry => new MapImageResult(entry.Name, ConversionOutcome.Failed),
                progress, cancellation);
        }

        public MapImageResult Convert(MapEntry entry, TerrainTable terrains, SceneObjectTable sceneObjects,
            CancellationToken cancellation = default)
        {
            var mapPath = settings.Output.At(entry.MapPath);
            var folder = Path.ChangeExtension(mapPath, null);

            Log.Info($"baking map images '{entry.Name}'");

            Directory.CreateDirectory(folder);

            foreach (var file in Directory.EnumerateFiles(folder))
            {
                File.Delete(file);
            }

            using var map = MapFileReader.Open(File.OpenRead(mapPath));
            using var overview = new Image<Rgb24>(ToOverviewPixels(map.Width), ToOverviewPixels(map.Height));
            var renderer = new MapImageRenderer(settings.Output, map, entry, terrains, sceneObjects);
            var parts = Enumerable.Range(0, renderer.PartCountY)
                .SelectMany(partY => Enumerable.Range(0, renderer.PartCountX)
                    .Select(partX => new Part(partX, partY, renderer.HasChunks(partX, partY))))
                .ToList();
            var landParts = parts.Where(part => part.HasChunks).ToList();
            var seaParts = parts.Where(part => !part.HasChunks).ToList();
            Image<Rgb24> seaOverview = null;

            Parallel.ForEach(landParts.Concat(seaParts.Take(1)),
                new ParallelOptions { CancellationToken = cancellation },
                part =>
                {
                    using var image = renderer.Render(part.X, part.Y);

                    if (!part.HasChunks)
                    {
                        seaOverview = image.Clone(context => context.Resize(PartTiles / OverviewMetersPerPixel,
                            PartTiles / OverviewMetersPerPixel, KnownResamplers.Lanczos3));

                        return;
                    }

                    var tiles = new Size(Math.Min(PartTiles, map.Width - (part.X * PartTiles)),
                        Math.Min(PartTiles, map.Height - (part.Y * PartTiles)));

                    if (tiles != new Size(PartTiles, PartTiles))
                    {
                        image.Mutate(context => context.Crop(tiles.Width * PixelsPerMeter,
                            tiles.Height * PixelsPerMeter));
                    }

                    image.SaveAsWebp(Path.Combine(folder, $"detail_{part.X}_{part.Y}.webp"), Encoder);

                    using var small = image.Clone(context => context.Resize(ToOverviewPixels(tiles.Width),
                        ToOverviewPixels(tiles.Height), KnownResamplers.Lanczos3));

                    lock (overview)
                    {
                        overview.Mutate(context => context.DrawImage(small, ToOverviewPoint(part), 1f));
                    }
                });

            if (seaOverview != null)
            {
                foreach (var part in seaParts)
                {
                    overview.Mutate(context => context.DrawImage(seaOverview, ToOverviewPoint(part), 1f));
                }

                seaOverview.Dispose();
            }

            overview.SaveAsWebp(Path.Combine(folder, OverviewFile), Encoder);

            File.WriteAllText(Path.Combine(folder, HashFile), HashMapFile(mapPath));

            return new MapImageResult(entry.Name, ConversionOutcome.Converted);
        }

        private RequiredOutput FindMissingOutput()
        {
            RequiredOutput[] required =
            [
                new RequiredOutput(ContentKind.Table, MapTable.Path),
                new RequiredOutput(ContentKind.Table, TerrainTable.Path),
                new RequiredOutput(ContentKind.Table, SceneObjectTable.Path),
                new RequiredOutput(ContentKind.Map, MapTexturePaths.MaskAtlas),
                new RequiredOutput(ContentKind.Map, MapTexturePaths.GetWaterFramePath(0)),
                new RequiredOutput(ContentKind.Scene, SceneModelFolder),
            ];

            return required.FirstOrDefault(output => !Path.Exists(settings.Output.At(output.Path)));
        }

        private List<TEntry> ReadTable<TEntry>(string contentPath) where TEntry : TableEntry
        {
            using var stream = File.OpenRead(settings.Output.At(contentPath));

            return _format.Read<TEntry>(stream);
        }

        private bool HasMapFile(MapEntry entry)
        {
            return !string.IsNullOrEmpty(entry.MapPath) && File.Exists(settings.Output.At(entry.MapPath));
        }

        private static string HashMapFile(string path)
        {
            using var stream = File.OpenRead(path);

            return System.Convert.ToHexStringLower(SHA256.HashData(stream));
        }

        private static int ToOverviewPixels(int tiles)
        {
            return (tiles + OverviewMetersPerPixel - 1) / OverviewMetersPerPixel;
        }

        private static Point ToOverviewPoint(Part part)
        {
            return new Point(part.X * PartTiles / OverviewMetersPerPixel, part.Y * PartTiles / OverviewMetersPerPixel);
        }

        private record RequiredOutput(string Kind, string Path);

        private record Part(int X, int Y, bool HasChunks);
    }
}
