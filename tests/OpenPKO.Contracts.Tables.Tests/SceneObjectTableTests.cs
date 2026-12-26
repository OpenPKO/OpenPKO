using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Contracts.Tables.Tests
{
    public class SceneObjectTableTests
    {
        private static List<SceneObjectEntry> Read(string json)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));

            return new TableFormat().Read<SceneObjectEntry>(stream);
        }

        private static string Write(params SceneObjectEntry[] entries)
        {
            using var stream = new MemoryStream();

            new TableFormat().Write(stream, entries);

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        [Test]
        public void Json_reads_as_typed_entries()
        {
            var entries = Read("""
                [
                  { "id": 42, "modelPath": "models/scene/stone01.glb", "displayName": "stone",
                    "usesTerrainColor": true },
                  { "id": 7, "kind": "pointLight", "color": "#FF8000",
                    "range": 500 }
                ]
                """);

            Assert.That(entries, Has.Count.EqualTo(2));
            Assert.That(entries[0].Id, Is.EqualTo(42));
            Assert.That(entries[0].ModelPath, Is.EqualTo("models/scene/stone01.glb"));
            Assert.That(entries[0].DisplayName, Is.EqualTo("stone"));
            Assert.That(entries[0].UsesTerrainColor, Is.True);

            var light = (PointLightEntry)entries[1];

            Assert.That(light.Kind, Is.EqualTo(SceneObjectKind.PointLight));
            Assert.That(light.Color, Is.EqualTo(new Rgb(255, 128, 0)));
            Assert.That(light.Range, Is.EqualTo(500));
        }

        [Test]
        public void The_kind_names_the_variation_a_row_reads_as()
        {
            var entries = Read("""
                [
                  { "id": 1, "fade": { "meshIndices": [1, 2], "minOpacity": 0.5 } },
                  { "id": 2, "kind": "ambientLight", "color": "#0A141E" },
                  { "id": 3, "kind": "fog", "color": "#010203" },
                  { "id": 4, "kind": "sound", "soundPath": "wave.wav", "maxDistance": 9 },
                  { "id": 5, "kind": "passability" },
                  { "id": 6 }
                ]
                """);

            Assert.That(entries[0], Is.InstanceOf<FadeEntry>());
            Assert.That(entries[1], Is.InstanceOf<AmbientLightEntry>());
            Assert.That(entries[2], Is.InstanceOf<FogEntry>());
            Assert.That(entries[3], Is.InstanceOf<SoundEntry>());
            Assert.That(entries[4].GetType(), Is.EqualTo(typeof(SceneObjectEntry)),
                "a kind without parameters reads as the base");
            Assert.That(entries[5].GetType(), Is.EqualTo(typeof(SceneObjectEntry)),
                "an ordinary object without fade data reads as the base");
        }

        [Test]
        public void A_posture_row_reads_its_posture_anchor_and_yaw()
        {
            var entries = Read("""
                [
                  { "id": 351, "kind": "posture", "posture": "sit", "anchor": { "x": 0.5, "y": 0.25, "z": 1 },
                    "yaw": -90 },
                  { "id": 352, "kind": "posture", "posture": "lean", "anchor": { "x": 0, "y": 0, "z": 0 }, "yaw": 90 }
                ]
                """);

            var sit = (PostureEntry)entries[0];

            Assert.That(sit.Kind, Is.EqualTo(SceneObjectKind.Posture));
            Assert.That(sit.Posture, Is.EqualTo(PostureKind.Sit));
            Assert.That(sit.Anchor, Is.EqualTo(new Float3(0.5f, 0.25f, 1f)));
            Assert.That(sit.Yaw, Is.EqualTo(-90f));
            Assert.That(((PostureEntry)entries[1]).Posture, Is.EqualTo(PostureKind.Lean));
        }

        [Test]
        public void Absent_fields_read_as_defaults()
        {
            var entry = Read("""[ { "id": 7 } ]""").Single();

            Assert.That(entry.ModelPath, Is.Null);
            Assert.That(entry.Kind, Is.EqualTo(SceneObjectKind.Model));
            Assert.That(entry.EnableDirectionalLight, Is.False);
        }

        [Test]
        public void A_field_from_a_later_format_is_ignored()
        {
            var entries = Read("""[ { "id": 7, "someLaterField": { "x": 0.5 } } ]""");

            Assert.That(entries.Single().Id, Is.EqualTo(7));
        }

        [Test]
        public void An_id_of_zero_still_writes_its_id_member()
        {
            var json = Write(new SceneObjectEntry { Id = 0 });

            Assert.That(json, Does.Contain("\"id\": 0"), "every entry carries the catalog id");
        }

        [Test]
        public void Entries_round_trip()
        {
            var json = Write(
                new FadeEntry
                {
                    Id = 42,
                    ModelPath = "models/scene/stone01.glb",
                    DisplayName = "stone",
                    EnableDirectionalLight = true,
                    EnablePointLights = true,
                    EditorCategory = 1,
                    Flag = 2,
                    UsesAreaAmbientColor = true,
                    UsesTerrainColor = true,
                    Fade = new SceneObjectFade { MeshIndices = new[] { 1, 2 }, MinOpacity = 0.5f },
                },
                new PointLightEntry
                {
                    Id = 7,
                    Kind = SceneObjectKind.PointLight,
                    Color = new Rgb(255, 128, 0),
                    Range = 500,
                    Attenuation = 0.7f,
                    AnimationId = 9,
                });

            var entries = Read(json);

            var faded = (FadeEntry)entries[0];

            Assert.That(faded.EnableDirectionalLight, Is.True);
            Assert.That(faded.EnablePointLights, Is.True);
            Assert.That(faded.EditorCategory, Is.EqualTo(1));
            Assert.That(faded.Flag, Is.EqualTo(2));
            Assert.That(faded.UsesAreaAmbientColor, Is.True);
            Assert.That(faded.UsesTerrainColor, Is.True);
            Assert.That(faded.Fade.MeshIndices, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(faded.Fade.MinOpacity, Is.EqualTo(0.5f));

            var light = (PointLightEntry)entries[1];

            Assert.That(light.Color, Is.EqualTo(new Rgb(255, 128, 0)));
            Assert.That(light.Range, Is.EqualTo(500));
            Assert.That(light.Attenuation, Is.EqualTo(0.7f));
            Assert.That(light.AnimationId, Is.EqualTo(9));
        }

        [Test]
        public void A_kind_writes_as_its_camel_case_name()
        {
            var json = Write(new PointLightEntry { Id = 7, Kind = SceneObjectKind.PointLight });

            Assert.That(json, Does.Contain("\"kind\": \"pointLight\""));
        }

        [Test]
        public void The_table_lives_at_one_tree_path()
        {
            Assert.That(SceneObjectTable.Path, Is.EqualTo("tables/scene-objects.json"));
        }

        [Test]
        public void The_table_looks_up_by_id_and_keeps_file_order()
        {
            var table = new SceneObjectTable(new[]
            {
                new SceneObjectEntry { Id = 42 },
                new SceneObjectEntry { Id = 7 },
            });

            Assert.That(table.Select(entry => entry.Id), Is.EqualTo(new[] { 42, 7 }));
            Assert.That(table.TryGetById(7, out var entry), Is.True);
            Assert.That(entry.Id, Is.EqualTo(7));
            Assert.That(table.TryGetById(9000, out _), Is.False);
        }

        [Test]
        public void Duplicate_ids_keep_the_last_entry()
        {
            var table = new SceneObjectTable(new[]
            {
                new SceneObjectEntry { Id = 42, DisplayName = "first" },
                new SceneObjectEntry { Id = 42, DisplayName = "last" },
            });

            Assert.That(table[42].DisplayName, Is.EqualTo("last"));
            Assert.That(table.Count, Is.EqualTo(2), "enumeration keeps every row in file order");
        }
    }
}
