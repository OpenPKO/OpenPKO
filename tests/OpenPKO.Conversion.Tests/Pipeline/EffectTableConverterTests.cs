using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class EffectTableConverterTests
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

        private void AddParticleEffect(string fileName)
        {
            var path = Path.Combine(_client.ClientRoot, "effect", fileName);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, []);
        }

        private static SceneEffectInfoRecord Row(int id, string name = "wave1.par", int effectType = 0,
            int objectType = 0, float playTime = 0)
        {
            return new SceneEffectInfoRecord
            {
                Id = id, Name = name, DisplayName = "Sea Wave", EffectType = effectType, ObjectType = objectType,
                DummyIds = [-1], Dummy2 = -1, HeightOffset = 20, PlayTime = playTime, LightId = 0, BaseSize = -1,
            };
        }

        private void Convert(params SceneEffectInfoRecord[] rows)
        {
            var tables = new ClientTables(null, null, null, null,
                effects: new OpenPKO.Legacy.Tables.Table<SceneEffectInfoRecord>([..rows]));

            new TableConverter(_client.Settings(), tables).ConvertAll().Single(result => result.Name == "effects");
        }

        private string TablePath => Path.Combine(_client.OutputRoot, "tables", "effects.json");

        private Dictionary<int, EffectEntry> Emitted()
        {
            using var stream = File.OpenRead(TablePath);

            return new TableFormat().Read<EffectEntry>(stream).ToDictionary(entry => entry.Id);
        }

        [Test]
        public void A_scene_effect_writes_every_field_of_the_format_with_the_height_in_metres()
        {
            AddParticleEffect("Wave1.par");

            Convert(Row(1, "Wave1.par"));

            Assert.That(JArray.Parse(File.ReadAllText(TablePath))[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":1,\"particleEffect\":\"wave1\",\"displayName\":\"Sea Wave\",\"kind\":\"scene\",\"dummies\":[-1],"
                + "\"secondDummy\":-1,\"follow\":\"none\",\"heightOffset\":0.2,\"playTime\":0.0,\"loops\":true,"
                + "\"repeatsUntilPlayTime\":false,\"showsWhileRunning\":false,\"lightId\":0,\"baseSize\":-1.0}"));
        }

        [Test]
        public void The_object_type_selects_the_follow_mode_of_an_effect_that_is_not_a_scene_effect()
        {
            AddParticleEffect("wave1.par");

            Convert(Row(400, effectType: 1, objectType: 0), Row(401, effectType: 3, objectType: 1),
                Row(402, effectType: 5, objectType: 2), Row(403, effectType: 0, objectType: 2));

            Assert.That(Emitted().Values.Select(entry => entry.Follow), Is.EqualTo(new[]
            {
                FollowMode.Bind, FollowMode.Follow, FollowMode.FollowDirection, FollowMode.None,
            }));
        }

        [Test]
        public void Only_an_effect_of_the_one_shot_ranges_with_play_time_one_plays_once()
        {
            AddParticleEffect("wave1.par");

            Convert(Row(1, playTime: 1), Row(100, playTime: 1), Row(101, playTime: 0), Row(570, playTime: 1),
                Row(810, playTime: 1), Row(900, playTime: 1), Row(450, playTime: 1));

            var loops = Emitted().ToDictionary(pair => pair.Key, pair => pair.Value.Loops);

            Assert.That(loops, Is.EqualTo(new Dictionary<int, bool>
            {
                [1] = true, [100] = false, [101] = true, [570] = false, [810] = false, [900] = false, [450] = true,
            }));
        }

        [Test]
        public void Only_the_emote_effects_of_the_original_repeat_until_their_play_time()
        {
            AddParticleEffect("wave1.par");

            Convert(Row(808), Row(809), Row(818), Row(819));

            Assert.That(Emitted().Where(pair => pair.Value.RepeatsUntilPlayTime).Select(pair => pair.Key),
                Is.EqualTo(new[] { 809, 818 }));
        }

        [Test]
        public void Only_the_running_effects_of_the_original_show_while_the_character_runs()
        {
            AddParticleEffect("wave1.par");

            Convert(Row(452), Row(453), Row(459), Row(468), Row(458));

            Assert.That(Emitted().Where(pair => pair.Value.ShowsWhileRunning).Select(pair => pair.Key),
                Is.EqualTo(new[] { 452, 453, 459, 468 }));
        }

        [Test]
        public void The_id_range_of_the_original_selects_the_kind()
        {
            AddParticleEffect("wave1.par");

            Convert(Row(99), Row(100), Row(399), Row(400), Row(564), Row(600), Row(800), Row(999), Row(1000));

            var kinds = Emitted().ToDictionary(pair => pair.Key, pair => pair.Value.Kind);

            Assert.That(kinds, Is.EqualTo(new Dictionary<int, EffectKind>
            {
                [99] = EffectKind.Scene, [100] = EffectKind.OneShot, [399] = EffectKind.OneShot,
                [400] = EffectKind.Character, [564] = EffectKind.OneShot, [600] = EffectKind.Character,
                [800] = EffectKind.OneShot, [999] = EffectKind.OneShot, [1000] = EffectKind.Character,
            }));
        }

        [Test]
        public void A_row_that_names_no_particle_effect_file_is_logged_and_does_not_emit()
        {
            AddParticleEffect("wave1.par");
            AddParticleEffect("heallight.par");

            Convert(Row(1), Row(2, "gone.par"), Row(3, "heallight.pa"));

            Assert.That(Emitted().Keys, Is.EqualTo(new[] { 1 }));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "sceneffectinfo 2: 'gone.par' names no particle effect, skipped",
                "sceneffectinfo 3: 'heallight.pa' names no particle effect, skipped",
            }));
        }

        [Test]
        public void A_row_with_no_follow_rule_of_the_original_is_logged_and_does_not_emit()
        {
            AddParticleEffect("wave1.par");

            Convert(Row(1), Row(2, effectType: 6), Row(3, effectType: 1, objectType: 3));

            Assert.That(Emitted().Keys, Is.EqualTo(new[] { 1 }));
            Assert.That(_log.Warnings, Has.Count.EqualTo(2).And.All.Contains("name no follow rule"));
        }
    }
}
