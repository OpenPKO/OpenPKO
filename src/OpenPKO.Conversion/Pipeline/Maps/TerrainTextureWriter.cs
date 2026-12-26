using System.IO;
using System.Linq;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Conversion.Pipeline.Tables;
using OpenPKO.Conversion.Textures;
using OpenPKO.Legacy.Tables;
using OpenPKO.Legacy.Tables.Records;
using OpenPKO.Logging;

namespace OpenPKO.Conversion.Pipeline.Maps
{
    /// <summary>
    /// Writes every terrain texture the table names, the mask sheet and the
    /// water loop into the tree as PNG. A texture already there is left alone.
    /// </summary>
    public class TerrainTextureWriter(ConversionSettings settings)
    {
        public const string MaskSource = "texture/terrain/alpha/total.tga";

        private bool _done;

        public void Write(Table<TerrainInfoRecord> terrain)
        {
            if (_done)
            {
                return;
            }

            _done = true;

            foreach (var row in terrain ?? Enumerable.Empty<TerrainInfoRecord>())
            {
                if (!string.IsNullOrEmpty(row.Name))
                {
                    Write(row.Name, OutputPaths.TextureContentPath(TerrainTableUnit.TextureKind, row.Name));
                }
            }

            Write(MaskSource, MapTexturePaths.MaskAtlas);

            for (var frame = 0; frame < MapTexturePaths.WaterFrameCount; frame++)
            {
                Write(WaterSource(frame), MapTexturePaths.GetWaterFramePath(frame));
            }
        }

        private static string WaterSource(int frame)
        {
            return $"texture/terrain/water/ocean_h.{frame + 1:00}.bmp";
        }

        private void Write(string sourcePath, string contentPath)
        {
            var path = settings.Output.At(contentPath);

            if (File.Exists(path))
            {
                return;
            }

            var source = settings.Source.File(sourcePath);

            if (!File.Exists(source))
            {
                Log.Warning($"missing '{source}'");

                return;
            }

            byte[] png;

            try
            {
                png = TextureConversion.ToPng(File.ReadAllBytes(source));
            }
            catch (InvalidDataException exception)
            {
                Log.Warning($"texture '{sourcePath}'", exception);

                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, png);
        }
    }
}
