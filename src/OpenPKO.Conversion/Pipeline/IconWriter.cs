using System.Collections.Generic;
using System.IO;
using OpenPKO.Conversion.Textures;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline
{
    public class IconWriter(ConversionSettings settings)
    {
        private const string TextureKind = "icons";

        private const string SourceFolder = "icon";

        private readonly HashSet<string> _written = [];

        public string Write(string fileName, string owner)
        {
            var contentPath = OutputPaths.TextureContentPath(TextureKind, fileName);

            if (!_written.Add(contentPath))
            {
                return contentPath;
            }

            var path = settings.Output.At(contentPath);

            if (!settings.Overwrite && File.Exists(path))
            {
                return contentPath;
            }

            var source = TextureConversion.FindSource(settings.Source.TextureDir(SourceFolder), fileName);

            if (source == null)
            {
                Log.Warning($"{owner}: no source file for icon {Path.GetFileNameWithoutExtension(fileName)}");

                return contentPath;
            }

            byte[] png;

            try
            {
                png = TextureConversion.ToPng(File.ReadAllBytes(source));
            }
            catch (InvalidDataException exception)
            {
                Log.Warning($"{owner}: icon '{source}'", exception);

                return contentPath;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, png);

            return contentPath;
        }
    }
}
