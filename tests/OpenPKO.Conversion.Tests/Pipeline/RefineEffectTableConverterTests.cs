using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Conversion.Pipeline.Tables;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class RefineEffectTableConverterTests
    {
        private const int SwordId = 4;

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

        private static ItemRefineInfoRecord Refine(params int[] refineEffectIds)
        {
            var effectIds = new int[14];

            refineEffectIds.CopyTo(effectIds, 0);

            return new ItemRefineInfoRecord
            {
                Id = SwordId, Name = "Serpentine Sword", EffectIds = effectIds,
                CharacterEffectScales = [0.6f, 1f, 1.1f, 0.7f],
            };
        }

        private static ItemRefineEffectInfoRecord RefineEffect(int id, int[][] effectIds, int[] dummies,
            int lightId = 0)
        {
            return new ItemRefineEffectInfoRecord
            {
                Id = id,
                LightId = lightId,
                Name = $"Refine {id}",
                EffectIds = effectIds,
                EffectDummies = dummies,
                CharacterEffectCounts = Enumerable.Range(0, 4)
                    .Select(character => effectIds.Count(slot => slot[character] != 0))
                    .ToArray(),
            };
        }

        private static SceneEffectInfoRecord Effect(int id)
        {
            return new SceneEffectInfoRecord { Id = id, Name = $"glow{id}.par", DummyIds = [-1] };
        }

        private static ItemLitTable BlueLight(params ItemLight[] lights)
        {
            var table = new ItemLitTable();

            table.Items.Add(new ItemLitEntry());
            table.Items.Add(new ItemLitEntry());
            table.Items[1].Lights.AddRange(lights);

            return table;
        }

        private static ItemLight Light(string file = "blue.tga", int animationType = 5, int transparencyType = 1)
        {
            return new ItemLight
            {
                File = file, AnimationType = animationType, TransparencyType = transparencyType, Opacity = 1f,
            };
        }

        private RefineEffect[] Convert(ItemRefineInfoRecord refine, ItemRefineEffectInfoRecord[] refineEffects,
            params int[] effectIds)
        {
            return ConvertEntry(refine, refineEffects, null, effectIds).Effects;
        }

        private RefineEffectEntry ConvertEntry(ItemRefineInfoRecord refine, ItemRefineEffectInfoRecord[] refineEffects,
            ItemLitTable itemLights, params int[] effectIds)
        {
            var tables = new ClientTables(null, null, null, null,
                effects: new OpenPKO.Legacy.Tables.Table<SceneEffectInfoRecord>([..effectIds.Select(Effect)]),
                refines: new OpenPKO.Legacy.Tables.Table<ItemRefineInfoRecord>([refine]),
                refineEffects: new OpenPKO.Legacy.Tables.Table<ItemRefineEffectInfoRecord>([..refineEffects]),
                itemLights: itemLights);
            var settings = _client.Settings();

            new TableConverter(settings, tables).Convert(new RefineEffectTableUnit(tables, settings));

            using var stream = File.OpenRead(TablePath);

            return new TableFormat().Read<RefineEffectEntry>(stream).Single();
        }

        private static readonly int[][] NoSlots = [[0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]];

        private string TablePath => Path.Combine(_client.OutputRoot, "tables", "refine-effects.json");

        private static readonly int[][] TwoSlotsForLance = [[300, 0, 0, 0], [301, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]];

        [Test]
        public void An_effect_writes_every_field_of_the_format()
        {
            Convert(Refine(1), [RefineEffect(1, [[300, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]],
                [3, 0, 0, 0])], 3000);

            Assert.That(JArray.Parse(File.ReadAllText(TablePath))[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":4,\"effects\":[{\"refineType\":1,\"characterId\":1,\"level\":0,\"effectId\":3000,"
                + "\"dummy\":3,\"scale\":0.6}],\"lights\":[]}"));
        }

        [Test]
        public void Each_refine_type_character_and_level_writes_the_effect_id_times_ten_plus_the_level()
        {
            var effects = Convert(Refine(0, 2),
                [RefineEffect(2, [[0, 305, 0, 0], [0, 306, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]], [1, 2, 0, 0])],
                3050, 3051, 3052, 3053, 3060, 3061, 3062, 3063);

            Assert.That(effects.Select(effect => new Emitted(effect.RefineType, effect.CharacterId, effect.Level,
                effect.EffectId, effect.Dummy, effect.Scale)), Is.EqualTo(new[]
            {
                new Emitted(2, 2, 0, 3050, 1, 1f), new Emitted(2, 2, 1, 3051, 1, 1f), new Emitted(2, 2, 2, 3052, 1, 1f),
                new Emitted(2, 2, 3, 3053, 1, 1f), new Emitted(2, 2, 0, 3060, 2, 1f), new Emitted(2, 2, 1, 3061, 2, 1f),
                new Emitted(2, 2, 2, 3062, 2, 1f), new Emitted(2, 2, 3, 3063, 2, 1f),
            }));
        }

        [Test]
        public void Each_character_takes_the_scale_of_its_column()
        {
            var effects = Convert(Refine(1),
                [RefineEffect(1, [[300, 300, 300, 300], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]], [3, 0, 0, 0])],
                3000);

            Assert.That(effects.Select(effect => new Scaled(effect.CharacterId, effect.Scale)), Is.EqualTo(new[]
            {
                new Scaled(1, 0.6f), new Scaled(2, 1f), new Scaled(3, 1.1f), new Scaled(4, 0.7f),
            }));
        }

        [Test]
        public void An_effect_id_that_sceneffectinfo_does_not_carry_is_logged_once_and_does_not_emit()
        {
            var effects = Convert(Refine(1, 1), [RefineEffect(1, TwoSlotsForLance, [3, 4, 0, 0])],
                3000, 3001, 3002, 3003, 3010, 3011);

            Assert.That(effects.Select(effect => effect.EffectId).Distinct(),
                Is.EqualTo(new[] { 3000, 3001, 3002, 3003, 3010, 3011 }));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "itemrefineeffectinfo 1: effect 3012 is not in sceneffectinfo, skipped",
                "itemrefineeffectinfo 1: effect 3013 is not in sceneffectinfo, skipped",
            }));
        }

        [Test]
        public void As_in_the_original_a_character_reads_only_its_first_slots_and_a_gap_is_logged()
        {
            var effects = Convert(Refine(1),
                [RefineEffect(1, [[0, 0, 0, 0], [300, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]], [3, 4, 0, 0])],
                3000, 3001, 3002, 3003);

            Assert.That(effects, Is.Empty);
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "itemrefineeffectinfo 1: slot 1 names no effect for character 1, skipped",
            }));
        }

        [Test]
        public void A_refine_type_that_names_a_missing_refine_effect_row_is_logged_and_does_not_emit()
        {
            var effects = Convert(Refine(7), []);

            Assert.That(effects, Is.Empty);
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "itemrefineinfo 4: refine type 1 names refine effect 7, which itemrefineeffectinfo does not carry, "
                + "skipped",
            }));
        }

        [Test]
        public void A_refine_type_with_a_light_id_writes_the_light_texture_of_each_level_and_converts_it()
        {
            _client.AddTexture("item", "tga/03040032.tga", "blue.tga");

            var entry = ConvertEntry(Refine(0, 2), [RefineEffect(2, NoSlots, [0, 0, 0, 0], lightId: 1)],
                BlueLight(Light(), Light(), Light(), Light()));

            Assert.That(entry.Lights.Select(light => new Lit(light.RefineType, light.Level, light.TexturePath)),
                Is.EqualTo(Enumerable.Range(0, 4).Select(level => new Lit(2, level, "textures/item/blue.png"))));
            Assert.That(File.Exists(_client.ConvertedTexture("item", "blue.png")), Is.True);
            Assert.That(_log.Warnings, Is.Empty);
        }

        [Test]
        public void A_light_that_item_lit_does_not_carry_is_logged_and_does_not_emit()
        {
            _client.AddTexture("item", "tga/03040032.tga", "blue.tga");

            var entry = ConvertEntry(Refine(1), [RefineEffect(1, NoSlots, [0, 0, 0, 0], lightId: 1)],
                BlueLight(Light()));

            Assert.That(entry.Lights.Select(light => light.Level), Is.EqualTo(new[] { 0 }));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "itemrefineeffectinfo 1: light 1 has no level 1 in item.lit, skipped",
                "itemrefineeffectinfo 1: light 1 has no level 2 in item.lit, skipped",
                "itemrefineeffectinfo 1: light 1 has no level 3 in item.lit, skipped",
            }));
        }

        [Test]
        public void A_light_with_an_animation_or_a_blend_other_than_the_scroll_and_additive_is_logged_as_not_converted()
        {
            _client.AddTexture("item", "tga/03040032.tga", "blue.tga");

            var entry = ConvertEntry(Refine(1), [RefineEffect(1, NoSlots, [0, 0, 0, 0], lightId: 1)],
                BlueLight(Light(animationType: 1), Light(transparencyType: 2), Light(), Light()));

            Assert.That(entry.Lights, Has.Length.EqualTo(4));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "item.lit 1: light 0 has animation type 1, transparency type 1 and opacity 1, "
                + "which convert as the scroll, additive and opaque",
                "item.lit 1: light 1 has animation type 5, transparency type 2 and opacity 1, "
                + "which convert as the scroll, additive and opaque",
            }));
        }

        private record Lit(int RefineType, int Level, string TexturePath);

        private record Emitted(int RefineType, int CharacterId, int Level, int EffectId, int Dummy, float Scale);

        private record Scaled(int CharacterId, float Scale);
    }
}
