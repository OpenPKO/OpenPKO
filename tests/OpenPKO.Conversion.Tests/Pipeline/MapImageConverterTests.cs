using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Legacy.Tables;
using OpenPKO.Legacy.Tables.Records;
using SixLabors.ImageSharp;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class MapImageConverterTests
    {
        private const string MapName = "isle";

        private FakeClient _client;
        private CaptureLog _log;

        [SetUp]
        public void SetUp()
        {
            _client = new FakeClient();
            _log = new CaptureLog();
        }

        [TearDown]
        public void TearDown()
        {
            _log.Dispose();
            _client.Dispose();
        }

        private string ImageFolder => Path.Combine(_client.OutputRoot, "maps", MapName);

        private void ConvertMap()
        {
            var terrain = LegacyMaps.Terrain(LegacyMaps.NewFormat, 512, 256);
            terrain.Sections[0] = LegacyMaps.Section(_ =>
            {
                var tile = LegacyMaps.Tile();

                tile.Texture0 = 1;

                return tile;
            });

            _client.AddTexture("terrain", "bmp/1.BMP", "Grass05.bmp");
            _client.AddTexture("terrain/alpha", "tga/9011001903.tga", "total.tga");
            _client.AddWaterLoop();
            _client.AddMap(MapName, terrain, LegacyMaps.Objects(512, 256));

            var tables = new ClientTables(null, null, null, null,
                new Table<TerrainInfoRecord>([new TerrainInfoRecord { Id = 1, Name = "texture/terrain/Grass05.bmp" }]));

            new MapConverter(_client.Settings(), tables).ConvertAll().ToList();

            WriteTable(MapTable.Path, new MapEntry
            {
                Id = 1,
                Name = MapName,
                MapPath = $"maps/{MapName}.map",
                LightDirection = new Float3(1f, 1f, -1f),
                LightColor = new Rgb(255, 255, 255),
            });
            WriteTable(TerrainTable.Path, new TerrainEntry { Id = 1, TexturePath = "textures/terrain/grass05.png" });
            WriteTable<SceneObjectEntry>(SceneObjectTable.Path);

            Directory.CreateDirectory(Path.Combine(_client.OutputRoot, "models", "scene"));
        }

        private void WriteTable<TEntry>(string contentPath, params TEntry[] entries) where TEntry : Contracts.Tables.TableEntry
        {
            var path = Path.Combine(_client.OutputRoot, contentPath);

            Directory.CreateDirectory(Path.GetDirectoryName(path));

            using var stream = File.Create(path);

            new Contracts.Tables.TableFormat().Write(stream, entries);
        }

        private MapImageResult Bake()
        {
            return new MapImageConverter(_client.Settings()).ConvertAll().Single();
        }

        [Test]
        public void A_part_with_only_empty_chunks_writes_no_image_and_keeps_no_old_image()
        {
            ConvertMap();
            Directory.CreateDirectory(ImageFolder);
            File.WriteAllBytes(Path.Combine(ImageFolder, "detail_1_0.webp"), [1]);

            var result = Bake();

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Converted));
            Assert.That(File.Exists(Path.Combine(ImageFolder, "detail_0_0.webp")));
            Assert.That(File.Exists(Path.Combine(ImageFolder, "detail_1_0.webp")), Is.False);
        }

        [Test]
        public void The_hash_file_holds_the_hash_of_the_map_file()
        {
            ConvertMap();

            Bake();

            var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(_client.ConvertedMap(MapName))));

            Assert.That(File.ReadAllText(Path.Combine(ImageFolder, "map.sha256")), Is.EqualTo(hash));
        }

        [Test]
        public void A_detail_image_has_two_pixels_and_the_overview_a_quarter_pixel_for_each_meter()
        {
            ConvertMap();

            Bake();

            var detail = Image.Identify(Path.Combine(ImageFolder, "detail_0_0.webp"));
            var overview = Image.Identify(Path.Combine(ImageFolder, "overview.webp"));

            Assert.That(detail.Size, Is.EqualTo(new Size(512, 512)));
            Assert.That(overview.Size, Is.EqualTo(new Size(128, 64)));
        }

        [Test]
        public void A_missing_table_output_fails_the_kind_and_names_the_table_kind()
        {
            ConvertMap();
            File.Delete(Path.Combine(_client.OutputRoot, TerrainTable.Path));

            var result = Bake();

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Failed));
            Assert.That(_log.Errors, Has.Some.Contains("--kinds table"));
        }
    }
}
