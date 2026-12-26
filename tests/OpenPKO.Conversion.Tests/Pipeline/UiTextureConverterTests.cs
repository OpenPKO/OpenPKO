using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Conversion.Textures;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class UiTextureConverterTests
    {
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

        [Test]
        public void The_21_emoticon_pictures_go_into_the_content()
        {
            var tga = File.ReadAllBytes(Fixtures.Path("tga/03040032.tga"));

            for (var number = 1; number <= 21; number++)
            {
                AddSource($"FACE/{number}.tga", tga);
            }

            var results = Convert();

            Assert.That(results.Select(result => result.Outcome), Is.All.EqualTo(ConversionOutcome.Converted));
            Assert.That(File.ReadAllBytes(_client.ConvertedTexture("ui", "face/1.png")),
                Is.EqualTo(TextureConversion.ToPng(tga)));
            Assert.That(File.Exists(_client.ConvertedTexture("ui", "face/21.png")), Is.True);
        }

        [Test]
        public void A_picture_with_no_source_file_fails_and_is_reported()
        {
            var results = Convert();

            Assert.That(results.Select(result => result.Outcome), Is.All.EqualTo(ConversionOutcome.Failed));
            Assert.That(_log.Errors, Has.Some.Contains("no source file for ui texture 'face/1.tga'"));
        }

        private void AddSource(string relativePath, byte[] bytes)
        {
            var path = Path.Combine(_client.ClientRoot, "texture", "ui", relativePath);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
        }

        private UnitResult[] Convert()
        {
            return new ConversionPipeline(_client.Settings()).ConvertAll(ContentKind.Ui).ToArray();
        }
    }
}
