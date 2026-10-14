using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Top.Contracts;
using Top.Contracts.Tables;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;
using Top.Contracts.Tables.World;
using Top.Conversion.Pipeline;
using Top.Legacy.Tables.Custom;
using Top.Legacy.Tables.Records;
using Characters = Top.Contracts.Tables.Characters;

namespace Top.Conversion.Tests.Pipeline
{
    public class TableConverterTests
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

        private static SceneObjectInfoRecord Row(int id, string fileName)
        {
            return new SceneObjectInfoRecord { Id = id, Name = fileName };
        }

        private static readonly TerrainInfoRecord[] TerrainRows =
        [
            new TerrainInfoRecord
            {
                Id = 3, Name = "texture/terrain/Sand01.bmp", Type = 2,
            },
        ];

        private static readonly MapInfoRecord[] MapRows =
        [
            new MapInfoRecord
            {
                Id = 1, Name = "garner", DisplayName = "Ascaron", ShowSwitch = true,
                InitX = 2202, InitY = 2782,
            },
        ];

        private static readonly AreaRecord[] AreaRows =
        [
            new AreaRecord { Id = 1, Name = "Argent City", IsCity = true },
            new AreaRecord { Id = 2, Name = "Andes Forest Haven" },
            new AreaRecord { Id = 3, Name = "" },
        ];

        private static readonly TipsList Tips = new TipsList
        {
            Lines = ["At every new level you gain stat points.", "", "You can reset your Stats using Stat Reset."],
        };

        private static readonly CharacterInfoRecord[] CharacterRows =
        [
            new CharacterInfoRecord
            {
                Id = 1, Name = "Long Haired Guy", ModalType = CharacterModalType.MainCharacter,
                ControlType = CharacterControlType.Player, Model = 3, Height = 5.5f, Radius = 12, Territory = 1,
                SeaHeight = 30, Parts = [2246, 0, 464, 640, 816, 1, 7, 7], ActionId = 4, Shadow = 1,
                Transparency = 100, CanFace = true, Cyclone = true, Level = 1, MoveSpeed = 480, NextExp = 20,
                Fame = 1, Ap = 2, Tp = 3, Gold = 4, Scaling = Vector3.One,
            },
            new CharacterInfoRecord
            {
                Id = 6, Name = "Weird Monster", ModalType = CharacterModalType.Other, Model = 55,
                Height = 9f, Radius = 20, Parts = [1, 1, 0, 0, 0, 0, 0, 0], ActionId = 9,
            },
            new CharacterInfoRecord
            {
                Id = 9, Name = "Trade Ship", ModalType = CharacterModalType.Boat, Model = 70, ActionId = 401,
            },
            new CharacterInfoRecord
            {
                Id = 879, Name = "Ami Newbie Phantom", ModalType = CharacterModalType.MainCharacter, Model = 3,
                ControlType = CharacterControlType.Npc, Parts = [2246, 0, 464, 640, 816, 7, 7, 7], ActionId = 4,
            },
            new CharacterInfoRecord
            {
                Id = 2, Name = "Lance", ModalType = CharacterModalType.MainCharacter, Model = 0, ActionId = 1,
            },
            new CharacterInfoRecord
            {
                Id = 3, Name = "Carsten", ModalType = CharacterModalType.MainCharacter, Model = 1, ActionId = 2,
            },
            new CharacterInfoRecord
            {
                Id = 4, Name = "Phyllis", ModalType = CharacterModalType.MainCharacter, Model = 2, ActionId = 3,
            },
        ];

        /// <summary>
        /// Action set 4 is a main character's, on the stance grid: an action is
        /// its pose in the fists column and 54 more in each column after it.
        /// Action 1 is the same in fists and sword, action 4 is the same in fists
        /// and sword but not in two-hand sword, action 5 keeps its range in sword
        /// but not its key frame, and action 40 exists in dual swords only. Action
        /// set 9 is a monster's, with key frames, set 12 a monster's with one key
        /// frame, and set 401 a boat's.
        /// </summary>
        private const string ActionRows = """
            4
            \t1\t10\t20
            \t55\t10\t20
            \t4\t30\t40
            \t58\t30\t40
            \t112\t50\t60
            \t5\t90\t99\t92
            \t59\t90\t99\t95
            \t202\t70\t80
            9
            \t1\t0\t10\t0\t9
            \t2\t11\t20\t15
            12
            \t7\t0\t10\t5
            401
            \t1\t0\t5
            """;

        private static readonly ItemInfoRecord[] ItemRows =
        [
            new ItemInfoRecord
            {
                Id = 464, Name = "Novice Tunic", Icon = "e0020", Type = ItemType.Armor, EquipSlots = [2],
                Modules = ["10110002", "0000610002", "0001610002", "0002610002", "0"],
            },
            new ItemInfoRecord
            {
                Id = 2000, Name = "Short Hair", Icon = "0", Type = ItemType.Hairdo, EquipSlots = [0],
                Modules = ["10130005", "0000000001", "0", "0", "0"],
            },
            new ItemInfoRecord
            {
                Id = 1, Name = "Short Sword", Icon = "W0001", Type = ItemType.Sword, EquipSlots = [9, 6],
                Modules = ["0", "01010001", "02010001", "03010070", "0"],
            },
        ];

        private static readonly MusicInfoRecord[] MusicRows =
        [
            new MusicInfoRecord { Id = 272, Name = "music/sound/monster/72.wav", IsSound = true },
            new MusicInfoRecord { Id = 274, Name = "music/sound/monster/74.wav", IsSound = true },
        ];

        private static CharacterInfoRecord ForestSpirit()
        {
            return new CharacterInfoRecord
            {
                Id = 103, Name = "Forest Spirit", ModalType = CharacterModalType.Other,
                ControlType = CharacterControlType.Monster, Model = 110, ActionId = 12, FeffIds = [97, 0, 98],
                EffectActionIds = [0, 392, 6], Shadow = 1, Transparency = 50, FootfallSound = 272,
                BreathSound = -1, DeathSound = 274, CanFace = true, Height = 2.126f, Radius = 40,
                BirthBehaviors = [1, 5, 0], DeathBehaviors = [2, 5], BornEffect = 399, DieEffect = 398,
                DormancyAction = 3, DieAction = 1, HpEffects = [493, 0, 491], Level = 3, Exp = 7, MaxHp = 69,
                Hp = 1, MaxSp = 10000, Sp = 1, MinAttack = 9, MaxAttack = 14, Defense = 6, PhysicalResist = 2,
                Hit = 9, Dodge = 8, Critical = 10, MagicFind = 196, HpRecovery = 1, SpRecovery = 2,
                AttackSpeed = 2000, AttackDistance = 180, MoveSpeed = 300, CollectSpeed = 4, Strength = 5,
                Agility = 6, Accuracy = 7, Constitution = 8, Spirit = 9, Luck = 10, LeftHandValue = 20, Spri = 11,
                Ai = CharacterAiType.AttackReactive, Vision = 1000, ChaseDistance = 1500,
                SkillIds = [25, 26, -1, 27], SkillRates = [100, 50, -1, 100],
                DropIds = [1620, 0, 4400, -1], DropRates = [250, 300, 1000, -1], QuestDropIds = [0],
                QuestDropRates = [0], Scaling = new Vector3(1f, 1.5f, 1f),
            };
        }

        private TableConverter CharacterConverter(params CharacterInfoRecord[] characters)
        {
            var tables = new ClientTables(new Top.Legacy.Tables.Table<CharacterInfoRecord>([..characters]), null, null,
                ReadActions(ActionRows), clientAttributes: ReadClientAttributes(),
                music: new Top.Legacy.Tables.Table<MusicInfoRecord>([..MusicRows]));

            return new TableConverter(_client.Settings(), tables);
        }

        private static string Compact(string json)
        {
            return JToken.Parse(json).ToString(Formatting.None);
        }

        private TableConverter Converter(bool overwrite = true, params SceneObjectInfoRecord[] rows)
        {
            return Converter(ItemRows, overwrite, rows);
        }

        private TableConverter Converter(ItemInfoRecord[] items, bool overwrite = true,
            params SceneObjectInfoRecord[] rows)
        {
            var tables = new ClientTables(
                new Top.Legacy.Tables.Table<CharacterInfoRecord>([..CharacterRows]),
                new Top.Legacy.Tables.Table<ItemInfoRecord>([..items]),
                new Top.Legacy.Tables.Table<SceneObjectInfoRecord>([..rows]), ReadActions(ActionRows),
                new Top.Legacy.Tables.Table<TerrainInfoRecord>([..TerrainRows]),
                new Top.Legacy.Tables.Table<MapInfoRecord>([..MapRows]),
                new Top.Legacy.Tables.Table<ShipInfoRecord>([new ShipInfoRecord { Id = 1, Name = "Guppy", HullId = 43 }]),
                new Top.Legacy.Tables.Table<ShipItemInfoRecord>([ShipPart(43, 2004000000)]),
                new Top.Legacy.Tables.Table<AreaRecord>([..AreaRows]),
                Tips,
                ReadClientAttributes(),
                new Top.Legacy.Tables.Table<StoneInfoRecord>([..StoneRows]),
                new Top.Legacy.Tables.Table<ItemPreRecord>([..PrefixRows]),
                ReadGemHints());

            return new TableConverter(_client.Settings(overwrite), tables);
        }

        private static readonly ItemPreRecord[] PrefixRows =
        [
            new ItemPreRecord { Id = 0, Name = "0" },
            new ItemPreRecord { Id = 1, Name = "Mammoth " },
            new ItemPreRecord { Id = 36, Name = "Uncommon " },
        ];

        private static readonly StoneInfoRecord[] StoneRows =
        [
            new StoneInfoRecord
            {
                Id = 1, Name = "Fiery Gem", ItemId = 878, EquipPositions = [1], Type = 1,
                HintFunction = "ItemHint_LieYanS", ItemRgb = 0xF6D243,
            },
            new StoneInfoRecord
            {
                Id = 10, Name = "Gem of Striking", ItemId = 861, EquipPositions = [23], Type = 4,
                HintFunction = "ItemHint_YingYanS", ItemRgb = 0xEB4E68,
            },
            new StoneInfoRecord
            {
                Id = 17, Name = "Yellow Jade", ItemId = 6832, EquipPositions = [14, 0, 0], Type = 2,
                HintFunction = "ItemHint_HuangYu", ItemRgb = 0xFED330,
            },
            new StoneInfoRecord
            {
                Id = 40, Name = "Key of Apollo", ItemId = 2911, EquipPositions = [0], Type = 1,
                HintFunction = "ItemHint_ABOLUO", ItemRgb = 0xFFA500,
            },
        ];

        private static GemHintScript ReadGemHints()
        {
            using var stream = File.OpenRead(Fixtures.Path("lua/scripts.lua"));

            return GemHintScript.Read(stream);
        }

        private static ClientAttributeScript ReadClientAttributes()
        {
            using var stream = File.OpenRead(Fixtures.Path("lua/CharacterConf.clu"));

            return ClientAttributeScript.Read(stream);
        }

        private static ItemInfoRecord MachinePart(int id, ItemType type, params string[] modules)
        {
            var columns = new[] { "0", "0", "0", "0", "0" };
            modules.CopyTo(columns, 0);

            return new ItemInfoRecord { Id = id, Name = $"item {id}", Type = type, Modules = columns };
        }

