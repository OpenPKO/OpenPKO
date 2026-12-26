using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OpenPKO.Conversion.Pipeline;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class AudioConverterTests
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
        public void A_music_track_is_copied_unchanged()
        {
            var bytes = Encoding.ASCII.GetBytes("OggS any track bytes");

            AddSource("music/01.ogg", bytes);

            var results = Convert();

            Assert.That(results.Select(result => result.Outcome), Is.EqualTo(new[] { ConversionOutcome.Converted }));
            Assert.That(File.ReadAllBytes(Converted("music/01.ogg")), Is.EqualTo(bytes));
        }

        [Test]
        public void A_pcm_sound_is_copied_unchanged_in_its_folder()
        {
            var bytes = WaveBytes.Write(WaveBytes.PcmFormat);

            AddSource("music/sound/pc/06.wav", bytes);

            Convert();

            Assert.That(File.ReadAllBytes(Converted("music/sound/pc/06.wav")), Is.EqualTo(bytes));
        }

        [Test]
        public void A_sound_that_ends_in_an_odd_chunk_with_no_pad_byte_gets_the_pad_byte()
        {
            var bytes = WaveBytes.Write(WaveBytes.PcmFormat, lastChunk: [1, 2, 3]);

            AddSource("music/sound/monster/74.wav", bytes);

            Convert();

            var converted = File.ReadAllBytes(Converted("music/sound/monster/74.wav"));

            Assert.That(converted, Has.Length.EqualTo(bytes.Length + 1));
            Assert.That(converted[^1], Is.Zero);
            Assert.That(BitConverter.ToInt32(converted, 4), Is.EqualTo(converted.Length - 8));
            Assert.That(converted[8..^1], Is.EqualTo(bytes[8..]));
        }

        [Test]
        public void A_sound_that_is_not_pcm_is_skipped_with_a_warning()
        {
            AddSource("music/sound/combat/99.wav", WaveBytes.Write(WaveBytes.AdpcmFormat));

            var results = Convert();

            Assert.That(results.Select(result => result.Outcome), Is.EqualTo(new[] { ConversionOutcome.Skipped }));
            Assert.That(File.Exists(Converted("music/sound/combat/99.wav")), Is.False);
            Assert.That(_log.Warnings, Has.Some.Contains("music/sound/combat/99.wav").And.Contains("not PCM"));
        }

        [Test]
        public void A_sound_with_an_upper_case_extension_is_copied_to_a_lower_case_path()
        {
            var bytes = WaveBytes.Write(WaveBytes.PcmFormat);

            AddSource("music/sound/env_Bird1.WAV", bytes);

            Convert();

            Assert.That(File.ReadAllBytes(Converted("music/sound/env_bird1.wav")), Is.EqualTo(bytes));
        }

        [Test]
        public void Files_that_are_not_music_tracks_or_sounds_are_not_copied()
        {
            AddSource("music/readme.txt", [1, 2, 3]);
            AddSource("music/sound/01.ogg", [1, 2, 3]);

            var results = Convert();

            Assert.That(results, Is.Empty);
        }

        [Test]
        public void Audio_converts_with_the_default_kinds()
        {
            Assert.That(ContentKind.Defaults, Does.Contain(ContentKind.Audio));
        }

        private void AddSource(string relativePath, byte[] bytes)
        {
            var path = Path.Combine(_client.ClientRoot, relativePath);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
        }

        private string Converted(string contentPath)
        {
            return Path.Combine(_client.OutputRoot, contentPath);
        }

        private UnitResult[] Convert()
        {
            return new ConversionPipeline(_client.Settings()).ConvertAll(ContentKind.Audio).ToArray();
        }
    }
}
