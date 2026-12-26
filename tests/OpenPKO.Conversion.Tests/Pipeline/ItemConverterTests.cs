using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OpenPKO.Contracts.Assets.Models.Extras;
using OpenPKO.Conversion.Gltf;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Legacy.Tables;
using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Conversion.Tests.Pipeline
{
    public class ItemConverterTests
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

        private static ItemInfoRecord Item(int id, ItemType type, params string[] modules)
        {
            var columns = new string[5];

            for (var i = 0; i < columns.Length; i++)
            {
                columns[i] = i - 1 >= 0 && i - 1 < modules.Length ? modules[i - 1] : "0";
            }

            return new ItemInfoRecord { Id = id, Name = $"item {id}", Type = type, Modules = columns };
        }

        private ItemConverter Converter(params ItemInfoRecord[] items)
        {
            var settings = _client.Settings();
            var tables = new ClientTables(null,
                new Table<ItemInfoRecord>([..items]), null, null);

            return new ItemConverter(settings, tables, new ModelConverter(settings, tables));
        }

        [Test]
        public void Converts_the_module_each_framework_holds_the_item_as()
        {
            _client.AddModel("item", "lgo/dirk.lgo", "held0.lgo");
            _client.AddModel("item", "lgo/dirk.lgo", "held1.lgo");
            var item = Item(5, ItemType.Sword, "held0", "held1");

            var result = Converter(item).Convert(5);

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Converted));
            Assert.That(result.Wearable, Is.False);
            Assert.That(result.Modules, Is.EqualTo(new[] { "held0", "held1", null, null }));
            Assert.That(result.ModuleArtifacts[0].Kind, Is.EqualTo("item"));
            Assert.That(result.ModuleArtifacts[0].ModelPath, Is.EqualTo(_client.Converted("item", "held0")));
            Assert.That(result.ModuleArtifacts[1].Name, Is.EqualTo("held1"));
            Assert.That(result.ModuleArtifacts[2], Is.Null);
            Assert.That(result.Artifacts.Count(), Is.EqualTo(2));
        }

        [Test]
        public void A_wearable_takes_its_module_from_the_character_models()
        {
            _client.AddModel("character", "lgo/dirk.lgo", "worn0.lgo");

            var result = Converter(Item(5, ItemType.Armor, "worn0")).Convert(5);

            Assert.That(result.Wearable, Is.True);
            Assert.That(result.ModuleArtifacts[0].Kind, Is.EqualTo("character"));
        }

        [Test]
        public void A_module_in_the_other_folder_is_used_and_reported()
        {
            _client.AddModel("character", "lgo/dirk.lgo", "held0.lgo");

            var result = Converter(Item(5, ItemType.Sword, "held0")).Convert(5);

            Assert.That(result.ModuleArtifacts[0].Kind, Is.EqualTo("character"));
            Assert.That(_log.Warnings,
                Has.Some.Contains("found under model/character instead of model/item"));
        }

        [Test]
        public void A_module_whose_file_name_differs_in_case_converts_under_a_lowercase_name()
        {
            _client.AddModel("item", "lgo/dirk.lgo", "Held0.lgo");
            _client.AddModel("character", "lgo/dirk.lgo", "worn0.LGO");

            var held = Converter(Item(5, ItemType.Sword, "held0")).Convert(5);
            var worn = Converter(Item(6, ItemType.Armor, "worn0")).Convert(6);

            Assert.That(held.Outcome, Is.EqualTo(ConversionOutcome.Converted));
            Assert.That(held.ModuleArtifacts[0].ModelPath, Is.EqualTo(_client.Converted("item", "held0")));
            Assert.That(worn.Outcome, Is.EqualTo(ConversionOutcome.Converted));
            Assert.That(worn.ModuleArtifacts[0].ModelPath, Is.EqualTo(_client.Converted("character", "worn0")));
        }

        [Test]
        public void An_item_with_no_modules_is_skipped()
        {
            var result = Converter(Item(5, ItemType.Sword)).Convert(5);

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Skipped));
            Assert.That(result.Artifacts, Is.Empty);
            Assert.That(_log.Warnings, Has.Some.Contains("has no models for any model"));
        }

        [Test]
        public void A_module_with_no_source_file_fails_the_item()
        {
            var result = Converter(Item(5, ItemType.Sword, "held0")).Convert(5);

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Failed));
            Assert.That(result.Modules[0], Is.EqualTo("held0"), "the item still names it");
            Assert.That(_log.Warnings, Has.Some.Contains("no source file for module held0"));
        }

        [Test]
        public void An_unknown_id_fails()
        {
            Assert.That(Converter().Convert(5).Outcome, Is.EqualTo(ConversionOutcome.Failed));
            Assert.That(_log.Errors, Has.Some.Contains("no iteminfo row 5"));
        }

        [Test]
        public void Converting_for_one_framework_leaves_the_others_alone()
        {
            _client.AddModel("item", "lgo/dirk.lgo", "held0.lgo");
            _client.AddModel("item", "lgo/dirk.lgo", "held1.lgo");
            var item = Item(5, ItemType.Sword, "held0", "held1");

            var result = Converter(item).ConvertModules(item, model: 1);

            Assert.That(result.ModuleArtifacts[0], Is.Null);
            Assert.That(result.ModuleArtifacts[1].Name, Is.EqualTo("held1"));
            Assert.That(result.Modules[0], Is.EqualTo("held0"), "still named, just not converted");
        }

        [Test]
        public void An_item_with_no_module_for_the_asked_framework_fails()
        {
            _client.AddModel("item", "lgo/dirk.lgo", "held0.lgo");
            var item = Item(5, ItemType.Sword, "held0");

            var result = Converter(item).ConvertModules(item, model: 2);

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Failed));
            Assert.That(_log.Warnings, Has.Some.Contains("has no model for model 2"));
        }

        [Test]
        public void A_framework_beyond_the_ones_items_have_models_for_fails()
        {
            _client.AddModel("item", "lgo/dirk.lgo", "held0.lgo");
            var item = Item(5, ItemType.Sword, "held0");

            var result = Converter(item).ConvertModules(item, model: 9);

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Failed));
            Assert.That(_log.Warnings, Has.Some.Contains("has no model for model 9"));
        }

        [Test]
        public void Items_sharing_a_module_convert_it_once()
        {
            _client.AddModel("item", "lgo/dirk.lgo", "held0.lgo");

            var results = Converter(Item(5, ItemType.Sword, "held0"), Item(6, ItemType.Sword, "held0"))
                .ConvertAll()
                .Where(result => !ItemConverter.SystemModels.Contains(result.Name))
                .ToList();

            Assert.That(results.Select(result => result.Outcome),
                Is.EqualTo(new[] { ConversionOutcome.Converted, ConversionOutcome.Skipped }));
        }

        [TestCase("target.lgo")]
        [TestCase("targeta.lgo")]

        [TestCase("baitan1.lgo")]

        [TestCase("baitan3.lgo")]
        public void A_system_model_converts_with_no_lit_subset(string fileName)
        {
            _client.AddModel("item", "lgo/01010021.lgo", fileName);

            var result = Converter().ConvertAll().Single(unit => unit.Name == fileName);

            using var stream = File.OpenRead(result.Artifacts.Single().ModelPath);
            var document = GltfReader.Read(stream).Document;

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Converted));
            Assert.That(document.Nodes, Has.None.Matches<GltfNode>(node => node.Name.EndsWith("_lit")),
                "the original loads it with AddSceneItem, which draws every subset");
        }

        [TestCase("sighyellow.lgo")]
        [TestCase("sighgreen.lgo")]
        [TestCase("sighgray.lgo")]
        [TestCase("gm.lgo")]
        [TestCase("hd.lgo")]
        public void A_head_mark_model_converts_with_unlit_materials(string fileName)
        {
            _client.AddModel("item", "lgo/01010021.lgo", fileName);

            var result = Converter().ConvertAll().Single(unit => unit.Name == fileName);

            using var stream = File.OpenRead(result.Artifacts.Single().ModelPath);
            var materials = GltfReader.Read(stream).Document.Materials;

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Converted));
            Assert.That(materials, Is.Not.Empty);
            Assert.That(materials.Select(material =>
                    MaterialExtras.TryRead((JObject)material.Extras, out var extras) && !extras.RenderState.Lit),
                Is.All.True);
        }

        [Test]
        public void The_attack_sign_crystal_keeps_the_lighting_of_its_source_materials()
        {
            _client.AddModel("item", "lgo/01010021.lgo", "targeta.lgo");

            var result = Converter().ConvertAll().Single(unit => unit.Name == "targeta.lgo");

            using var stream = File.OpenRead(result.Artifacts.Single().ModelPath);
            var materials = GltfReader.Read(stream).Document.Materials;

            Assert.That(materials.Select(material =>
                    MaterialExtras.TryRead((JObject)material.Extras, out var extras) && extras.RenderState.Lit),
                Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void The_dizzy_sway_model_converts_with_its_rotation_loop()
        {
            _client.AddModel("item", "lgo/rot.lgo");

            var result = Converter().ConvertAll().Single(unit => unit.Name == "rot.lgo");

            using var stream = File.OpenRead(result.Artifacts.Single().ModelPath);
            var file = GltfReader.Read(stream);
            var data = new GltfData(file);
            var animation = file.Document.Animations.Single();
            var channel = animation.Channels.Single(channel => channel.Target.Path == "rotation");
            var sampler = animation.Samplers[channel.Sampler];
            var times = data.ReadFloats(sampler.Input);
            var rotations = data.ReadFloats(sampler.Output);
            var tilts = Enumerable.Range(0, rotations.Length / 4)
                .Select(key => 2.0 * System.Math.Acos(System.Math.Min(1.0, System.Math.Abs(rotations[(key * 4) + 3])))
                               * 180.0 / System.Math.PI)
                .ToArray();

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Converted));
            Assert.That(times, Has.Length.EqualTo(99));
            Assert.That(times[^1], Is.EqualTo(3.2666667f).Within(0.0001f));
            Assert.That(tilts, Has.Length.EqualTo(99));
            Assert.That(tilts[0], Is.EqualTo(0.0).Within(0.01));
            Assert.That(tilts.Max(), Is.EqualTo(6.0).Within(0.5));
        }
    }
}
