using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Top.Conversion.Effects;
using Top.Conversion.Textures;
using Top.Legacy.MindPower.Effects;
using Top.Legacy.MindPower.Particles;
using Top.Logging;

namespace Top.Conversion.Pipeline
{
    /// <summary>
    /// What converting one effect file came to.
    /// </summary>
    public class EffectResult(string name, ConversionOutcome outcome, ModelArtifact mesh = null)
        : UnitResult(0, name, outcome)
    {
        public override IEnumerable<ModelArtifact> Artifacts => mesh == null ? [] : [mesh];
    }

    /// <summary>
    /// Converts each .lgo file of the effect model folder into an effect mesh. It converts each .eff file of the effect
    /// folder into a model effect file, and each .par file into a particle effect file. It also converts the files that
    /// no table or effect names. It converts each texture that the effects name into a PNG file of the effect kind, one
    /// time for each run, and also the textures that the original client loads by file name. As in the original, an
    /// effect names an effect mesh or another effect by file name. Uppercase and lowercase letters are the same in
    /// these names.
    /// </summary>
    public class EffectConverter(ConversionSettings settings, ModelConverter models)
    {
        private const string ModelEffectPattern = "*.eff";

        private const string ParticleEffectPattern = "*.par";

        private const string EffectMeshPattern = "*.lgo";

        public static readonly IReadOnlyList<string> SystemTextures =
        [
            "sel1.tga", "subblood.tga", "subblood2.tga", "addblood.tga", "addblood2.tga", "submiss.tga",
            "submiss2.tga",
        ];

        private readonly Dictionary<string, string> _textures = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        private Dictionary<string, string> _meshFiles;

        private HashSet<string> _effectFiles;

        public IEnumerable<EffectResult> ConvertAll(IProgress<ConversionProgress> progress = null,
            CancellationToken cancellation = default)
        {
            var meshes = Batch.Run(FindMeshFiles().Values.Order(StringComparer.Ordinal).ToList(),
                path => $"effect mesh {Path.GetFileName(path)}",
                ConvertEffectMesh,
                path => new EffectResult(Path.GetFileName(path), ConversionOutcome.Failed),
                progress, cancellation);
            var effects = Batch.Run(FindFiles(settings.Source.Effects, ModelEffectPattern),
                path => $"model effect {Path.GetFileName(path)}",
                ConvertModelEffect,
                path => new EffectResult(Path.GetFileName(path), ConversionOutcome.Failed),
                progress, cancellation);
            var particles = Batch.Run(FindFiles(settings.Source.Effects, ParticleEffectPattern),
                path => $"particle effect {Path.GetFileName(path)}",
                ConvertParticleEffect,
                path => new EffectResult(Path.GetFileName(path), ConversionOutcome.Failed),
                progress, cancellation);

            var textures = Batch.Run(SystemTextures,
                textureName => $"system effect texture {textureName}",
                ConvertSystemTexture,
                textureName => new EffectResult(textureName, ConversionOutcome.Failed),
                progress, cancellation);

            return meshes.Concat(effects).Concat(particles).Concat(textures);
        }

        private EffectResult ConvertSystemTexture(string textureName)
        {
            return new EffectResult(textureName,
                ConvertTexture(textureName) == null ? ConversionOutcome.Failed : ConversionOutcome.Converted);
        }

        private static List<string> FindFiles(string folder, string pattern)
        {
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, pattern).Order(StringComparer.Ordinal).ToList()
                : [];
        }

        private Dictionary<string, string> FindMeshFiles()
        {
            return _meshFiles ??= FindFiles(settings.Source.Model(ContentKind.Effect, string.Empty), EffectMeshPattern)
                .ToDictionary(Path.GetFileName, path => path, StringComparer.OrdinalIgnoreCase);
        }

        private EffectResult ConvertEffectMesh(string sourcePath)
        {
            var artifact = models.Convert(sourcePath);

            return new EffectResult(Path.GetFileName(sourcePath), artifact?.Outcome ?? ConversionOutcome.Failed,
                artifact);
        }

        private string ConvertMesh(string meshName)
        {
            var artifact = FindMeshFiles().TryGetValue(meshName, out var sourcePath)
                ? models.Convert(sourcePath)
                : null;

            return artifact == null ? null : OutputPaths.ModelContentPath(artifact.Kind, artifact.Name);
        }

        private EffectResult ConvertModelEffect(string sourcePath)
        {
            return ConvertFile(sourcePath, settings.Output.ModelEffect(Path.GetFileNameWithoutExtension(sourcePath)),
                (fileName, source, output) => new ModelEffectBuilder(fileName, ConvertTexture, ConvertMesh)
                    .Build(EffFile.Read(source))
                    .Write(output));
        }

        private EffectResult ConvertParticleEffect(string sourcePath)
        {
            return ConvertFile(sourcePath,
                settings.Output.ParticleEffect(Path.GetFileNameWithoutExtension(sourcePath)),
                (fileName, source, output) => new ParticleEffectBuilder(fileName, ConvertTexture, ConvertMesh,
                        IsEffectFile)
                    .Build(ParFile.Read(source))
                    .Write(output));
        }

        /// <summary>
        /// Reads the source file and writes the converted output. If the output file is there and the run does not
        /// overwrite files, it does nothing. The convert function receives the source file name, the source stream and
        /// the output stream.
        /// </summary>
        private EffectResult ConvertFile(string sourcePath, string outputPath, Action<string, Stream, Stream> convert)
        {
            var fileName = Path.GetFileName(sourcePath);

            if (!settings.Overwrite && File.Exists(outputPath))
            {
                return new EffectResult(fileName, ConversionOutcome.Skipped);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

            using (var source = File.OpenRead(sourcePath))
            using (var output = new MemoryStream())
            {
                convert(fileName, source, output);
                File.WriteAllBytes(outputPath, output.ToArray());
            }

            return new EffectResult(fileName, ConversionOutcome.Converted);
        }

        private bool IsEffectFile(string fileName)
        {
            _effectFiles ??= Directory.Exists(settings.Source.Effects)
                ? new HashSet<string>(Directory.GetFiles(settings.Source.Effects).Select(Path.GetFileName),
                    StringComparer.OrdinalIgnoreCase)
                : [];

            return _effectFiles.Contains(fileName);
        }

        private string ConvertTexture(string textureName)
        {
            if (!_textures.TryGetValue(textureName, out var contentPath))
            {
                contentPath = TryConvertTexture(textureName);
                _textures[textureName] = contentPath;
            }

            return contentPath;
        }

        private string TryConvertTexture(string textureName)
        {
            var source = string.IsNullOrWhiteSpace(textureName)
                ? null
                : TextureConversion.FindSource(settings.Source.TextureDir(ContentKind.Effect), textureName);

            if (source == null)
            {
                return null;
            }

            var contentPath = OutputPaths.TextureContentPath(ContentKind.Effect, textureName);
            var path = settings.Output.At(contentPath);

            if (!settings.Overwrite && File.Exists(path))
            {
                return contentPath;
            }

            byte[] png;

            try
            {
                png = TextureConversion.ToPng(File.ReadAllBytes(source));
            }
            catch (InvalidDataException exception)
            {
                Log.Warning($"effect texture '{source}'", exception);

                return null;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, png);

            return contentPath;
        }
    }
}
