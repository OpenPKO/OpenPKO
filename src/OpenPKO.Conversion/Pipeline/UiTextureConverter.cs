using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using OpenPKO.Contracts.Assets.Ui;
using OpenPKO.Conversion.Textures;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline
{
    public class UiTextureResult(string name, ConversionOutcome outcome) : UnitResult(0, name, outcome)
    {
        public override IEnumerable<ModelArtifact> Artifacts => [];
    }

    public class UiTextureConverter(ConversionSettings settings)
    {
        private const string SourceFolder = "ui";

        private static readonly IReadOnlyList<UiTextureUnit> Units = Enumerable.Range(0, EmoticonFile.Count)
            .Select(index => new UiTextureUnit($"face/{index + 1}.tga", EmoticonFile.ContentPath(index)))
            .ToArray();

        public IEnumerable<UiTextureResult> ConvertAll(IProgress<ConversionProgress> progress = null,
            CancellationToken cancellation = default)
        {
            return Batch.Run(Units,
                unit => $"ui texture {unit.Source}",
                Convert,
                unit => new UiTextureResult(unit.Source, ConversionOutcome.Failed),
                progress, cancellation);
        }

        private UiTextureResult Convert(UiTextureUnit unit)
        {
            var path = settings.Output.At(unit.ContentPath);

            if (!settings.Overwrite && File.Exists(path))
            {
                return new UiTextureResult(unit.Source, ConversionOutcome.Skipped);
            }

            var folder = CaseInsensitivePath.FindFolder(settings.Source.TextureDir(SourceFolder),
                Path.GetDirectoryName(unit.Source));
            var source = folder == null ? null : TextureConversion.FindSource(folder, Path.GetFileName(unit.Source));

            if (source == null)
            {
                Log.Error($"no source file for ui texture '{unit.Source}'");

                return new UiTextureResult(unit.Source, ConversionOutcome.Failed);
            }

            byte[] png;

            try
            {
                png = TextureConversion.ToPng(File.ReadAllBytes(source));
            }
            catch (InvalidDataException exception)
            {
                Log.Error($"ui texture '{source}'", exception);

                return new UiTextureResult(unit.Source, ConversionOutcome.Failed);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, png);

            return new UiTextureResult(unit.Source, ConversionOutcome.Converted);
        }

        private record UiTextureUnit(string Source, string ContentPath);
    }
}