        /// <summary>
        /// A player, the boat Ship 01 on framework number 3 and the cannon
        /// tower on framework number 3000, their part items, two ships built
        /// on the boat and the parts those ships show. The action table is
        /// the shipped one.
        /// </summary>
        private TableConverter MachineConverter()
        {
            var boat = new CharacterInfoRecord
            {
                Id = 301, Name = "Ship 01", ModalType = CharacterModalType.Boat, Model = 3, ActionId = 401,
                Parts = [907, 989, 1071, 0, 0, 0, 0, 0], Shadow = 1, Transparency = 100, Scaling = Vector3.One,
            };
            var tower = new CharacterInfoRecord
            {
                Id = 350, Name = "Defense Turret A", ModalType = CharacterModalType.Employee, Model = 3000,
                ActionId = 500, Parts = [1853, 1863, 1873, 0, 0, 0, 0, 0], Transparency = 100,
                Scaling = Vector3.One,
            };
            var hull = MachinePart(907, ItemType.Hull, "2000000000");

            hull.ShipFlag = 2004;

            var items = new[]
            {
                hull,
                MachinePart(989, ItemType.Embolon, "2000000001"),
                MachinePart(1071, ItemType.Mobility, "2000000002", "1153"),
                MachinePart(1153, ItemType.Airscrew, "2000000004"),
                MachinePart(2004, ItemType.BoatSign, "2000000003"),
                MachinePart(1853, (ItemType)61, "3000000000"),
                MachinePart(1863, (ItemType)62, "3000000001"),
                MachinePart(1873, (ItemType)63, "3000000002"),
            };
            var ships = new[]
            {
                new ShipInfoRecord { Id = 11, Name = "Phantom Galley", CharacterId = 301, PoseId = 401, HullId = 1 },
                new ShipInfoRecord { Id = 12, Name = "Silver Dolphin", CharacterId = 301, PoseId = 401, HullId = 2 },
            };
            var shipParts = new[]
            {
                ShipPart(1, 2000000000), ShipPart(2, 2000010000), ShipPart(8, 0), ShipPart(21, 2000000002, 22),
                ShipPart(22, 2000000004), ShipPart(53, 0), ShipPart(146, 0, 29), ShipPart(29, 2001000004),
            };

            using var actions = File.OpenRead(Fixtures.Path("tables/CharacterAction.tx"));

            var tables = new ClientTables(
                new Top.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[0], boat, tower]),
                new Top.Legacy.Tables.Table<ItemInfoRecord>([..items]), null, CharacterActionTable.Read(actions),
                ships: new Top.Legacy.Tables.Table<ShipInfoRecord>([..ships]),
                shipParts: new Top.Legacy.Tables.Table<ShipItemInfoRecord>([..shipParts]));

            return new TableConverter(_client.Settings(), tables);
        }

        private static ShipItemInfoRecord ShipPart(int id, int model, params int[] propellers)
        {
            var motors = new int[4];
            propellers.CopyTo(motors, 0);

            return new ShipItemInfoRecord { Id = id, Name = $"ship part {id}", ModelId = model, Motors = motors };
        }

        private static CharacterActionTable ReadActions(string rows)
        {
            using var stream = new MemoryStream(Encoding.ASCII.GetBytes(rows.Replace("\\t", "\t")));

            return CharacterActionTable.Read(stream);
        }

        private static TableResult Run(TableConverter converter, string unit = "scene-objects")
        {
            return converter.ConvertAll().Single(result => result.Name == unit);
        }

        private string TablePath => Path.Combine(_client.OutputRoot, "tables", "scene-objects.json");

        private List<SceneObjectEntry> Emitted()
        {
            using var stream = File.OpenRead(TablePath);

            return new TableFormat().Read<SceneObjectEntry>(stream);
        }

        private List<TerrainEntry> EmittedTerrains()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "terrains.json"));

            return new TableFormat().Read<TerrainEntry>(stream);
        }

        private List<MapEntry> EmittedMaps()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "maps.json"));

            return new TableFormat().Read<MapEntry>(stream);
        }

        private List<AreaEntry> EmittedAreas()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "areas.json"));

            return new TableFormat().Read<AreaEntry>(stream);
        }

        private List<TipEntry> EmittedTips()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "tips.json"));

            return new TableFormat().Read<TipEntry>(stream);
        }

        private List<Characters.JobEntry> EmittedJobs()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "jobs.json"));

            return new TableFormat().Read<Characters.JobEntry>(stream);
        }

        private List<ItemEntry> EmittedItems()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "items.json"));

            return new TableFormat().Read<ItemEntry>(stream);
        }

        private List<T> EmittedTable<T>(string fileName) where T : TableEntry
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", fileName));

            return new TableFormat().Read<T>(stream);
        }

        private List<RigEntry> EmittedRigs()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "rigs.json"));

            return new TableFormat().Read<RigEntry>(stream);
        }

        private List<ShipEntry> EmittedShips()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "ships.json"));

            return new TableFormat().Read<ShipEntry>(stream);
        }

        private List<ShipPartEntry> EmittedShipParts()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "ship-parts.json"));

            return new TableFormat().Read<ShipPartEntry>(stream);
        }

        private List<Characters.CharacterEntry> EmittedCharacters()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "characters.json"));

            return new TableFormat().Read<Characters.CharacterEntry>(stream);
        }

        [Test]
        public void Every_row_emits_mapped_to_its_id_and_converted_model_path()
        {
            var result = Run(Converter(rows:
            [
                Row(42, "Stone01.lgo"),
                Row(7, string.Empty),
            ]));

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Converted));

            var entries = Emitted();

            Assert.That(entries.Select(entry => entry.Id), Is.EqualTo(new[] { 42, 7 }),
                "every row emits, model file or not");
            Assert.That(entries[0].ModelPath, Is.EqualTo("models/scene/stone01.glb"),
                "resolved by the output layout convention, no model converted first");
            Assert.That(entries[1].ModelPath, Is.Null, "lights, sounds and fog carry no path");
        }

        [Test]
        public void The_whole_row_emits()
        {
            var row = Row(42, "Stone01.lgo");

            row.DisplayName = "stone";
            row.AttachEffectId = 5;
            row.EnableEnvLight = true;
            row.EnablePointLight = true;
            row.Style = 1;
            row.Flag = 2;
            row.SizeFlag = 3;
            row.ShadeFlag = true;
            row.IsReallyBig = true;

            Run(Converter(rows: row));

            var entry = Emitted().Single();

            Assert.That(entry.DisplayName, Is.EqualTo("stone"));
            Assert.That(entry.EnableDirectionalLight, Is.True);
            Assert.That(entry.EnablePointLights, Is.True);
            Assert.That(entry.EditorCategory, Is.EqualTo(1));
            Assert.That(entry.Flag, Is.EqualTo(2));
            Assert.That(entry.UsesAreaAmbientColor, Is.True, "a size flag other than 0 uses the area ambient color");
            Assert.That(entry.UsesTerrainColor, Is.True);
        }

        [Test]
        public void A_scene_object_writes_the_fields_of_the_format_and_no_deleted_field()
        {
            var row = Row(42, "Stone01.lgo");

            row.DisplayName = "stone";
            row.AttachEffectId = 5;
            row.IsReallyBig = true;
            row.FadeObjSeq = [1, 2];
            row.FadeCoefficient = 0.5f;

            Run(Converter(rows: row));

            Assert.That(EmittedJson("scene-objects.json")[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":42,\"fade\":{\"meshIndices\":[1,2],\"minOpacity\":0.5},\"modelPath\":\"models/scene/stone01.glb\","
                + "\"displayName\":\"stone\",\"kind\":\"model\",\"enableDirectionalLight\":false,"
                + "\"enablePointLights\":false,\"editorCategory\":0,\"flag\":0,\"usesAreaAmbientColor\":false,"
                + "\"usesTerrainColor\":false}"));
        }

        [Test]
        public void The_kind_selects_the_variation_the_row_emits_as()
        {
            var fading = Row(1, "Tree01.lgo");
            fading.FadeObjSeq = new[] { 1, 2 };
            fading.FadeCoefficient = 0.5f;

            var light = new SceneObjectInfoRecord
            {
                Id = 2, Name = string.Empty, Type = 3, PointColor = new[] { 255, 128, 0 },
                PointLightRange = 500, PointLightAttenuation = 0.7f, PointLightAnimCtrlId = 9,
            };
            var ambient = new SceneObjectInfoRecord
            {
                Id = 3, Name = string.Empty, Type = 4, EnvColor = new[] { 10, 20, 30 },
            };
            var fog = new SceneObjectInfoRecord
            {
                Id = 4, Name = string.Empty, Type = 5, FogColor = new[] { 1, 2, 3 },
            };
            var sound = new SceneObjectInfoRecord
            {
                Id = 5, Name = string.Empty, Type = 6, EnvSound = "wave.wav", EnvSoundDistance = 950,
            };

            Run(Converter(rows: [fading, light, ambient, fog, sound]));

            var entries = Emitted();

            var faded = (FadeEntry)entries[0];

            Assert.That(faded.Fade.MeshIndices, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(faded.Fade.MinOpacity, Is.EqualTo(0.5f));

            var pointLight = (PointLightEntry)entries[1];

            Assert.That(pointLight.Kind, Is.EqualTo(SceneObjectKind.PointLight));
            Assert.That(pointLight.Color, Is.EqualTo(new Rgb(255, 128, 0)));
            Assert.That(pointLight.Range, Is.EqualTo(500));
            Assert.That(pointLight.Attenuation, Is.EqualTo(0.7f));
            Assert.That(pointLight.AnimationId, Is.EqualTo(9));
            Assert.That(((AmbientLightEntry)entries[2]).Color, Is.EqualTo(new Rgb(10, 20, 30)));
            Assert.That(((FogEntry)entries[3]).Color, Is.EqualTo(new Rgb(1, 2, 3)));

            var emitted = (SoundEntry)entries[4];

            Assert.That(emitted.SoundPath, Is.EqualTo("wave.wav"));
            Assert.That(emitted.MaxDistance, Is.EqualTo(9.5f), "the legacy distance is in centimetres");
        }

        [Test]
        public void An_ordinary_row_without_fade_data_emits_as_the_base()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")));

            Assert.That(Emitted().Single().GetType(), Is.EqualTo(typeof(SceneObjectEntry)));
        }

        [Test]
        public void A_missing_catalog_fails()
        {
            var settings = _client.Settings();
            var tables = new ClientTables(null, null, null, null);

            var result = Run(new TableConverter(settings, tables));

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Failed));
            Assert.That(File.Exists(TablePath), Is.False);
            Assert.That(_log.Errors, Has.Some.Contains("scene-objects"));
        }

        [Test]
        public void A_table_already_in_the_tree_is_skipped_without_overwrite()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")));

            var result = Run(Converter(overwrite: false, Row(42, "Stone01.lgo"), Row(7, string.Empty)));

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Skipped));
            Assert.That(Emitted(), Has.Count.EqualTo(1));
        }

        [Test]
        public void Every_terrain_row_emits_with_its_converted_texture_path()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "terrains");

            var entry = EmittedTerrains().Single();

            Assert.That(entry.Id, Is.EqualTo(3), "the id tiles carry");
            Assert.That(entry.TexturePath, Is.EqualTo("textures/terrain/sand01.png"));
            Assert.That(entry.EditorCategory, Is.EqualTo(2), "the original type number is kept");
            Assert.That(entry.LeavesFootprints, Is.False);
            Assert.That(EmittedJson("terrains.json")[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":3,\"texturePath\":\"textures/terrain/sand01.png\",\"editorCategory\":2,\"leavesFootprints\":false}"));
        }

        [Test]
        public void Every_map_row_emits_with_its_converted_map_path()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "maps");

            var entry = EmittedMaps().Single();

            Assert.That(entry.Id, Is.EqualTo(1));
            Assert.That(entry.Name, Is.EqualTo("garner"), "the name the server addresses the map by");
            Assert.That(entry.MapPath, Is.EqualTo("maps/garner.map"));
            Assert.That(entry.DisplayName, Is.EqualTo("Ascaron"));
            Assert.That(entry.ShowsAreaNames, Is.True);
            Assert.That(entry.StartPosition, Is.EqualTo(new Float2(2202f, 2782f)), "the legacy start is in metres");
            Assert.That(entry.LightDirection, Is.EqualTo(new Float3(1f, 1f, -1f)));
            Assert.That(entry.LightColor, Is.EqualTo(new Rgb(255, 255, 255)));
            Assert.That(EmittedJson("maps.json")[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":1,\"name\":\"garner\",\"mapPath\":\"maps/garner.map\",\"displayName\":\"Ascaron\","
                + "\"showsAreaNames\":true,\"startPosition\":{\"x\":2202.0,\"y\":2782.0},"
                + "\"lightDirection\":{\"x\":1.0,\"y\":1.0,\"z\":-1.0},\"lightColor\":{\"r\":255,\"g\":255,\"b\":255}}"));
        }

        [Test]
        public void Every_area_row_emits_its_name_and_its_kind()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "areas");

            var entries = EmittedAreas();

            Assert.That(entries.Select(entry => (entry.Id, entry.Name, entry.Kind)), Is.EqualTo(new[]
            {
                (1, "Argent City", AreaKind.City), (2, "Andes Forest Haven", AreaKind.Field),
                (3, (string)null, AreaKind.Field),
            }));
            Assert.That(EmittedJson("areas.json")[0].ToString(Formatting.None),
                Is.EqualTo("{\"id\":1,\"name\":\"Argent City\",\"kind\":\"city\"}"));
        }

        [Test]
        public void Every_tip_line_emits_in_file_order_with_its_line_number()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "tips");

            var entries = EmittedTips();

            Assert.That(entries.Select(entry => (entry.Id, entry.Text)), Is.EqualTo(new[]
            {
                (1, "At every new level you gain stat points."), (2, ""), (3, "You can reset your Stats using Stat Reset."),
            }));
        }

        [Test]
        public void The_job_table_emits_the_nineteen_names_by_job_index()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "jobs");

            Assert.That(EmittedJobs().Select(entry => (entry.Id, entry.Name)), Is.EqualTo(new[]
            {
                (0, "Newbie"), (1, "Swordsman"), (2, "Hunter"), (3, "Sailor"), (4, "Explorer"), (5, "Herbalist"),
                (6, "Engineer"), (7, "Merchant"), (8, "Champion"), (9, "Crusader"), (10, "White Knight"),
                (11, "Animal Tamer"), (12, "Sharpshooter"), (13, "Cleric"), (14, "Seal master"), (15, "Captain"),
                (16, "Voyager"), (17, "Upstart"), (18, "Engineer"),
            }));
        }

        [Test]
        public void A_creature_writes_every_field_of_the_format()
        {
            Run(CharacterConverter(ForestSpirit()), "characters");

            Assert.That(EmittedJson("characters.json")[0].ToString(Formatting.None), Is.EqualTo(Compact("""
                {
                  "id": 103, "name": "Forest Spirit", "controlType": "monster",
                  "body": {
                    "kind": "creature", "rigId": 12, "modelPath": "models/character/0110.glb",
                    "scale": { "x": 1.0, "y": 1.5, "z": 1.0 }, "opacity": 0.5, "castsShadow": true
                  },
                  "size": { "height": 2.126, "radius": 0.4 },
                  "movement": { "terrain": "land", "seaLevelOffset": 0.0, "rotatable": true, "liftable": false },
                  "portrait": null,
                  "sounds": {
                    "footstepPath": "music/sound/monster/72.wav", "breathPath": null,
                    "deathPath": "music/sound/monster/74.wav"
                  },
                  "effects": {
                    "attachedEffectIds": [97, 98],
                    "animationEventEffects": [{ "event": "hit", "effectId": 392, "dummy": 6 }],
                    "lowHp": [{ "below": 0.2, "effectId": 493 }, { "below": 0.8, "effectId": 491 }],
                    "spawnEffectId": 399, "deathEffectId": 398
                  },
                  "transitions": { "spawn": ["fadeIn", "fastSink"], "death": ["fadeOut", "fastSink"] },
                  "restActionId": 3, "deathKnockbackChance": 0.11111111,
                  "level": 3, "experience": 7,
                  "stats": {
                    "hp": 69, "sp": 10000, "minAttack": 9, "maxAttack": 14, "defense": 6, "physicalResist": 2,
                    "hitRate": 9, "dodgeRate": 8, "criticalChance": 0.1, "dropChanceBonus": 1.96,
                    "hpRecovery": 1, "spRecovery": 2, "attackSpeed": 50.0, "attackRange": 1.8, "moveSpeed": 3.0,
                    "gatheringSpeed": 4, "strength": 5, "agility": 6, "accuracy": 7, "constitution": 8,
                    "spirit": 9, "luck": 10
                  },
                  "offHandEfficiency": 0.2, "cannonballSpeed": 11,
                  "ai": { "type": "defensive", "visionRange": 10.0, "chaseRange": 15.0 },
                  "skills": [{ "skillId": 25, "chance": 1.0 }, { "skillId": 26, "chance": 0.5 }],
                  "loot": [{ "itemId": 1620, "chance": 0.4 }, { "itemId": 4400, "chance": 0.1 }],
                  "questLoot": [],
                  "startingStats": null
                }
                """)));
        }

        [Test]
        public void A_player_writes_every_field_of_the_format()
        {
            Run(CharacterConverter(CharacterRows[0]), "characters");

            Assert.That(EmittedJson("characters.json")[0].ToString(Formatting.None), Is.EqualTo(Compact("""
                {
                  "id": 1, "name": "Lance", "controlType": "player",
                  "body": {
                    "kind": "player", "rigId": 4,
                    "defaultItemIds": {
                      "head": 2246, "body": 464, "gloves": 640, "shoes": 816, "leftHand": 1, "rightHand": 7
                    },
                    "scale": { "x": 1.0, "y": 1.0, "z": 1.0 }, "opacity": 1.0, "castsShadow": true
                  },
                  "size": { "height": 5.5, "radius": 0.12 },
                  "movement": { "terrain": "sea", "seaLevelOffset": 0.3, "rotatable": true, "liftable": true },
                  "portrait": { "angle": 30, "distance": 2.25, "height": 0.65 },
                  "sounds": { "footstepPath": null, "breathPath": null, "deathPath": null },
                  "effects": {
                    "attachedEffectIds": [], "animationEventEffects": [], "lowHp": [], "spawnEffectId": 0,
                    "deathEffectId": 0
                  },
                  "transitions": { "spawn": [], "death": [] },
                  "restActionId": 0, "deathKnockbackChance": 0.0,
                  "level": 1, "experience": 0,
                  "stats": {
                    "hp": 0, "sp": 0, "minAttack": 0, "maxAttack": 0, "defense": 0, "physicalResist": 0,
                    "hitRate": 0, "dodgeRate": 0, "criticalChance": 0.0, "dropChanceBonus": 0.0,
                    "hpRecovery": 0, "spRecovery": 0, "attackSpeed": 0.0, "attackRange": 0.0, "moveSpeed": 4.8,
                    "gatheringSpeed": 0, "strength": 0, "agility": 0, "accuracy": 0, "constitution": 0,
                    "spirit": 0, "luck": 0
                  },
                  "offHandEfficiency": 0.0, "cannonballSpeed": 0,
                  "ai": { "type": "none", "visionRange": 0.0, "chaseRange": 0.0 },
                  "skills": [], "loot": [], "questLoot": [],
                  "startingStats": {
                    "experience": 0, "nextLevelExperience": 20, "reputation": 1, "attributePoints": 2,
                    "skillPoints": 3, "gold": 4
                  }
                }
                """)));
        }

        [Test]
        public void A_boat_and_a_tower_write_the_body_of_their_kind_and_every_field()
        {
            Run(MachineConverter(), "characters");

            var entries = EmittedJson("characters.json").ToDictionary(entry => (int)entry["id"]);

            Assert.That(entries[301].ToString(Formatting.None), Is.EqualTo(Compact("""
                {
                  "id": 301, "name": "Ship 01", "controlType": "none",
                  "body": {
                    "kind": "boat", "rigId": 401,
                    "partPaths": {
                      "hull": "models/machine/2000000000.glb", "bow": "models/machine/2000000001.glb",
                      "engine": "models/machine/2000000002.glb", "flag": "models/machine/2000000003.glb",
                      "propeller1": "models/machine/2000000004.glb"
                    },
                    "scale": { "x": 1.0, "y": 1.0, "z": 1.0 }, "opacity": 1.0, "castsShadow": true
                  },
                  "size": { "height": 0.0, "radius": 0.0 },
                  "movement": { "terrain": "land", "seaLevelOffset": 0.0, "rotatable": false, "liftable": false },
                  "portrait": null,
                  "sounds": { "footstepPath": null, "breathPath": null, "deathPath": null },
                  "effects": {
                    "attachedEffectIds": [], "animationEventEffects": [], "lowHp": [], "spawnEffectId": 0,
                    "deathEffectId": 0
                  },
                  "transitions": { "spawn": [], "death": [] },
                  "restActionId": 0, "deathKnockbackChance": 0.0,
                  "level": 0, "experience": 0,
                  "stats": {
                    "hp": 0, "sp": 0, "minAttack": 0, "maxAttack": 0, "defense": 0, "physicalResist": 0,
                    "hitRate": 0, "dodgeRate": 0, "criticalChance": 0.0, "dropChanceBonus": 0.0,
                    "hpRecovery": 0, "spRecovery": 0, "attackSpeed": 0.0, "attackRange": 0.0, "moveSpeed": 0.0,
                    "gatheringSpeed": 0, "strength": 0, "agility": 0, "accuracy": 0, "constitution": 0,
                    "spirit": 0, "luck": 0
                  },
                  "offHandEfficiency": 0.0, "cannonballSpeed": 0,
                  "ai": { "type": "none", "visionRange": 0.0, "chaseRange": 0.0 },
                  "skills": [], "loot": [], "questLoot": [],
                  "startingStats": null
                }
                """)), "hull, bow, engine, the flag the hull names and the propellers the engine names");
            Assert.That(entries[350].ToString(Formatting.None), Is.EqualTo(Compact("""
                {
                  "id": 350, "name": "Defense Turret A", "controlType": "none",
                  "body": {
                    "kind": "tower", "rigId": 500,
                    "partPaths": {
                      "base": "models/machine/3000000000.glb", "head": "models/machine/3000000001.glb",
                      "tube": "models/machine/3000000002.glb"
                    },
                    "scale": { "x": 1.0, "y": 1.0, "z": 1.0 }, "opacity": 1.0, "castsShadow": false
                  },
                  "size": { "height": 0.0, "radius": 0.0 },
                  "movement": { "terrain": "land", "seaLevelOffset": 0.0, "rotatable": false, "liftable": false },
                  "portrait": null,
                  "sounds": { "footstepPath": null, "breathPath": null, "deathPath": null },
                  "effects": {
                    "attachedEffectIds": [], "animationEventEffects": [], "lowHp": [], "spawnEffectId": 0,
                    "deathEffectId": 0
                  },
                  "transitions": { "spawn": [], "death": [] },
                  "restActionId": 0, "deathKnockbackChance": 0.0,
                  "level": 0, "experience": 0,
                  "stats": {
                    "hp": 0, "sp": 0, "minAttack": 0, "maxAttack": 0, "defense": 0, "physicalResist": 0,
                    "hitRate": 0, "dodgeRate": 0, "criticalChance": 0.0, "dropChanceBonus": 0.0,
                    "hpRecovery": 0, "spRecovery": 0, "attackSpeed": 0.0, "attackRange": 0.0, "moveSpeed": 0.0,
                    "gatheringSpeed": 0, "strength": 0, "agility": 0, "accuracy": 0, "constitution": 0,
                    "spirit": 0, "luck": 0
                  },
                  "offHandEfficiency": 0.0, "cannonballSpeed": 0,
                  "ai": { "type": "none", "visionRange": 0.0, "chaseRange": 0.0 },
                  "skills": [], "loot": [], "questLoot": [],
                  "startingStats": null
                }
                """)));
        }

        [Test]
        public void Every_body_kind_reads_back_as_its_typed_entry_with_its_slots()
        {
            Run(MachineConverter(), "characters");

            var entries = EmittedCharacters().ToDictionary(entry => entry.Id);
            var player = (Characters.Bodies.PlayerBody)entries[1].Body;
            var boat = (Characters.Bodies.BoatBody)entries[301].Body;
            var tower = (Characters.Bodies.TowerBody)entries[350].Body;

            Assert.That(player.DefaultItemIds, Is.EqualTo(new Dictionary<EquipmentSlot, int>
            {
                [EquipmentSlot.Head] = 2246, [EquipmentSlot.Body] = 464, [EquipmentSlot.Gloves] = 640,
                [EquipmentSlot.Shoes] = 816, [EquipmentSlot.LeftHand] = 1, [EquipmentSlot.RightHand] = 7,
            }), "an empty slot is left out, and parts 5 and 6 are the hands");
            Assert.That(boat.PartPaths.Keys, Is.EqualTo(new[]
            {
                Characters.Bodies.BoatSlot.Hull, Characters.Bodies.BoatSlot.Bow, Characters.Bodies.BoatSlot.Engine,
                Characters.Bodies.BoatSlot.Flag, Characters.Bodies.BoatSlot.Propeller1,
            }));
            Assert.That(tower.PartPaths[Characters.Bodies.TowerSlot.Tube], Is.EqualTo("models/machine/3000000002.glb"));
            Assert.That(entries[1].Movement.Terrain, Is.EqualTo(Characters.MovementTerrain.Sea));
            Assert.That(entries[1].Portrait.Distance, Is.EqualTo(2.25f));
            Assert.That(entries[1].StartingStats.NextLevelExperience, Is.EqualTo(20));
            Assert.That(entries[301].Portrait, Is.Null, "a type the script sets no camera for has no portrait");
            Assert.That(entries[301].StartingStats, Is.Null, "only the playable rows start with stats");
        }

        [Test]
        public void A_creature_reads_back_its_groups_in_metres_and_fractions()
        {
            Run(CharacterConverter(ForestSpirit()), "characters");

            var entry = EmittedCharacters().Single();

            Assert.That(entry.ControlType, Is.EqualTo(Characters.ControlType.Monster));
            Assert.That(entry.Body, Is.TypeOf<Characters.Bodies.CreatureBody>());
            Assert.That(entry.Size.Height, Is.EqualTo(2.126f));
            Assert.That(entry.Size.Radius, Is.EqualTo(0.4f));
            Assert.That(entry.Effects.AnimationEventEffects.Single().Event, Is.EqualTo(AnimationEvent.Hit));
            Assert.That(entry.Transitions.Death,
                Is.EqualTo(new[] { Characters.Transition.FadeOut, Characters.Transition.FastSink }));
            Assert.That(entry.Stats.AttackSpeed, Is.EqualTo(50f));
            Assert.That(entry.Stats.AttackRange, Is.EqualTo(1.8f));
            Assert.That(entry.Stats.MoveSpeed, Is.EqualTo(3f));
            Assert.That(entry.Ai.Type, Is.EqualTo(Characters.AiType.Defensive));
            Assert.That(entry.Ai.VisionRange, Is.EqualTo(10f));
            Assert.That(entry.Ai.ChaseRange, Is.EqualTo(15f));
            Assert.That(entry.Loot.Select(loot => loot.ItemId), Is.EqualTo(new[] { 1620, 4400 }),
                "an item 0 is no loot, and -1 ends the list");
            Assert.That(entry.Loot.Select(loot => loot.Chance), Is.EqualTo(new[] { 0.4f, 0.1f }));
            Assert.That(entry.Portrait, Is.Null);
            Assert.That(entry.StartingStats, Is.Null);
        }

        [Test]
        public void The_playable_rows_take_the_display_names_of_their_characters()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "characters");

            Assert.That(EmittedCharacters().ToDictionary(entry => entry.Id, entry => entry.Name), Is.EqualTo(
                new Dictionary<int, string>
                {
                    [1] = "Lance", [6] = "Weird Monster", [9] = "Trade Ship", [879] = "Ami Newbie Phantom",
                    [2] = "Carsise", [3] = "Phyllis", [4] = "Ami",
                }));
        }

        [Test]
        public void A_portrait_is_the_camera_the_script_sets_for_the_type()
        {
            var guard = new CharacterInfoRecord
            {
                Id = 789, Name = "Abyss Guard", ModalType = CharacterModalType.Other, Model = 55, ActionId = 9,
            };

            Run(CharacterConverter(guard), "characters");

            Assert.That(EmittedJson("characters.json")[0]["portrait"].ToString(Formatting.None),
                Is.EqualTo(Compact("""{ "angle": 357, "distance": 15.0, "height": 3.0 }""")));
        }

        [Test]
        public void An_effect_at_a_key_frame_that_is_no_one_animation_event_is_left_out_and_reported()
        {
            var monster = new CharacterInfoRecord
            {
                Id = 20, Name = "Blacksmith", ModalType = CharacterModalType.Other, Model = 55, ActionId = 9,
                EffectActionIds = [1, 392, 6],
            };

            Run(CharacterConverter(monster), "characters");

            Assert.That(EmittedJson("characters.json")[0]["effects"]["animationEventEffects"].ToString(Formatting.None),
                Is.EqualTo("[]"),
                "key frame 1 of pose 1 is its second breath event, which its first key frame also fires");
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "characterinfo 20 'Blacksmith' shows effect 392 at key frame 1, which is no one animation event of rig 9, " +
                "so the effect is left out",
            }));
        }

        [Test]
        public void An_ai_that_no_server_script_runs_becomes_none_and_is_reported()
        {
            var thief = new CharacterInfoRecord
            {
                Id = 1281, Name = "Thief", ModalType = CharacterModalType.Other, Model = 55, ActionId = 9,
                Ai = (CharacterAiType)31,
            };

            Run(CharacterConverter(thief), "characters");

            Assert.That(EmittedCharacters().Single().Ai.Type, Is.EqualTo(Characters.AiType.None));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "characterinfo 1281 'Thief' has AI 31, which no server AI script runs, so it takes AI none",
            }));
        }

        [Test]
        public void Every_action_set_of_a_player_a_boat_or_a_tower_emits_one_rig_keyed_by_its_id()
        {
            var results = MachineConverter().ConvertAll().ToList();

            var entries = EmittedRigs();

            Assert.That(entries.Select(entry => entry.Id), Is.EqualTo(new[] { 4, 401, 500 }));
            Assert.That(entries.Select(entry => entry.SkeletonPath), Is.EqualTo(new[] { "rigs/0003.glb", null, null }),
                "only a player rig has a skeleton");
            Assert.That(results.Select(result => result.Name), Has.No.Member("actionsets"));
            Assert.That(File.Exists(Path.Combine(_client.OutputRoot, "tables", "actionsets.json")), Is.False);
        }

        [Test]
        public void The_tower_action_set_plays_its_seventeen_identical_ranges_as_one_clip()
        {
            Run(MachineConverter(), "rigs");

            var tower = EmittedRigs().Single(entry => entry.Id == 500);

            Assert.That(tower.Clips.Select(clip => (clip.Name, clip.FilePath, clip.Animation)),
                Is.EqualTo(new[] { ("01_waiting", (string)null, (string)null) }),
                "the clip is in the part that plays it, not in a file of its own");
            Assert.That(tower.Actions.Select(action => (action.Id, action.Stance, action.Clip)),
                Is.EqualTo(Enumerable.Range(1, 17).Select(action => (action, (Stance?)null, "01_waiting"))));
        }

        [Test]
        public void The_boat_action_set_names_each_clip_after_the_lowest_action_that_plays_it()
        {
            Run(MachineConverter(), "rigs");

            var boat = EmittedRigs().Single(entry => entry.Id == 401);

            Assert.That(boat.Clips.Select(clip => clip.Name),
                Is.EqualTo(new[] { "01_waiting", "07_attack", "17_die", "39_falldown" }));
            Assert.That(boat.Actions.Where(action => action.Id is 13 or 8).Select(action => action.Clip),
                Is.EqualTo(new[] { "07_attack", "01_waiting" }));
            Assert.That(boat.Actions.Single(action => action.Id == 7).Events.Select(e => (e.Name, e.Time)),
                Is.EqualTo(new[] { ("hit", 0.1f) }), "key frame 43 of the range 40-45");
        }

        [Test]
        public void Every_ship_emits_its_hull()
        {
            Run(MachineConverter(), "ships");

            Assert.That(EmittedShips().Select(entry => (entry.Id, entry.HullPartId)), Is.EqualTo(new[] { (11, 1), (12, 2) }));
            Assert.That(EmittedJson("ships.json")[0].ToString(Formatting.None), Is.EqualTo("{\"id\":11,\"hullPartId\":1}"));
        }

        [Test]
        public void A_ship_part_emits_the_model_it_shows_and_the_propellers_it_turns()
        {
            Run(MachineConverter(), "ship-parts");

            Assert.That(EmittedShipParts().Select(entry => (entry.Id, entry.ModelPath, entry.PropellerPartIds)), Is.EqualTo(new[]
            {
                (1, "models/machine/2000000000.glb", new int[0]),
                (2, "models/machine/2000010000.glb", new int[0]),
                (21, "models/machine/2000000002.glb", new[] { 22 }),
                (22, "models/machine/2000000004.glb", new int[0]),
                (146, null, new[] { 29 }),
                (29, "models/machine/2001000004.glb", new int[0]),
            }), "a part with no model and no propeller shows nothing, as cannons and components do");
            Assert.That(EmittedJson("ship-parts.json")[2].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":21,\"modelPath\":\"models/machine/2000000002.glb\",\"propellerPartIds\":[22]}"),
                "an empty propeller slot is left out");
        }

        [Test]
        public void A_humanoid_npc_references_the_rig_of_its_action_set()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "characters");

            var npc = EmittedCharacters().Single(entry => entry.Id == 879);

            Assert.That(npc.Body, Is.TypeOf<Characters.Bodies.PlayerBody>());
            Assert.That(npc.Body.RigId, Is.EqualTo(4));
        }

        [Test]
        public void Every_worn_item_emits_its_equip_slots_and_a_model_per_player_rig()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "items");

            var entries = EmittedItems().ToDictionary(entry => entry.Id);

            Assert.That(entries[464].EquipSlots, Is.EqualTo(new[] { 2 }));
            Assert.That(entries[464].ModelPaths, Is.EqualTo(new Dictionary<int, string>
            {
                [1] = "models/character/0000610002.glb",
                [2] = "models/character/0001610002.glb",
                [3] = "models/character/0002610002.glb",
            }), "the key is the rig of the body type, and the last rig has no mesh for this item");

            Assert.That(entries[2000].EquipSlots, Is.EqualTo(new[] { 0 }));
            Assert.That(entries[2000].ModelPaths,
                Is.EqualTo(new Dictionary<int, string> { [1] = "models/character/0000000001.glb" }));
        }

        [Test]
        public void A_held_item_emits_its_equip_slots_and_a_model_per_player_rig_from_the_item_models()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "items");

            var sword = EmittedItems().Single(entry => entry.Id == 1);

            Assert.That(sword.EquipSlots, Is.EqualTo(new[] { 9, 6 }), "the slots name the dummies the item attaches to");
            Assert.That(sword.ModelPaths, Is.EqualTo(new Dictionary<int, string>
            {
                [1] = "models/item/01010001.glb",
                [2] = "models/item/02010001.glb",
                [3] = "models/item/03010070.glb",
            }), "each player rig holds its own copy of the model");
        }

        [Test]
        public void An_item_emits_its_item_type()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "items");

            var entries = EmittedItems().ToDictionary(entry => entry.Id);

            Assert.That(entries[1].TypeId, Is.EqualTo((int)ItemType.Sword), "the held item type selects the stance");
            Assert.That(entries[464].TypeId, Is.EqualTo((int)ItemType.Armor));
        }

        [Test]
        public void An_apparel_item_emits_its_apparel_slot()
        {
            var robe = new ItemInfoRecord
            {
                Id = 5341, Name = "Robe of the Chilling Heart", Type = ItemType.Armor, EquipSlots = [21],
                Modules = ["0", "0000920002", "0001920002", "0", "0"],
            };

            Run(Converter([robe], rows: Row(42, "Stone01.lgo")), "items");

            var entry = EmittedItems().Single();

            Assert.That(entry.EquipSlots, Is.EqualTo(new[] { 21 }), "slot 21 shows over the body part at slot 2");
            Assert.That(entry.ModelPaths[1], Is.EqualTo("models/character/0000920002.glb"));
        }

        [Test]
        public void Every_item_emits_its_name_and_its_icon_path()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "items");

            var entries = EmittedItems().ToDictionary(entry => entry.Id);

            Assert.That(entries[464].Name, Is.EqualTo("Novice Tunic"));
            Assert.That(entries[464].IconPath, Is.EqualTo("textures/icons/e0020.png"));
            Assert.That(entries[1].Name, Is.EqualTo("Short Sword"));
            Assert.That(entries[1].IconPath, Is.EqualTo("textures/icons/w0001.png"), "every segment is lowercase");
        }

        [Test]
        public void An_item_with_no_icon_emits_no_icon_path()
        {
            var blank = new ItemInfoRecord
            {
                Id = 4100, Name = "Blank", Icon = string.Empty, Type = ItemType.General,
                Modules = ["0", "0", "0", "0", "0"],
            };

            Run(Converter([blank, ItemRows[1]], rows: Row(42, "Stone01.lgo")), "items");

            var entries = EmittedItems().ToDictionary(entry => entry.Id);

            Assert.That(entries[4100].IconPath, Is.Null);
            Assert.That(entries[2000].IconPath, Is.Null, "icon 0 names no icon");
        }

        [Test]
        public void An_item_that_is_neither_worn_nor_held_in_a_hand_emits_no_model_paths()
        {
            var fairy = new ItemInfoRecord
            {
                Id = 231, Name = "Fairy of Luck", Icon = "n1651", Type = ItemType.Pet, EquipSlots = [16],
                Modules = ["10130005", "0", "0", "0", "0"],
            };
            var arrow = new ItemInfoRecord
            {
                Id = 4300, Name = "Arrow", Icon = "n0010", Type = ItemType.Arrow, EquipSlots = [-1],
                Modules = ["10120001", "01120001", "0", "0", "0"],
            };

            Run(Converter([fairy, arrow, ItemRows[0]], rows: Row(42, "Stone01.lgo")), "items");

            var entries = EmittedItems().ToDictionary(entry => entry.Id);

            Assert.That(entries.Keys, Is.EquivalentTo(new[] { 231, 4300, 464 }), "every item is in the table");
            Assert.That(entries[231].Name, Is.EqualTo("Fairy of Luck"));
            Assert.That(entries[231].IconPath, Is.EqualTo("textures/icons/n1651.png"));
            Assert.That(entries[231].EquipSlots, Is.EqualTo(new[] { 16 }));
            Assert.That(entries[231].ModelPaths, Is.Empty);
            Assert.That(entries[4300].ModelPaths, Is.Empty);
        }

        [Test]
        public void An_item_with_no_model_for_any_body_type_emits_no_model_paths()
        {
            var bare = new ItemInfoRecord
            {
                Id = 9427, Name = "Bare Hair", Type = ItemType.Hair, EquipSlots = [0],
                Modules = ["0", "0", "0", "0", "0"],
            };

            Run(Converter([bare, ItemRows[0]], rows: Row(42, "Stone01.lgo")), "items");

            var entries = EmittedItems().ToDictionary(entry => entry.Id);

            Assert.That(entries[9427].Name, Is.EqualTo("Bare Hair"));
            Assert.That(entries[9427].ModelPaths, Is.Empty);
        }

        [Test]
        public void A_worn_item_with_models_and_no_body_slot_is_reported_and_emits_no_model_paths()
        {
            var odd = new ItemInfoRecord
            {
                Id = 9428, Name = "Odd Hair", Type = ItemType.Hair, EquipSlots = [-1],
                Modules = ["0", "0", "0", "0000255080", "0"],
            };

            Run(Converter([odd, ItemRows[0]], rows: Row(42, "Stone01.lgo")), "items");

            var entries = EmittedItems().ToDictionary(entry => entry.Id);

            Assert.That(entries[9428].ModelPaths, Is.Empty);
            Assert.That(_log.Warnings, Has.Some.Contains("item 9428"));
        }

        private ItemEntry EmittedItem(ItemInfoRecord item)
        {
            Run(Converter([item], rows: Row(42, "Stone01.lgo")), "items");

            return EmittedItems().Single();
        }

        private static Dictionary<CharacterStat, (float Percent, int Min, int Max)> Bonuses(ItemEntry entry)
        {
            return entry.Stats.ToDictionary(pair => pair.Key,
                pair => (pair.Value.Percent, pair.Value.Min, pair.Value.Max));
        }

        private static (int Value, int MaxValue) Bounds(ItemRange range)
        {
            return (range.Value, range.MaxValue);
        }

        private JArray EmittedJson(string fileName)
        {
            return JArray.Parse(File.ReadAllText(Path.Combine(_client.OutputRoot, "tables", fileName)));
        }

        [Test]
        public void An_item_writes_the_fields_of_the_format()
        {
            var sword = new ItemInfoRecord
            {
                Id = 1, Name = "Short Sword", Icon = "w0001", Type = ItemType.Sword,
                Modules = ["0", "0", "0", "0", "0"], ForgeLevel = 3, ForgeSteady = 7, Tradeable = true, PileMax = 1,
                Price = 1015, NeedLevel = 10, Body = [1, 2, 3, -2], Jobs = [1, 8, -2], EquipSlots = [9, 6, -2],
                NeedSlots = [-1, -2], AttackSpeedCoef = 50, MaxHpValue = [3, 4], Energy = [0, 1000],
                Endure = [9000, 10000], Holes = 3, AttrEffect = "ItemUse_Sword", Description = "Sword", Cooldown = 1f,
            };

            Run(Converter([sword], rows: Row(42, "Stone01.lgo")), "items");

            Assert.That(EmittedJson("items.json")[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":1,\"name\":\"Short Sword\",\"iconPath\":\"textures/icons/w0001.png\",\"typeId\":1,"
                + "\"equipSlots\":[9,6],\"modelPaths\":{},\"tradeable\":true,\"pickable\":false,\"discardable\":false,"
                + "\"deletable\":false,\"maxStackSize\":1,\"price\":1015,\"requiredLevel\":10,\"allowedJobIds\":[1,8],"
                + "\"allowedCharacterIds\":[1,2,3],\"occupiedSlots\":[],"
                + "\"stats\":{\"attackSpeed\":{\"percent\":5.0,\"min\":0,\"max\":0},"
                + "\"hp\":{\"percent\":0.0,\"min\":3,\"max\":4}},"
                + "\"durability\":{\"value\":180,\"maxValue\":200},\"energy\":{\"value\":0,\"maxValue\":1000},"
                + "\"maxSockets\":3,\"forge\":{\"maxLevel\":3,\"safeLevel\":7},\"useScript\":\"ItemUse_Sword\","
                + "\"description\":\"Sword\",\"cooldown\":1.0}"),
                "the -2 padding is left out of every list, durability is in points and the bonus in percent");
        }

        [Test]
        public void An_item_any_job_can_use_emits_no_allowed_jobs()
        {
            var ring = new ItemInfoRecord
            {
                Id = 281, Name = "Final Perseverance", Type = ItemType.Ring, Modules = ["0", "0", "0", "0", "0"],
                Jobs = [-1, -2, -2], EquipSlots = [7, 8],
            };

            Assert.That(EmittedItem(ring).AllowedJobIds, Is.Empty);
        }

        [Test]
        public void A_weapon_emits_its_economy_its_requirements_its_stats_its_wear_and_its_sockets()
        {
            var sword = new ItemInfoRecord
            {
                Id = 1, Name = "Short Sword", Icon = "w0001", Type = ItemType.Sword,
                Modules = ["0", "01010001", "02010001", "03010070", "0"],
                ForgeLevel = 0, ForgeSteady = 7, Tradeable = true, Pickable = true, Discardable = true,
                Deletable = true, PileMax = 1, Price = 1015, NeedLevel = 10, Jobs = [1, 8, 9, 10],
                EquipSlots = [9, 6], NeedSlots = [-1], AttackSpeedCoef = 50,
                StrengthValue = [0, 10], AgilityValue = [0, 10], AccuracyValue = [0, 10],
                ConstitutionValue = [0, 10], SpiritValue = [0, 10], LuckValue = [0, 0],
                MinAttackValue = [30, 58], MaxAttackValue = [38, 70], PhysicalResist = [0, 0],
                Energy = [0, 1000], Endure = [10000, 10000], Holes = 3, AttrEffect = "0",
                Description = "Sword that is slightly shorter", Cooldown = 1f,
            };

            var entry = EmittedItem(sword);

            Assert.That(entry.Tradeable, Is.True);
            Assert.That(entry.Pickable, Is.True);
            Assert.That(entry.Discardable, Is.True);
            Assert.That(entry.Deletable, Is.True);
            Assert.That(entry.MaxStackSize, Is.EqualTo(1));
            Assert.That(entry.Price, Is.EqualTo(1015));
            Assert.That(entry.RequiredLevel, Is.EqualTo(10));
            Assert.That(entry.AllowedJobIds, Is.EqualTo(new[] { 1, 8, 9, 10 }));
            Assert.That(entry.EquipSlots, Is.EqualTo(new[] { 9, 6 }));
            Assert.That(entry.OccupiedSlots, Is.Empty, "slot -1 occupies no slot");
            Assert.That(Bonuses(entry), Is.EquivalentTo(new Dictionary<CharacterStat, (float, int, int)>
            {
                [CharacterStat.Strength] = (0, 0, 10),
                [CharacterStat.Agility] = (0, 0, 10),
                [CharacterStat.Accuracy] = (0, 0, 10),
                [CharacterStat.Constitution] = (0, 0, 10),
                [CharacterStat.Spirit] = (0, 0, 10),
                [CharacterStat.AttackSpeed] = (5f, 0, 0),
                [CharacterStat.MinAttack] = (0, 30, 58),
                [CharacterStat.MaxAttack] = (0, 38, 70),
            }), "a stat the item does not raise emits no bonus");
            Assert.That(Bounds(entry.Durability), Is.EqualTo((200, 200)), "the legacy durability is in 1/50 of a point");
            Assert.That(Bounds(entry.Energy), Is.EqualTo((0, 1000)));
            Assert.That(entry.MaxSockets, Is.EqualTo(3));
            Assert.That(entry.Forge.MaxLevel, Is.EqualTo(0));
            Assert.That(entry.Forge.SafeLevel, Is.EqualTo(7));
            Assert.That(entry.UseScript, Is.Null, "script effect 0 names no script");
            Assert.That(entry.Description, Is.EqualTo("Sword that is slightly shorter"));
            Assert.That(entry.Cooldown, Is.EqualTo(1f));
        }

        [Test]
        public void An_armor_emits_its_defense_and_its_physical_resist()
        {
            var tattoo = new ItemInfoRecord
            {
                Id = 228, Name = "Raging Bull Tattoo", Icon = "h0123", Type = ItemType.Armor,
                Modules = ["0", "0", "0", "0", "0"],
                Tradeable = false, Pickable = true, Discardable = true, Deletable = true, PileMax = 1,
                Price = 31450, NeedLevel = 55, Jobs = [8], EquipSlots = [2], NeedSlots = [-1],
                StrengthValue = [0, 14], AgilityValue = [0, 14], AccuracyValue = [0, 14],
                ConstitutionValue = [0, 14], SpiritValue = [0, 14], DefenseValue = [28, 38],
                PhysicalResist = [22, 24], Energy = [0, 1000], Endure = [10000, 10000], Holes = 3,
                AttrEffect = "0", Description = string.Empty, Cooldown = 1f,
            };

            var entry = EmittedItem(tattoo);

            Assert.That(entry.Tradeable, Is.False);
            Assert.That(entry.Price, Is.EqualTo(31450));
            Assert.That(entry.RequiredLevel, Is.EqualTo(55));
            Assert.That(entry.AllowedJobIds, Is.EqualTo(new[] { 8 }));
            Assert.That(entry.EquipSlots, Is.EqualTo(new[] { 2 }));
            Assert.That(Bonuses(entry), Is.EquivalentTo(new Dictionary<CharacterStat, (float, int, int)>
            {
                [CharacterStat.Strength] = (0, 0, 14),
                [CharacterStat.Agility] = (0, 0, 14),
                [CharacterStat.Accuracy] = (0, 0, 14),
                [CharacterStat.Constitution] = (0, 0, 14),
                [CharacterStat.Spirit] = (0, 0, 14),
                [CharacterStat.Defense] = (0, 28, 38),
                [CharacterStat.PhysicalResist] = (0, 22, 24),
            }));
            Assert.That(entry.MaxSockets, Is.EqualTo(3));
            Assert.That(entry.Description, Is.Empty);
        }

        [Test]
        public void An_accessory_emits_both_ring_slots_and_its_fixed_stats()
        {
            var ring = new ItemInfoRecord
            {
                Id = 281, Name = "Final Perseverance", Icon = "r0015", Type = ItemType.Ring,
                Modules = ["0", "0", "0", "0", "0"],
                Pickable = true, Discardable = true, Deletable = true, PileMax = 1, Price = 15216,
                NeedLevel = 20, Jobs = [-1], EquipSlots = [7, 8], NeedSlots = [-1],
                StrengthValue = [2, 2], ConstitutionValue = [1, 1], Energy = [0, 1000],
                Endure = [10000, 10000], AttrEffect = "0", Description = string.Empty, Cooldown = 1f,
            };

            var entry = EmittedItem(ring);

            Assert.That(entry.RequiredLevel, Is.EqualTo(20));
            Assert.That(entry.AllowedJobIds, Is.Empty, "job -1 lets every job equip the item");
            Assert.That(entry.EquipSlots, Is.EqualTo(new[] { 7, 8 }));
            Assert.That(Bonuses(entry), Is.EquivalentTo(new Dictionary<CharacterStat, (float, int, int)>
            {
                [CharacterStat.Strength] = (0, 2, 2),
                [CharacterStat.Constitution] = (0, 1, 1),
            }));
            Assert.That(entry.MaxSockets, Is.Zero);
        }

        [Test]
        public void A_consumable_emits_its_stack_size_its_use_script_and_its_cooldown()
        {
            var crab = new ItemInfoRecord
            {
                Id = 48, Name = "Hairy Crab", Icon = "n1897", Type = ItemType.Medicine,
                Modules = ["0", "0", "0", "0", "0"],
                Tradeable = false, Pickable = false, Discardable = false, Deletable = true, PileMax = 99,
                Price = 99, Jobs = [-1], EquipSlots = [-1], NeedSlots = [-1], Energy = [0], Endure = [0, 0],
                AttrEffect = "AmplifierItem",
                Description = "Delicious Hairy Crab. Your EXP will increase to 5 times within 2 minutes.",
                Cooldown = 1f,
            };

            var entry = EmittedItem(crab);

            Assert.That(entry.Pickable, Is.False);
            Assert.That(entry.Discardable, Is.False);
            Assert.That(entry.Deletable, Is.True);
            Assert.That(entry.MaxStackSize, Is.EqualTo(99));
            Assert.That(entry.Price, Is.EqualTo(99));
            Assert.That(entry.Stats, Is.Empty);
            Assert.That(Bounds(entry.Energy), Is.EqualTo((0, 0)), "a missing maximum is zero");
            Assert.That(entry.UseScript, Is.EqualTo("AmplifierItem"));
            Assert.That(entry.Description, Does.StartWith("Delicious Hairy Crab."));
            Assert.That(entry.Cooldown, Is.EqualTo(1f));
        }

        [Test]
        public void A_material_emits_its_price_and_its_description()
        {
            var rope = new ItemInfoRecord
            {
                Id = 57, Name = "Rope for Crab", Icon = "n1898", Type = ItemType.General,
                Modules = ["0", "0", "0", "0", "0"],
                Deletable = true, PileMax = 1, Price = 99, Jobs = [-1], EquipSlots = [-1], NeedSlots = [-1],
                AttrEffect = "0", Description = "The slope is used to strap up crabs by the Crab Farmer.",
                Cooldown = 1f,
            };

            var entry = EmittedItem(rope);

            Assert.That(entry.Tradeable, Is.False);
            Assert.That(entry.MaxStackSize, Is.EqualTo(1));
            Assert.That(entry.Price, Is.EqualTo(99));
            Assert.That(entry.Stats, Is.Empty);
            Assert.That(Bounds(entry.Durability), Is.EqualTo((0, 0)), "a missing range is zero");
            Assert.That(entry.Description, Is.EqualTo("The slope is used to strap up crabs by the Crab Farmer."));
        }

        [Test]
        public void A_quest_item_emits_that_it_can_be_picked_up_and_can_not_be_traded_or_thrown()
        {
            var pouch = new ItemInfoRecord
            {
                Id = 949, Name = "Herbal Pouch", Icon = "n0278", Type = ItemType.QuestItem,
                Modules = ["0", "0", "0", "0", "0"],
                Tradeable = false, Pickable = true, Discardable = false, Deletable = true, PileMax = 99,
                Price = 0, Jobs = [-1], EquipSlots = [-1], NeedSlots = [-1], AttrEffect = "0",
                Description = "Herbal Pouch", Cooldown = 1f,
            };

            var entry = EmittedItem(pouch);

            Assert.That(entry.Tradeable, Is.False);
            Assert.That(entry.Pickable, Is.True);
            Assert.That(entry.Discardable, Is.False);
            Assert.That(entry.Deletable, Is.True);
            Assert.That(entry.MaxStackSize, Is.EqualTo(99));
            Assert.That(entry.Price, Is.Zero);
            Assert.That(entry.Description, Is.EqualTo("Herbal Pouch"));
        }

        [Test]
        public void A_pet_item_emits_the_script_that_feeds_the_pet()
        {
            var fruit = new ItemInfoRecord
            {
                Id = 222, Name = "Snow Dragon Fruit", Icon = "n1346", Type = ItemType.PetSock,
                Modules = ["0", "0", "0", "0", "0"],
                Tradeable = true, Pickable = true, Discardable = true, Deletable = true, PileMax = 99,
                Price = 360, Jobs = [-1], EquipSlots = [-1], NeedSlots = [-1], AttrEffect = "FairyFruit",
                Description = "Snow Dragon Fruit can increases the Strength of pet", Cooldown = 1f,
            };

            var entry = EmittedItem(fruit);

            Assert.That(entry.Tradeable, Is.True);
            Assert.That(entry.MaxStackSize, Is.EqualTo(99));
            Assert.That(entry.Price, Is.EqualTo(360));
            Assert.That(entry.UseScript, Is.EqualTo("FairyFruit"));
            Assert.That(entry.Description, Is.EqualTo("Snow Dragon Fruit can increases the Strength of pet"));
        }

        [Test]
        public void An_item_emits_its_gathering_speed_bonus()
        {
            var pickaxe = new ItemInfoRecord
            {
                Id = 9500, Name = "Gathering Pickaxe", Type = ItemType.MetalPickaxe,
                Modules = ["0", "0", "0", "0", "0"], CollectCoef = 10, CollectValue = [2, 4],
            };

            var entry = EmittedItem(pickaxe);

            Assert.That(Bonuses(entry), Is.EquivalentTo(new Dictionary<CharacterStat, (float, int, int)>
            {
                [CharacterStat.GatheringSpeed] = (1f, 2, 4),
            }));
        }

        [TestCase(ItemType.Boat)]
        [TestCase(ItemType.Hull)]
        [TestCase(ItemType.Embolon)]
        [TestCase(ItemType.Mobility)]
        [TestCase(ItemType.Artillery)]
        [TestCase(ItemType.Airscrew)]
        [TestCase(ItemType.BoatSign)]
        public void A_boat_part_emits_its_identity_and_nothing_more(ItemType type)
        {
            var deed = new ItemInfoRecord
            {
                Id = 3988, Name = "Vessel Deed", Icon = "n0185", Type = type,
                Modules = ["0", "0", "0", "0", "0"],
                Pickable = true, Discardable = true, Deletable = true, PileMax = 1, Jobs = [-1],
                EquipSlots = [-1], NeedSlots = [-1], MinAttackValue = [10, 20], MaxAttackValue = [20, 30],
                AttrEffect = "0", Description = "Right click to view attributes of ship", Cooldown = 1f,
            };

            var entry = EmittedItem(deed);

            Assert.That(entry.Id, Is.EqualTo(3988));
            Assert.That(entry.Name, Is.EqualTo("Vessel Deed"));
            Assert.That(entry.IconPath, Is.EqualTo("textures/icons/n0185.png"));
            Assert.That(entry.TypeId, Is.EqualTo((int)type));
            Assert.That(entry.EquipSlots, Is.EqualTo(new[] { -1 }));
            Assert.That(entry.Pickable, Is.False);
            Assert.That(entry.MaxStackSize, Is.Zero);
            Assert.That(entry.AllowedJobIds, Is.Empty);
            Assert.That(entry.OccupiedSlots, Is.Empty);
            Assert.That(entry.Stats, Is.Empty);
            Assert.That(Bounds(entry.Durability), Is.EqualTo((0, 0)));
            Assert.That(entry.Description, Is.Null);
            Assert.That(entry.Cooldown, Is.Zero);
        }

        [Test]
        public void Every_action_set_emits_one_rig_keyed_by_its_id()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var entries = EmittedRigs().ToDictionary(entry => entry.Id);

            Assert.That(entries.Keys, Is.EqualTo(new[] { 1, 2, 3, 4, 9, 401 }),
                "one rig per action set, shared by every row that plays it");
            Assert.That(entries[4].SkeletonPath, Is.EqualTo("rigs/0003.glb"), "a player rig has the skeleton of its model");
            Assert.That(entries[9].SkeletonPath, Is.Null, "a monster has no skeleton file of its own");
            Assert.That(entries[401].SkeletonPath, Is.Null);
        }

        [Test]
        public void Monsters_on_different_models_that_play_one_action_set_share_one_rig()
        {
            var other = new CharacterInfoRecord
            {
                Id = 7, Name = "Other Weird Monster", ModalType = CharacterModalType.Other, Model = 56, ActionId = 9,
            };
            var tables = new ClientTables(new Top.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[1], other]),
                null, null, ReadActions(ActionRows));
            Run(new TableConverter(_client.Settings(), tables), "rigs");

            Assert.That(EmittedRigs().Select(entry => entry.Id), Is.EqualTo(new[] { 9 }));
            var characters = EmittedCharacters();

            Assert.That(characters.Select(entry => entry.Body.RigId), Is.EqualTo(new[] { 9, 9 }));
            Assert.That(characters.Select(entry => ((Characters.Bodies.CreatureBody)entry.Body).ModelPath),
                Is.EqualTo(new[] { "models/character/0055.glb", "models/character/0056.glb" }));
        }

        [Test]
        public void A_row_on_a_model_cut_with_another_action_set_takes_that_rig_and_is_reported()
        {
            var other = new CharacterInfoRecord
            {
                Id = 7, Name = "Weird Monster Boss", ModalType = CharacterModalType.Other, Model = 55, ActionId = 4,
            };
            var tables = new ClientTables(new Top.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[1], other]),
                null, null, ReadActions(ActionRows));
            Run(new TableConverter(_client.Settings(), tables), "characters");

            Assert.That(EmittedCharacters().Select(entry => entry.Body.RigId), Is.EqualTo(new[] { 9, 9 }),
                "the model glb is cut with the action set of its first row");
            Assert.That(EmittedRigs().Select(entry => entry.Id), Is.EqualTo(new[] { 9 }));
            Assert.That(_log.Warnings, Is.EqualTo(new[]
            {
                "characterinfo 7 'Weird Monster Boss' plays action set 4, but model 55 is cut with action set 9, " +
                "so it takes rig 9",
            }));
        }

        [Test]
        public void A_clip_emits_no_file_when_the_body_glb_plays_it_and_no_animation_when_it_is_the_clip_name()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var json = File.ReadAllText(Path.Combine(_client.OutputRoot, "tables", "rigs.json"));
            var rigs = EmittedRigs().ToDictionary(entry => entry.Id);

            Assert.That(json, Does.Not.Contain("\"animation\""));
            Assert.That(json, Does.Contain("\"filePath\": \"animations/0003/01_waiting.glb\""));
            Assert.That(json.Split("\"filePath\"").Length - 1, Is.EqualTo(rigs[4].Clips.Length),
                "only the player rig names clip files");
            Assert.That(rigs[9].Clips.Select(clip => clip.Name), Is.EqualTo(new[] { "01_waiting", "02_show" }));
        }

        [Test]
        public void The_shipped_main_character_action_sets_decode_onto_the_stance_grid()
        {
            ClientTables tables;

            using (var characters = File.OpenRead(Fixtures.Path("tables/characterinfo.txt")))
            using (var actions = File.OpenRead(Fixtures.Path("tables/CharacterAction.tx")))
            {
                tables = new ClientTables(Top.Legacy.Tables.TableFile.Read<CharacterInfoRecord>(characters),
                    null, null, CharacterActionTable.Read(actions));
            }

            Run(new TableConverter(_client.Settings(), tables), "rigs");

            var rigs = EmittedRigs().ToDictionary(entry => entry.Id);
            var lance = rigs[1];

            Assert.That(lance.Actions, Has.Length.EqualTo(89), "245 poses of 38 actions");
            Assert.That(lance.Actions.Count(action => action.Stance == null), Is.EqualTo(35),
                "one for each action with a fists pose");
            Assert.That(lance.Actions.Where(action => action.Id == 4).Select(action => (action.Stance, action.Clip)),
                Is.EqualTo(new[]
                {
                    ((Stance?)null, "04_waiting2"),
                    (Stance.TwoHandSword, "04_waiting2_two_hand_sword"),
                    (Stance.DualSwords, "04_waiting2_dual_swords"),
                    (Stance.Firegun, "04_waiting2_firegun"),
                    (Stance.Bow, "04_waiting2_bow"),
                }), "guard waiting is the same in fists, sword and dagger");
            Assert.That(rigs[2].Actions.Where(action => action.Stance >= Stance.Firegun), Is.Empty,
                "rig 2 has four stances");
            Assert.That(rigs[3].Actions.Where(action => action.Id == 28).Select(action => action.Stance),
                Is.EqualTo(new Stance?[] { null, Stance.Firegun, Stance.Bow, Stance.Dagger }),
                "mining keeps its range in every stance, but only these three carry its key frame");
            Assert.That(lance.Actions.Single(action => action.Id == 5).Events.Select(e => (e.Name, e.Time)),
                Is.EqualTo(new[] { ("footstep", 0f), ("footstep", 0.267f) }), "a run cycle takes two steps");

            foreach (var rig in rigs.Values)
            {
                Assert.That(rig.Actions.Select(action => action.Clip).Distinct(),
                    Is.SubsetOf(rig.Clips.Select(clip => clip.Name)), $"rig {rig.Id} declares every clip its actions play");
            }
        }

        [Test]
        public void The_shipped_main_character_poses_that_play_one_frame_range_share_one_clip()
        {
            ClientTables tables;

            using (var characters = File.OpenRead(Fixtures.Path("tables/characterinfo.txt")))
            using (var actions = File.OpenRead(Fixtures.Path("tables/CharacterAction.tx")))
            {
                tables = new ClientTables(Top.Legacy.Tables.TableFile.Read<CharacterInfoRecord>(characters),
                    null, null, CharacterActionTable.Read(actions));
            }

            Run(new TableConverter(_client.Settings(), tables), "rigs");

            var mainCharacterRigs = EmittedRigs().Where(entry => entry.SkeletonPath != null).ToDictionary(entry => entry.Id);
            var lance = mainCharacterRigs[1];

            Assert.That(mainCharacterRigs.Keys, Is.EqualTo(new[] { 1, 2, 3, 4 }), "the rig id is the action set id");
            Assert.That(mainCharacterRigs.Values.Sum(rig => rig.Clips.Length), Is.EqualTo(236), "725 poses in 236 frame ranges");
            Assert.That(lance.Actions.Where(action => action.Id is 7 or 10 && action.Stance is Stance.Sword or Stance.Dagger)
                    .Select(action => (action.Id, action.Stance, action.Clip)),
                Is.EqualTo(new[]
                {
                    (7, (Stance?)Stance.Sword, "07_attack_sword"),
                    (7, (Stance?)Stance.Dagger, "07_attack_sword"),
                    (10, (Stance?)Stance.Sword, "07_attack_sword"),
                    (10, (Stance?)Stance.Dagger, "07_attack_sword"),
                }), "the clip is named after the lowest action and, in it, the first stance that plays it");
            Assert.That(lance.Actions.Where(action => action.Id is 15 or 40 && action.Stance == Stance.DualSwords)
                    .Select(action => action.Clip),
                Is.EqualTo(new[] { "15_skill5_dual_swords", "15_skill5_dual_swords" }),
                "an action with no fists pose names its clips after its stance");
        }

        [Test]
        public void A_main_character_pose_outside_the_stance_grid_is_reported_and_left_out()
        {
            var tables = new ClientTables(new Top.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[0]]),
                null, null, ReadActions("4\n\\t1\\t10\\t20\n\\t379\\t30\\t40\n"));

            Run(new TableConverter(_client.Settings(), tables), "rigs");

            var rig = EmittedRigs().Single();

            Assert.That(rig.Actions.Select(action => action.Clip), Is.EqualTo(new[] { "01_waiting" }),
                "seven stance columns of 54 actions end at pose 378");
            Assert.That(_log.Warnings, Has.Some.Contains("pose 379"));
        }

        [Test]
        public void Main_character_frame_ranges_a_frame_apart_are_reported_and_stay_two_clips()
        {
            var tables = new ClientTables(new Top.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[0]]),
                null, null, ReadActions("4\n\\t1\\t10\\t20\n\\t2\\t11\\t21\n\\t3\\t13\\t21\n"));

            Run(new TableConverter(_client.Settings(), tables), "rigs");

            var rig = EmittedRigs().Single();

            Assert.That(rig.Clips.Select(clip => clip.Name), Is.EqualTo(new[] { "01_waiting", "02_show", "03_sleep" }));
            Assert.That(_log.Warnings.Where(warning => warning.Contains("frame apart")), Is.EqualTo(new[]
            {
                "rig 0003: clips 01_waiting (10-20) and 02_show (11-21) are a frame apart, they stay two clips",
            }), "a range two frames off at one end is no near duplicate");
        }

        [Test]
        public void A_rig_table_without_the_action_table_fails()
        {
            var tables = new ClientTables(new Top.Legacy.Tables.Table<CharacterInfoRecord>([..CharacterRows]),
                null, null, null);

            var result = Run(new TableConverter(_client.Settings(), tables), "rigs");

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Failed));
            Assert.That(File.Exists(Path.Combine(_client.OutputRoot, "tables", "rigs.json")), Is.False);
            Assert.That(_log.Errors, Has.Some.Contains("rigs"));
        }

        [Test]
        public void A_monster_plays_the_clips_baked_into_its_own_model()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var monster = EmittedRigs().Single(entry => entry.Id == 9);

            Assert.That(monster.Clips.Select(clip => (clip.Name, clip.FilePath, clip.Animation)), Is.EqualTo(new[]
            {
                ("01_waiting", (string)null, (string)null),
                ("02_show", null, null),
            }), "a clip with no file plays from the model, and a clip with no animation plays the one of its name");
            Assert.That(monster.Actions.Select(action => (action.Id, action.Stance, action.Clip)), Is.EqualTo(new[]
            {
                (1, (Stance?)null, "01_waiting"),
                (2, (Stance?)null, "02_show"),
            }), "a monster has no stance grid");
        }

        [Test]
        public void A_main_character_action_the_same_in_every_stance_emits_one_stance_less_row()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var rig = EmittedRigs().Single(entry => entry.Id == 4);

            Assert.That(rig.Actions.Where(action => action.Id == 1).Select(action => (action.Stance, action.Clip)),
                Is.EqualTo(new[] { ((Stance?)null, "01_waiting") }));

            var waiting = rig.Clips.Single(clip => clip.Name == "01_waiting");

            Assert.That(waiting.FilePath, Is.EqualTo("animations/0003/01_waiting.glb"), "a clip lives in a file of its own");
            Assert.That(waiting.Animation, Is.Null, "the animation in the file has the clip name");
        }

        [Test]
        public void A_main_character_action_that_differs_by_stance_emits_a_row_only_for_each_stance_that_differs()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var rig = EmittedRigs().Single(entry => entry.Id == 4);

            Assert.That(rig.Actions.Where(action => action.Id == 4).Select(action => (action.Stance, action.Clip)),
                Is.EqualTo(new[]
                {
                    ((Stance?)null, "04_waiting2"),
                    (Stance.TwoHandSword, "04_waiting2_two_hand_sword"),
                }), "the sword range is the fists range, so the sword plays the stance-less row");

            var twoHandSword = rig.Clips.Single(clip => clip.Name == "04_waiting2_two_hand_sword");

            Assert.That(twoHandSword.FilePath, Is.EqualTo("animations/0003/04_waiting2_two_hand_sword.glb"));
            Assert.That(twoHandSword.Animation, Is.Null);
        }

        [Test]
        public void A_main_character_stance_with_the_fists_range_but_other_key_frames_emits_a_row_that_plays_the_fists_clip()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var rig = EmittedRigs().Single(entry => entry.Id == 4);

            Assert.That(rig.Actions.Where(action => action.Id == 5).Select(action => (action.Stance, action.Clip)),
                Is.EqualTo(new[]
                {
                    ((Stance?)null, "05_run"),
                    (Stance.Sword, "05_run"),
                }), "the events of an action follow its key frames, and its clip its frame range alone");
            Assert.That(rig.Clips.Select(clip => clip.Name), Has.No.Member("05_run_sword"));
        }

        [Test]
        public void A_main_character_action_emits_its_key_frames_as_named_events_in_seconds_from_clip_start()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var rig = EmittedRigs().Single(entry => entry.Id == 4);

            Assert.That(rig.Actions.Where(action => action.Id == 5)
                    .Select(action => (action.Stance, action.Events.Single().Name, action.Events.Single().Time)),
                Is.EqualTo(new[]
                {
                    ((Stance?)null, "footstep", 0.067f),
                    (Stance.Sword, "footstep", 0.167f),
                }), "key frames 92 and 95 of the range 90-99, at 30 frames a second");
            Assert.That(rig.Actions.Single(action => action.Id == 1).Events, Is.Null, "a pose with no key frame has no events");
        }

        [Test]
        public void A_rig_writes_the_fields_of_the_format_and_a_stance_in_camel_case()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var rig = (JObject)EmittedJson("rigs.json").Single(entry => (int)entry["id"] == 4);

            Assert.That(rig.Properties().Select(property => property.Name),
                Is.EqualTo(new[] { "id", "skeletonPath", "clips", "actions" }));
            Assert.That(rig["clips"][0].ToString(Formatting.None),
                Is.EqualTo("{\"name\":\"01_waiting\",\"filePath\":\"animations/0003/01_waiting.glb\"}"));
            Assert.That(rig["actions"].Single(action => action["stance"] != null && (int)action["id"] == 4)
                    .ToString(Formatting.None),
                Is.EqualTo("{\"id\":4,\"stance\":\"twoHandSword\",\"clip\":\"04_waiting2_two_hand_sword\"}"),
                "the clip keeps its snake case name");
        }

        [Test]
        public void A_monster_action_emits_its_key_frames_as_events_and_one_the_names_do_not_cover_as_a_mark()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var monster = EmittedRigs().Single(entry => entry.Id == 9);

            Assert.That(monster.Actions.Select(action => action.Events.Select(e => (e.Name, e.Time))), Is.EqualTo(new[]
            {
                new[] { ("breath", 0f), ("breath", 0.3f) },
                new[] { ("mark", 0.133f) },
            }), "waiting breathes, and show is not in the name table");
        }

        [Test]
        public void An_event_is_named_after_the_logical_action_that_carries_it()
        {
            int[] actions = [1, 2, 4, 5, 6, 7, 11, 15, 16, 17, 28, 29, 38, 40, 41, 42];
            var rows = string.Concat(actions.Select(action => $"\\t{action}\\t{action * 10}\\t{action * 10 + 5}\\t{action * 10}\n"));
            var tables = new ClientTables(new Top.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[1]]),
                null, null, ReadActions($"9\n{rows}"));

            Run(new TableConverter(_client.Settings(), tables), "rigs");

            Assert.That(EmittedRigs().Single().Actions.Select(action => (action.Id, action.Events.Single().Name)),
                Is.EqualTo(new[]
                {
                    (1, "breath"), (2, "mark"), (4, "breath"), (5, "footstep"), (6, "footstep"), (7, "hit"), (11, "hit"),
                    (15, "hit"), (16, "mark"), (17, "death"), (28, "mine"), (29, "gather"), (38, "beat"), (40, "hit"),
                    (41, "hit"), (42, "mark"),
                }));
        }

        [Test]
        public void A_key_frame_outside_its_pose_is_reported_and_left_out()
        {
            var tables = new ClientTables(new Top.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[0]]),
                null, null, ReadActions("4\n\\t7\\t10\\t20\\t9\\t20\\t21\n"));

            var result = Run(new TableConverter(_client.Settings(), tables), "rigs");

            Assert.That(result.Outcome, Is.EqualTo(ConversionOutcome.Converted));
            Assert.That(EmittedRigs().Single().Actions.Single().Events.Select(e => (e.Name, e.Time)),
                Is.EqualTo(new[] { ("hit", 0.333f) }), "the end frame is the last frame of the clip");
            Assert.That(_log.Warnings.Where(warning => warning.Contains("key frame")), Is.EqualTo(new[]
            {
                "rig 0003: pose 7 has key frame 9 outside its range 10-20, it is left out",
                "rig 0003: pose 7 has key frame 21 outside its range 10-20, it is left out",
            }));
        }

        [Test]
        public void A_main_character_action_with_no_fists_pose_emits_only_its_stance_rows()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "rigs");

            var rig = EmittedRigs().Single(entry => entry.Id == 4);

            Assert.That(rig.Actions.Where(action => action.Id == 40).Select(action => (action.Stance, action.Clip)),
                Is.EqualTo(new[] { ((Stance?)Stance.DualSwords, "40_skill6_dual_swords") }));
        }

        [Test]
        public void A_batch_is_every_table_unit()
        {
            var results = Converter(rows: Row(42, "Stone01.lgo")).ConvertAll().ToList();

            Assert.That(results.Select(result => result.Name), Is.EqualTo(new[]
            {
                "scene-objects", "terrains", "maps", "areas", "tips", "characters", "jobs", "items",
                "item-types", "item-prefixes", "gems", "rigs", "ships", "ship-parts",
            }));
            Assert.That(results.Select(result => result.Outcome),
                Is.All.EqualTo(ConversionOutcome.Converted));
            Assert.That(results[0].Artifacts, Is.Empty);
        }

        [Test]
        public void A_wearable_item_emits_the_characters_that_can_wear_it()
        {
            var sword = new ItemInfoRecord
            {
                Id = 1, Name = "Short Sword", Type = ItemType.Sword, Modules = ["0", "0", "0", "0", "0"],
                Body = [1, 2, 3], EquipSlots = [9, 6],
            };

            Assert.That(EmittedItem(sword).AllowedCharacterIds, Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void An_item_any_character_can_wear_emits_no_allowed_characters()
        {
            var ring = new ItemInfoRecord
            {
                Id = 4200, Name = "Final Perseverance", Type = ItemType.Ring, Modules = ["0", "0", "0", "0", "0"],
                Body = [-1], EquipSlots = [7, 8],
            };

            Assert.That(EmittedItem(ring).AllowedCharacterIds, Is.Empty);
        }

        [Test]
        public void A_prefix_row_emits_its_name_and_a_row_named_0_emits_nothing()
        {
            Run(Converter(), "item-prefixes");

            var entries = EmittedTable<ItemPrefixEntry>("item-prefixes.json").ToDictionary(entry => entry.Id);

            Assert.That(entries.Keys, Is.EquivalentTo(new[] { 1, 36 }));
            Assert.That(entries[1].Name, Is.EqualTo("Mammoth"));
            Assert.That(entries[36].Name, Is.EqualTo("Uncommon"));
        }

        [Test]
        public void A_gem_emits_its_name_its_item_its_colour_and_its_bonus_per_level()
        {
            Run(Converter(), "gems");

            var gem = EmittedTable<GemEntry>("gems.json").Single(entry => entry.Id == 1);

            Assert.That(gem.Name, Is.EqualTo("Fiery Gem"));
            Assert.That(gem.ItemId, Is.EqualTo(878));
            Assert.That(gem.Color, Is.EqualTo(new Rgb(0xF6, 0xD2, 0x43)));
            Assert.That(gem.Bonus.Text, Is.EqualTo("Attack +"), "the lead every hint repeats is dropped");
            Assert.That(gem.Bonus.PerLevel, Is.EqualTo(4));
            Assert.That(gem.AllowedItemTypeIds, Is.EqualTo(new[] { 1 }), "the item types the gem can be socketed into");
            Assert.That(gem.MaxLevel, Is.EqualTo(9), "the top gem level of the reference server");
            Assert.That(EmittedJson("gems.json")[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":1,\"name\":\"Fiery Gem\",\"itemId\":878,\"color\":{\"r\":246,\"g\":210,\"b\":67},"
                + "\"bonus\":{\"text\":\"Attack +\",\"perLevel\":4},\"allowedItemTypeIds\":[1],\"maxLevel\":9}"));
        }

        [Test]
        public void A_gem_fits_no_item_type_0()
        {
            Run(Converter(), "gems");

            var gem = EmittedTable<GemEntry>("gems.json").Single(entry => entry.Id == 17);

            Assert.That(gem.AllowedItemTypeIds, Is.EqualTo(new[] { 14 }));
        }

        [Test]
        public void A_gem_bonus_keeps_a_hint_text_that_has_no_gem_bonus_lead()
        {
            Run(Converter(), "gems");

            var gem = EmittedTable<GemEntry>("gems.json").Single(entry => entry.Id == 10);

            Assert.That(gem.Bonus.Text, Is.EqualTo("Added Accuracy"));
            Assert.That(gem.Bonus.PerLevel, Is.EqualTo(5));
        }

        [Test]
        public void A_gem_whose_hint_is_not_a_level_formula_is_reported_and_emits_no_bonus()
        {
            Run(Converter(), "gems");

            var gem = EmittedTable<GemEntry>("gems.json").Single(entry => entry.Id == 40);

            Assert.That(gem.Name, Is.EqualTo("Key of Apollo"));
            Assert.That(gem.Bonus, Is.Null);
            Assert.That(_log.Warnings, Has.Some.Contains("gem 40"));
        }

        [Test]
        public void The_item_type_table_names_the_types_a_bag_holds_and_no_boat_part_type()
        {
            Run(Converter(), "item-types");

            var entries = EmittedTable<ItemTypeEntry>("item-types.json").ToDictionary(entry => entry.Id);

            Assert.That(entries[1].Name, Is.EqualTo("Sword"));
            Assert.That(entries[22].Name, Is.EqualTo("Body armor"));
            Assert.That(entries[42].Name, Is.EqualTo("Quest item"));
            Assert.That(entries[49].Name, Is.EqualTo("Gem"));
            Assert.That(entries[81].Name, Is.EqualTo("Bracelet"));
            Assert.That(entries.Keys, Has.None.AnyOf(43, 51, 52, 53, 54, 55, 56));
        }
    }
}
