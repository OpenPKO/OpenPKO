using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Quests;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Conversion.Pipeline;
using OpenPKO.Conversion.Textures;
using OpenPKO.Legacy.MindPower.Geometry;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Legacy.Tables.Records;
using Characters = OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Conversion.Tests.Pipeline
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
            new AreaRecord { Id = 1, Name = "Argent City", IsCity = true, Music = 2 },
            new AreaRecord { Id = 2, Name = "Andes Forest Haven", Music = -1 },
            new AreaRecord { Id = 3, Name = "", Music = 15 },
            new AreaRecord { Id = 4, Name = "Shaitan City", IsCity = true, Music = 4 },
        ];

        private static readonly MusicInfoRecord[] MusicInfoRows =
        [
            new MusicInfoRecord { Id = 2, Name = "music/02.ogg" },
            new MusicInfoRecord { Id = 4, Name = "music/04.ogg" },
            new MusicInfoRecord { Id = 147, Name = "music/sound/combat/108.wav", IsSound = true },
            new MusicInfoRecord { Id = 148, Name = "music/sound/combat/109.wav", IsSound = true },
        ];

        private static readonly NpcListRecord[] NpcRows =
        [
            new NpcListRecord
            {
                Id = 1, Name = "Argent Teleporter - Jovial", Area = "Argent City", X = 2187, Y = 2776, MapName = "Ascaron"
            },
            new NpcListRecord { Id = 2, Name = "Senna", Area = "Argent City", X = 2213, Y = 2785, MapName = "Ascaron" },
            new NpcListRecord
            {
                Id = 3, Name = "Granny Dong", Area = "Icicle Haven", X = 1310, Y = 507, MapName = "Magical Ocean"
            },
        ];

        private static readonly MonsterInfoRecord[] SpawnAreaRows =
        [
            new MonsterInfoRecord
            {
                Id = 1, Name = "1", StartX = 2150, StartY = 2528, EndX = 2290, EndY = 2676, MonsterIds = [185, 75],
                MapName = "garner"
            },
            new MonsterInfoRecord
            {
                Id = 5, Name = "5", StartX = 2027, StartY = 2528, EndX = 2087, EndY = 2600, MonsterIds = [119, 0, 7],
                MapName = "garner"
            },
        ];

        private static readonly MonsterListRecord[] MonsterListRows =
        [
            new MonsterListRecord { Id = 1, Name = "Mystic Shrub", Level = 1, X = 2092, Y = 2654, MapName = "Ascaron" },
            new MonsterListRecord { Id = 6, Name = "Mini Bee", Level = 5, X = 2077, Y = 2772, MapName = "Ascaron" },
        ];

        private static readonly ObjectEventRecord[] SceneEventRows =
        [
            new ObjectEventRecord
            {
                Id = 1, Name = "Portal", EventType = EventType.Action, ArouseType = EventArouseType.Click,
                ArouseRadius = 200, Effect = 399, Music = 147, BornEffect = 468, Cursor = 9, MainCharacterType = 0
            },
            new ObjectEventRecord
            {
                Id = 3, Name = "Survey", EventType = EventType.Entity, ArouseType = EventArouseType.Click,
                ArouseRadius = 0, Effect = 0, Music = 0, BornEffect = 0, Cursor = 19, MainCharacterType = 0
            },
            new ObjectEventRecord
            {
                Id = 4, Name = "Portal (sea)", EventType = EventType.Action, ArouseType = EventArouseType.Distance,
                ArouseRadius = 350, Effect = 399, Music = 147, BornEffect = 494, Cursor = 10, MainCharacterType = 2
            },
            new ObjectEventRecord
            {
                Id = 5, Name = "Portal (no sound file)", EventType = EventType.Action,
                ArouseType = EventArouseType.Click, ArouseRadius = 200, Music = 148, Cursor = 9,
            },
            new ObjectEventRecord
            {
                Id = 6, Name = "Portal (no sound row)", EventType = EventType.Action,
                ArouseType = EventArouseType.Click, ArouseRadius = 200, Music = 150, Cursor = 9,
            },
            new ObjectEventRecord
            {
                Id = 7, Name = "Portal (no sound)", EventType = EventType.Action, ArouseType = EventArouseType.Click,
                ArouseRadius = 200, Music = -1, Cursor = 9,
            },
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
                Id = 2, Name = "Lance", ModalType = CharacterModalType.MainCharacter,
                ControlType = CharacterControlType.Player, Model = 0, ActionId = 1,
            },
            new CharacterInfoRecord
            {
                Id = 3, Name = "Carsten", ModalType = CharacterModalType.MainCharacter,
                ControlType = CharacterControlType.Player, Model = 1, ActionId = 2,
            },
            new CharacterInfoRecord
            {
                Id = 4, Name = "Phyllis", ModalType = CharacterModalType.MainCharacter,
                ControlType = CharacterControlType.Player, Model = 2, ActionId = 3,
            },
        ];

        /// <summary>
        /// Action set 4 is a main character's, on the stance grid: an action is
        /// its pose in the fists column and 54 more in each column after it.
        /// Action 1 is the same in fists and sword, action 4 is the same in fists
        /// and sword but not in two-hand sword, action 5 keeps its range in sword
        /// but not its key frame, and action 40 exists in dual swords only. Action
        /// set 9 is a monster's, with key frames, set 12 a monster's with one key
        /// frame, and set 401 a ship's.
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

        private static readonly MountInfoRecord[] MountRows =
        [
            new MountInfoRecord
            {
                Id = 1, Name = "Baby Black Dragon Mount", ItemId = 9500, BoneId = 3, Heights = [-10, -10, 20, 20],
                OffsetX = 5, OffsetY = 30, PoseIds = [30, 30, 16, 16],
            },
        ];

        private static readonly MusicInfoRecord[] MusicRows =
        [
            new MusicInfoRecord { Id = 272, Name = "music/sound/monster/72.wav", IsSound = true },
            new MusicInfoRecord { Id = 274, Name = "music/sound/monster/74.wav", IsSound = true },
            new MusicInfoRecord { Id = 27, Name = "music/sound/pc/07.wav", IsSound = true },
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
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([..characters]), null, null,
                ReadActions(ActionRows), clientAttributes: ReadClientAttributes(),
                music: new OpenPKO.Legacy.Tables.Table<MusicInfoRecord>([..MusicRows]));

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
                new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([..CharacterRows]),
                new OpenPKO.Legacy.Tables.Table<ItemInfoRecord>([..items]),
                new OpenPKO.Legacy.Tables.Table<SceneObjectInfoRecord>([..rows]), ReadActions(ActionRows),
                new OpenPKO.Legacy.Tables.Table<TerrainInfoRecord>([..TerrainRows]),
                new OpenPKO.Legacy.Tables.Table<MapInfoRecord>([..MapRows]),
                new OpenPKO.Legacy.Tables.Table<ShipInfoRecord>([new ShipInfoRecord { Id = 1, Name = "Guppy", HullId = 43 }]),
                new OpenPKO.Legacy.Tables.Table<ShipItemInfoRecord>([ShipPart(43, 2004000000)]),
                new OpenPKO.Legacy.Tables.Table<AreaRecord>([..AreaRows]),
                Tips,
                ReadClientAttributes(),
                new OpenPKO.Legacy.Tables.Table<StoneInfoRecord>([..StoneRows]),
                new OpenPKO.Legacy.Tables.Table<ItemPreRecord>([..PrefixRows]),
                ReadGemHints(),
                npcs: new OpenPKO.Legacy.Tables.Table<NpcListRecord>([..NpcRows]),
                quests: ReadQuestNames(),
                sceneEvents: new OpenPKO.Legacy.Tables.Table<ObjectEventRecord>([..SceneEventRows]),
                effects: new OpenPKO.Legacy.Tables.Table<SceneEffectInfoRecord>([]),
                refines: new OpenPKO.Legacy.Tables.Table<ItemRefineInfoRecord>([]),
                refineEffects: new OpenPKO.Legacy.Tables.Table<ItemRefineEffectInfoRecord>([]),
                projectiles: new OpenPKO.Legacy.Tables.Table<MagicSingleInfoRecord>([]),
                projectileGroups: new OpenPKO.Legacy.Tables.Table<MagicGroupInfoRecord>([]),
                skills: new OpenPKO.Legacy.Tables.Table<SkillInfoRecord>([]),
                lightAnimations: LightAnimations(),
                spawnAreas: new OpenPKO.Legacy.Tables.Table<MonsterInfoRecord>([..SpawnAreaRows]),
                monsterList: new OpenPKO.Legacy.Tables.Table<MonsterListRecord>([..MonsterListRows]),
                skillStates: new OpenPKO.Legacy.Tables.Table<SkillEffectRecord>([]),
                fairySkills: ReadFairySkills(),
                mounts: new OpenPKO.Legacy.Tables.Table<MountInfoRecord>([..MountRows]),
                nameFilter: ReadNameFilter(),
                music: new OpenPKO.Legacy.Tables.Table<MusicInfoRecord>([..MusicInfoRows]));

            return new TableConverter(_client.Settings(overwrite), tables);
        }

        private static NameFilterScript ReadNameFilter()
        {
            using var stream = new MemoryStream(Encoding.ASCII.GetBytes("UI_AddFilterTextToNameTable(\"GM\")\r\n"));

            return NameFilterScript.Read(stream);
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
                Id = 14, Name = "Soul of Black Dragon", ItemId = 865, EquipPositions = [11, 22, 27], Type = 2,
                HintFunction = "ItemHint_LongZhiHun", ItemRgb = 0xE14DF7,
            },
            new StoneInfoRecord
            {
                Id = 20, Name = "Chiatan's Aura", ItemId = 6836, EquipPositions = [23, 0, 0], Type = 1,
                HintFunction = "ItemHint_XTLingGuang", ItemRgb = 0x7158E2,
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

        private static AnimLightTable LightAnimations()
        {
            var table = new AnimLightTable();

            table.Groups.Add(new AnimLightGroup());
            table.Groups.Add(new AnimLightGroup());
            table.Groups[1].Keyframes.Add(new AnimLightKeyframe
                { Id = 0, Ambient = [51 / 255f, 97 / 255f, 246 / 255f], Range = 10 });
            table.Groups[1].Keyframes.Add(new AnimLightKeyframe
                { Id = 20, Ambient = [31 / 255f, 77 / 255f, 223 / 255f], Range = 4.5f });

            return table;
        }

        private static GemHintScript ReadGemHints()
        {
            using var stream = File.OpenRead(Fixtures.Path("lua/scripts.lua"));

            return GemHintScript.Read(stream);
        }

        private static MissionInfoScript ReadQuestNames()
        {
            using var stream = File.OpenRead(Fixtures.Path("lua/mission/missioninfo.lua"));

            return MissionInfoScript.Read(stream);
        }

        private static OpenPKO.Legacy.Tables.Table<ElfSkillInfoRecord> ReadFairySkills()
        {
            using var stream = File.OpenRead(Fixtures.Path("tables/elfskillinfo.txt"));

            return OpenPKO.Legacy.Tables.TableFile.Read<ElfSkillInfoRecord>(stream);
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
        /// A player, the ship Ship 01 on framework number 3 and the cannon
        /// tower on framework number 3000, their part items, two ships built
        /// on the ship and the parts those ships show. The action table is
        /// the shipped one.
        /// </summary>
        private TableConverter MachineConverter()
        {
            var ship = new CharacterInfoRecord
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
                new ShipInfoRecord
                {
                    Id = 11, Name = "Phantom Galley", CharacterId = 301, PoseId = 401, HullId = 1,
                    EngineOptions = [21, 146], HeadOptions = [8], CannonOptions = [53], EquipmentOptions = [-1],
                    Capacity = 32,
                },
                new ShipInfoRecord { Id = 12, Name = "Silver Dolphin", CharacterId = 301, PoseId = 401, HullId = 2 },
            };
            var hullPart = ShipPart(1, 2000000000);
            var firstEngine = ShipPart(21, 2000000002, 22);
            var firstPropeller = ShipPart(22, 2000000004);
            var secondEngine = ShipPart(146, 0, 29);
            var bowPart = ShipPart(8, 0);
            var cannonPart = ShipPart(53, 0);

            hullPart.Endurance = 4286;
            hullPart.Defence = 78;
            hullPart.Supply = 200;
            hullPart.SupplyConsume = 2;
            firstEngine.MoveSpeed = 400;
            firstPropeller.MoveSpeed = 5;
            secondEngine.MoveSpeed = 420;
            bowPart.Supply = 2100;
            cannonPart.MinAttack = 294;
            cannonPart.MaxAttack = 441;
            cannonPart.ReloadTime = 145;

            var shipParts = new[]
            {
                hullPart, ShipPart(2, 2000010000), bowPart, firstEngine, firstPropeller, cannonPart, secondEngine,
                ShipPart(29, 2001000004),
            };

            using var actions = File.OpenRead(Fixtures.Path("tables/CharacterAction.tx"));

            var tables = new ClientTables(
                new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[0], ship, tower]),
                new OpenPKO.Legacy.Tables.Table<ItemInfoRecord>([..items]), null, CharacterActionTable.Read(actions),
                ships: new OpenPKO.Legacy.Tables.Table<ShipInfoRecord>([..ships]),
                shipParts: new OpenPKO.Legacy.Tables.Table<ShipItemInfoRecord>([..shipParts]));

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

        private void AddIcon(string fileName, byte[] bytes)
        {
            var path = Path.Combine(_client.ClientRoot, "texture", "icon", fileName);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
        }

        private static ItemInfoRecord IconItem(int id, string icon)
        {
            return new ItemInfoRecord
            {
                Id = id, Name = $"item {id}", Icon = icon, Type = ItemType.Pet, Modules = ["0", "0", "0", "0", "0"],
            };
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

        private record EmittedNpc(int Id, string Name, float X, float Y, string MapName);

        private record EmittedSpawnArea(int Id, Float2 Start, Float2 End, string MonsterIds, string MapName);

        private List<SpawnAreaEntry> EmittedSpawnAreas()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "spawn-areas.json"));

            return new TableFormat().Read<SpawnAreaEntry>(stream);
        }

        private record EmittedMonster(int Id, string Name, int Level, Float2 Position, string MapName);

        private List<MonsterListEntry> EmittedMonsterList()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "monster-list.json"));

            return new TableFormat().Read<MonsterListEntry>(stream);
        }

        private List<NpcEntry> EmittedNpcs()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "npcs.json"));

            return new TableFormat().Read<NpcEntry>(stream);
        }

        private record EmittedQuest(int Id, string Name, QuestKind Kind);

        private record EmittedShip(int Id, string Name, int HullPartId);

        private List<QuestEntry> EmittedQuests()
        {
            using var stream = File.OpenRead(Path.Combine(_client.OutputRoot, "tables", "quests.json"));

            return new TableFormat().Read<QuestEntry>(stream);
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
            Assert.That(pointLight.Animation, Is.Null, "the light animations have no animation 9");
            Assert.That(((AmbientLightEntry)entries[2]).Color, Is.EqualTo(new Rgb(10, 20, 30)));
            Assert.That(((FogEntry)entries[3]).Color, Is.EqualTo(new Rgb(1, 2, 3)));
            Assert.That(EmittedJson("scene-objects.json").Select(entry => (string)entry["color"]),
                Is.EqualTo(new[] { null, "#FF8000", "#0A141E", "#010203", null }), "table colors are hex strings");

            var emitted = (SoundEntry)entries[4];

            Assert.That(emitted.SoundPath, Is.EqualTo("wave.wav"));
            Assert.That(emitted.MaxDistance, Is.EqualTo(9.5f), "the legacy distance is in centimetres");
        }

        [Test]
        public void A_fade_row_with_a_count_and_no_ids_fades_the_first_count_meshes()
        {
            var countOnly = Row(430, "nml-bd163.lmo");
            countOnly.FadeObjSeq = new int[7];

            var listed = Row(440, "Tree01.lgo");
            listed.FadeObjSeq = [0, 2, 5];

            Run(Converter(rows: [countOnly, listed]));

            var entries = Emitted();

            Assert.That(((FadeEntry)entries[0]).Fade.MeshIndices, Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5, 6 }));
            Assert.That(((FadeEntry)entries[1]).Fade.MeshIndices, Is.EqualTo(new[] { 0, 2, 5 }));
        }

        [Test]
        public void A_point_light_carries_the_keys_of_its_light_animation()
        {
            var light = new SceneObjectInfoRecord
            {
                Id = 2, Name = string.Empty, Type = 3, PointColor = new[] { 255, 128, 0 },
                PointLightRange = 10, PointLightAnimCtrlId = 1,
            };

            Run(Converter(rows: light));

            var animation = ((PointLightEntry)Emitted().Single()).Animation;

            Assert.That(animation.Select(key => key.Frame), Is.EqualTo(new[] { 0, 20 }));
            Assert.That(animation.Select(key => key.Color), Is.EqualTo(new[] { new Rgb(51, 97, 246), new Rgb(31, 77, 223) }));
            Assert.That(animation.Select(key => key.Range), Is.EqualTo(new[] { 10f, 4.5f }));
        }

        private static readonly Matrix4x4 QuarterTurn = new Matrix4x4(
            0f, 1f, 0f, 0f,
            -1f, 0f, 0f, 0f,
            0f, 0f, 1f, 0f,
            0f, 0f, 0f, 1f);

        private static SceneModel PostureModel(Helper helper)
        {
            var geometry = new GeometryObject
            {
                ParentId = uint.MaxValue,
                LocalMatrix = QuarterTurn with { M41 = 1f, M42 = 2f, M43 = 0.5f },
                Helper = helper,
            };

            return new SceneModel { Version = 0, GeometryObjects = [geometry], Helpers = [] };
        }

        private static SceneObjectInfoRecord PostureRow(int id, string fileName)
        {
            return new SceneObjectInfoRecord { Id = id, Name = fileName, Type = (int)SceneObjectKind.Posture };
        }

        [Test]
        public void A_posture_row_emits_the_posture_anchor_and_yaw_of_the_helper_in_its_model()
        {
            _client.AddModel("scene", "bench.lmo", PostureModel(new Helper
            {
                Type = HelperType.Box,
                Boxes = [new HelperBox { Id = 0, Name = "chair", Matrix = QuarterTurn with { M41 = 0.25f } }],
            }));
            _client.AddModel("scene", "wall.lmo", PostureModel(new Helper
            {
                Type = HelperType.Mesh,
                Meshes =
                [
                    new HelperMesh
                    {
                        Id = 0, Name = "wall", Matrix = Matrix4x4.Identity, Vertices = [], Faces = [],
                    },
                ],
            }));

            Run(Converter(rows: [PostureRow(351, "bench.lmo"), PostureRow(352, "wall.lmo"), Row(42, "Stone01.lgo")]));

            var entries = Emitted();
            var sit = (PostureEntry)entries[0];
            var lean = (PostureEntry)entries[1];

            Assert.That(sit.Posture, Is.EqualTo(PostureKind.Sit));
            Assert.That(sit.Anchor, Is.EqualTo(new Float3(1f, 2.25f, 0.5f)),
                "the helper matrix times the object matrix, in the axes and meters of the model file");
            Assert.That(sit.Yaw, Is.EqualTo(-90f), "atan2(m22, m21) of that product, in degrees");
            Assert.That(lean.Posture, Is.EqualTo(PostureKind.Lean));
            Assert.That(lean.Anchor, Is.EqualTo(new Float3(1f, 2f, 0.5f)));
            Assert.That(lean.Yaw, Is.EqualTo(180f));
            Assert.That(entries[2].GetType(), Is.EqualTo(typeof(SceneObjectEntry)), "other rows do not change");
            Assert.That((string)EmittedJson("scene-objects.json")[0]["posture"], Is.EqualTo("sit"));
        }

        [Test]
        public void A_posture_row_whose_model_has_no_chair_or_wall_helper_emits_as_the_base_and_is_reported()
        {
            _client.AddModel("scene", "block.lmo", PostureModel(new Helper
            {
                Type = HelperType.Box,
                Boxes = [new HelperBox { Id = 0, Name = "table", Matrix = Matrix4x4.Identity }],
            }));

            Run(Converter(rows: [PostureRow(351, "block.lmo"), PostureRow(352, "gone.lmo")]));

            Assert.That(Emitted().Select(entry => entry.GetType()),
                Is.EqualTo(new[] { typeof(SceneObjectEntry), typeof(SceneObjectEntry) }));
            Assert.That(Emitted().Select(entry => entry.Kind), Is.All.EqualTo(SceneObjectKind.Posture));
            Assert.That(_log.Warnings, Has.Some.Contains("sceneobjinfo 351"));
            Assert.That(_log.Warnings, Has.Some.Contains("sceneobjinfo 352"));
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
                + "\"lightDirection\":{\"x\":1.0,\"y\":1.0,\"z\":-1.0},\"lightColor\":\"#FFFFFF\"}"));
        }

        [Test]
        public void Every_area_row_emits_its_name_and_its_kind()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "areas");

            var entries = EmittedAreas();

            Assert.That(entries.Select(entry => (entry.Id, entry.Name, entry.Kind)), Is.EqualTo(new[]
            {
                (1, "Argent City", AreaKind.City), (2, "Andes Forest Haven", AreaKind.Field),
                (3, (string)null, AreaKind.Field), (4, "Shaitan City", AreaKind.City),
            }));
        }

        [Test]
        public void An_area_emits_the_path_of_its_music_track()
        {
            AddMusicFile("music/02.ogg");

            Run(Converter(rows: Row(42, "Stone01.lgo")), "areas");

            Assert.That(EmittedAreas()[0].MusicPath, Is.EqualTo("music/02.ogg"));
            Assert.That(EmittedJson("areas.json")[0].ToString(Formatting.None),
                Is.EqualTo("{\"id\":1,\"name\":\"Argent City\",\"kind\":\"city\",\"musicPath\":\"music/02.ogg\"}"));
        }

        [Test]
        public void An_area_with_no_music_id_has_no_music_and_logs_no_warning()
        {
            AddMusicFile("music/02.ogg");

            Run(Converter(rows: Row(42, "Stone01.lgo")), "areas");

            Assert.That(EmittedAreas()[1].MusicPath, Is.Null);
            Assert.That(EmittedJson("areas.json")[1].ToString(Formatting.None),
                Is.EqualTo("{\"id\":2,\"name\":\"Andes Forest Haven\",\"kind\":\"field\"}"));
            Assert.That(_log.Warnings, Has.None.Contains("areaset 2"));
        }

        [Test]
        public void An_area_whose_music_has_no_musicinfo_row_has_no_music_and_logs_a_warning()
        {
            AddMusicFile("music/02.ogg");

            Run(Converter(rows: Row(42, "Stone01.lgo")), "areas");

            Assert.That(EmittedAreas()[2].MusicPath, Is.Null);
            Assert.That(_log.Warnings, Has.One.Contains("areaset 3").And.Contains("musicinfo").And.Contains("15"));
        }

        [Test]
        public void An_area_whose_music_file_is_missing_has_no_music_and_logs_a_warning()
        {
            AddMusicFile("music/02.ogg");

            Run(Converter(rows: Row(42, "Stone01.lgo")), "areas");

            Assert.That(EmittedAreas()[3].MusicPath, Is.Null);
            Assert.That(_log.Warnings, Has.One.Contains("areaset 4").And.Contains("music/04.ogg"));
        }

        private void AddSoundFile(string contentPath, byte[] bytes)
        {
            var path = Path.Combine(_client.ClientRoot, contentPath);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
        }

        private void AddMusicFile(string contentPath)
        {
            AddSoundFile(contentPath, contentPath.EndsWith(".wav") ? WaveBytes.Write(WaveBytes.PcmFormat) : []);
        }

        [Test]
        public void Every_npc_list_row_emits_the_npc_name_position_and_the_name_of_its_map()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "npcs");

            var entries = EmittedNpcs();

            Assert.That(entries.Select(entry =>
                    new EmittedNpc(entry.Id, entry.Name, entry.Position.X, entry.Position.Y, entry.MapName)),
                Is.EqualTo(new[]
                {
                    new EmittedNpc(1, "Argent Teleporter - Jovial", 2187f, 2776f, "Ascaron"),
                    new EmittedNpc(2, "Senna", 2213f, 2785f, "Ascaron"),
                    new EmittedNpc(3, "Granny Dong", 1310f, 507f, "Magical Ocean"),
                }));
        }

        [Test]
        public void Every_monster_info_row_emits_the_spawn_area_corners_monster_ids_and_map()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "spawn-areas");

            var entries = EmittedSpawnAreas();

            Assert.That(entries.Select(entry => new EmittedSpawnArea(entry.Id, entry.Start, entry.End,
                    string.Join(",", entry.MonsterIds), entry.MapName)),
                Is.EqualTo(new[]
                {
                    new EmittedSpawnArea(1, new Float2(2150f, 2528f), new Float2(2290f, 2676f), "185,75", "garner"),
                    new EmittedSpawnArea(5, new Float2(2027f, 2528f), new Float2(2087f, 2600f), "119", "garner"),
                }), "the monster list ends at the first id 0");
        }

        [Test]
        public void Every_monster_list_row_emits_the_monster_name_level_position_and_map()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "monster-list");

            var entries = EmittedMonsterList();

            Assert.That(entries.Select(entry => new EmittedMonster(entry.Id, entry.Name, entry.Level,
                    entry.Position, entry.MapName)),
                Is.EqualTo(new[]
                {
                    new EmittedMonster(1, "Mystic Shrub", 1, new Float2(2092f, 2654f), "Ascaron"),
                    new EmittedMonster(6, "Mini Bee", 5, new Float2(2077f, 2772f), "Ascaron"),
                }));
        }

        [Test]
        public void Every_quest_name_line_emits_the_quest_name_and_its_log_group()
        {
            Run(Converter(rows: Row(42, "Stone01.lgo")), "quests");

            var entries = EmittedQuests().ToDictionary(entry => entry.Id);

            Assert.That(entries, Has.Count.EqualTo(9));
            Assert.That(new EmittedQuest(entries[1].Id, entries[1].Name, entries[1].Kind),
                Is.EqualTo(new EmittedQuest(1, "Welcome", QuestKind.Normal)));
            Assert.That(entries[254].Kind, Is.EqualTo(QuestKind.History));
            Assert.That(entries[3000].Kind, Is.EqualTo(QuestKind.Guild));
            Assert.That(EmittedJson("quests.json")[0].ToString(Formatting.None),
                Is.EqualTo("{\"id\":1,\"name\":\"Welcome\",\"kind\":\"normal\"}"));
        }

        [Test]
        public void Every_object_event_row_emits_how_the_scene_event_triggers_and_who_can_use_it()
        {
            AddMusicFile("music/sound/combat/108.wav");

            Run(Converter(rows: Row(42, "Stone01.lgo")), "scene-events");

            Assert.That(EmittedJson("scene-events.json").Take(3).Select(entry => entry.ToString(Formatting.None)),
                Is.EqualTo(new[]
                {
                    "{\"id\":1,\"name\":\"Portal\",\"kind\":\"action\",\"trigger\":\"click\",\"triggerRadius\":2.0,"
                    + "\"effectId\":399,\"soundPath\":\"music/sound/combat/108.wav\",\"bornEffectId\":468,"
                    + "\"cursor\":\"land\",\"usableBy\":\"any\"}",
                    "{\"id\":3,\"name\":\"Survey\",\"kind\":\"entity\",\"trigger\":\"click\",\"triggerRadius\":0.0,"
                    + "\"cursor\":\"search\",\"usableBy\":\"any\"}",
                    "{\"id\":4,\"name\":\"Portal (sea)\",\"kind\":\"action\",\"trigger\":\"distance\",\"triggerRadius\":3.5,"
                    + "\"effectId\":399,\"soundPath\":\"music/sound/combat/108.wav\",\"bornEffectId\":494,"
                    + "\"cursor\":\"board\",\"usableBy\":\"ship\"}",
                }));
        }

        [Test]
        public void A_scene_event_with_no_sound_has_no_sound_path_and_logs_no_warning()
        {
            AddMusicFile("music/sound/combat/108.wav");

            Run(Converter(rows: Row(42, "Stone01.lgo")), "scene-events");

            Assert.That(EmittedSceneEvent(3)["soundPath"], Is.Null);
            Assert.That(EmittedSceneEvent(7)["soundPath"], Is.Null);
            Assert.That(_log.Warnings, Has.None.Contains("objevent 3").And.None.Contains("objevent 7"));
        }

        [Test]
        public void A_scene_event_whose_sound_has_no_musicinfo_row_has_no_sound_path_and_logs_a_warning()
        {
            AddMusicFile("music/sound/combat/108.wav");

            Run(Converter(rows: Row(42, "Stone01.lgo")), "scene-events");

            Assert.That(EmittedSceneEvent(6)["soundPath"], Is.Null);
            Assert.That(_log.Warnings, Has.One.Contains("objevent 6").And.Contains("musicinfo").And.Contains("150"));
        }

        [Test]
        public void A_scene_event_whose_sound_file_is_missing_has_no_sound_path_and_logs_a_warning()
        {
            AddMusicFile("music/sound/combat/108.wav");

            Run(Converter(rows: Row(42, "Stone01.lgo")), "scene-events");

            Assert.That(EmittedSceneEvent(5)["soundPath"], Is.Null);
            Assert.That(_log.Warnings,
                Has.One.Contains("objevent 5").And.Contains("music/sound/combat/109.wav"));
        }

        private JToken EmittedSceneEvent(int id)
        {
            return EmittedJson("scene-events.json").Single(entry => (int)entry["id"] == id);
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
            AddMusicFile("music/sound/monster/72.wav");
            AddMusicFile("music/sound/monster/74.wav");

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
        public void A_character_sound_with_no_musicinfo_row_has_no_path_and_logs_a_warning()
        {
            var spirit = ForestSpirit();
            spirit.FootfallSound = 182;

            Run(CharacterConverter(spirit), "characters");

            Assert.That(EmittedCharacters().Single().Sounds.FootstepPath, Is.Null);
            Assert.That(_log.Warnings,
                Has.One.Contains("characterinfo 103").And.Contains("musicinfo").And.Contains("182"));
        }

        [Test]
        public void A_character_sound_whose_file_is_missing_has_no_path_and_logs_a_warning()
        {
            AddMusicFile("music/sound/monster/72.wav");

            Run(CharacterConverter(ForestSpirit()), "characters");

            Assert.That(EmittedCharacters().Single().Sounds.DeathPath, Is.Null);
            Assert.That(_log.Warnings,
                Has.One.Contains("characterinfo 103").And.Contains("music/sound/monster/74.wav"));
        }

        [Test]
        public void A_character_sound_whose_file_is_not_pcm_has_no_path_and_logs_a_warning()
        {
            AddMusicFile("music/sound/monster/72.wav");
            AddSoundFile("music/sound/pc/07.wav", WaveBytes.Write(WaveBytes.AdpcmFormat));
            var spirit = ForestSpirit();
            spirit.DeathSound = 27;

            Run(CharacterConverter(spirit), "characters");

            Assert.That(EmittedCharacters().Single().Sounds.DeathPath, Is.Null);
            Assert.That(_log.Warnings, Has.One.Contains("characterinfo 103").And.Contains("music/sound/pc/07.wav")
                .And.Contains("not PCM"));
        }

        [Test]
        public void A_character_with_no_sound_ids_has_no_sound_paths_and_logs_no_warning()
        {
            var spirit = ForestSpirit();
            spirit.FootfallSound = -1;
            spirit.DeathSound = -1;

            Run(CharacterConverter(spirit), "characters");

            var sounds = EmittedCharacters().Single().Sounds;

            Assert.That(new[] { sounds.FootstepPath, sounds.BreathPath, sounds.DeathPath }, Is.All.Null);
            Assert.That(_log.Warnings, Has.None.Contains("characterinfo 103"));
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
        public void A_ship_and_a_tower_write_the_body_of_their_kind_and_every_field()
        {
            Run(MachineConverter(), "characters");

            var entries = EmittedJson("characters.json").ToDictionary(entry => (int)entry["id"]);

            Assert.That(entries[301].ToString(Formatting.None), Is.EqualTo(Compact("""
                {
                  "id": 301, "name": "Ship 01", "controlType": "none",
                  "body": {
                    "kind": "ship", "rigId": 401,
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
            var ship = (Characters.Bodies.ShipBody)entries[301].Body;
            var tower = (Characters.Bodies.TowerBody)entries[350].Body;

            Assert.That(player.DefaultItemIds, Is.EqualTo(new Dictionary<EquipmentSlot, int>
            {
                [EquipmentSlot.Head] = 2246, [EquipmentSlot.Body] = 464, [EquipmentSlot.Gloves] = 640,
                [EquipmentSlot.Shoes] = 816, [EquipmentSlot.LeftHand] = 1, [EquipmentSlot.RightHand] = 7,
            }), "an empty slot is left out, and parts 5 and 6 are the hands");
            Assert.That(ship.PartPaths.Keys, Is.EqualTo(new[]
            {
                Characters.Bodies.ShipSlot.Hull, Characters.Bodies.ShipSlot.Bow, Characters.Bodies.ShipSlot.Engine,
                Characters.Bodies.ShipSlot.Flag, Characters.Bodies.ShipSlot.Propeller1,
            }));
            Assert.That(tower.PartPaths[Characters.Bodies.TowerSlot.Tube], Is.EqualTo("models/machine/3000000002.glb"));
            Assert.That(entries[1].Movement.Terrain, Is.EqualTo(Characters.MovementTerrain.Sea));
            Assert.That(entries[1].Portrait.Distance, Is.EqualTo(2.25f));
            Assert.That(entries[1].StartingStats.NextLevelExperience, Is.EqualTo(20));
            Assert.That(entries[301].Portrait, Is.Null, "a type the script sets no camera for has no portrait");
            Assert.That(entries[301].StartingStats, Is.Null, "only the playable rows start with stats");
        }

        [Test]
        public void A_type_that_hides_its_attached_effects_keeps_only_its_running_effects_and_logs_the_others()
        {
            var crab = ForestSpirit();
            crab.Id = 31;
            crab.FeffIds = [469, 459];

            Run(CharacterConverter(crab, ForestSpirit()), "characters");

            var entries = EmittedCharacters().ToDictionary(entry => entry.Id);

            Assert.That(entries[31].Effects.AttachedEffectIds, Is.EqualTo(new[] { 459 }));
            Assert.That(entries[103].Effects.AttachedEffectIds, Is.EqualTo(new[] { 97, 98 }));
            Assert.That(_log.Warnings, Has.Some.Contains("characterinfo 31").And.Contains("469"));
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
        public void Every_action_set_of_a_player_a_ship_or_a_tower_emits_one_rig_keyed_by_its_id()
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
        public void The_ship_action_set_names_each_clip_after_the_lowest_action_that_plays_it()
        {
            Run(MachineConverter(), "rigs");

            var ship = EmittedRigs().Single(entry => entry.Id == 401);

            Assert.That(ship.Clips.Select(clip => clip.Name),
                Is.EqualTo(new[] { "01_waiting", "07_attack", "17_die", "39_falldown" }));
            Assert.That(ship.Actions.Where(action => action.Id is 13 or 8).Select(action => action.Clip),
                Is.EqualTo(new[] { "07_attack", "01_waiting" }));
            Assert.That(ship.Actions.Single(action => action.Id == 7).Events.Select(e => (e.Name, e.Time)),
                Is.EqualTo(new[] { ("hit", 0.1f) }), "key frame 43 of the range 40-45");
        }

        [Test]
        public void Every_ship_emits_its_name_and_its_hull()
        {
            Run(MachineConverter(), "ships");

            Assert.That(EmittedShips().Select(entry => new EmittedShip(entry.Id, entry.Name, entry.HullPartId)),
                Is.EqualTo(new[] { new EmittedShip(11, "Phantom Galley", 1), new EmittedShip(12, "Silver Dolphin", 2) }));
            Assert.That(EmittedJson("ships.json")[1].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":12,\"name\":\"Silver Dolphin\",\"characterId\":301,\"hullPartId\":2,\"bowPartIds\":[],"
                + "\"enginePartIds\":[],\"cannonPartIds\":[],\"componentPartIds\":[],\"maximumStats\":{\"attack\":0,"
                + "\"firingSpeed\":0,\"durability\":0,\"defense\":0,\"fuel\":0,\"fuelUsage\":0,\"speed\":0,"
                + "\"capacity\":0}}"), "a ship with no options has empty option lists");
        }

        [Test]
        public void Every_ship_emits_its_ship_character_and_the_part_options_in_the_order_of_the_ship_table()
        {
            Run(MachineConverter(), "ships");

            var ship = EmittedShips().Single(entry => entry.Id == 11);

            Assert.That(ship.CharacterId, Is.EqualTo(301));
            Assert.That(ship.EnginePartIds, Is.EqualTo(new[] { 21, 146 }));
            Assert.That(ship.BowPartIds, Is.EqualTo(new[] { 8 }));
            Assert.That(ship.CannonPartIds, Is.EqualTo(new[] { 53 }));
            Assert.That(ship.ComponentPartIds, Is.EqualTo(new[] { -1 }),
                "the index that the server sends counts the empty option too");
        }

        [Test]
        public void A_ship_emits_the_highest_value_of_each_stat_that_a_choice_of_its_parts_gives()
        {
            Run(MachineConverter(), "ships");

            var stats = EmittedShips().Single(entry => entry.Id == 11).MaximumStats;

            Assert.That(stats.Attack, Is.EqualTo(441));
            Assert.That(stats.FiringSpeed, Is.EqualTo(145));
            Assert.That(stats.Durability, Is.EqualTo(4286));
            Assert.That(stats.Defense, Is.EqualTo(78));
            Assert.That(stats.Fuel, Is.EqualTo(2300), "the hull and the bow both give fuel");
            Assert.That(stats.FuelUsage, Is.EqualTo(2));
            Assert.That(stats.Speed, Is.EqualTo(420),
                "the second engine is faster than the first engine with its propeller");
            Assert.That(stats.Capacity, Is.EqualTo(32), "the capacity comes from the ship only");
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
        public void A_weapon_apparel_item_emits_a_model_per_player_rig_from_the_item_models()
        {
            var sword = new ItemInfoRecord
            {
                Id = 5001, Name = "Sword of Azure Flame", Type = ItemType.Sword, EquipSlots = [28, 32],
                Modules = ["10100001", "01010027", "02010025", "01010027", "0"],
            };

            Run(Converter([sword], rows: Row(42, "Stone01.lgo")), "items");

            Assert.That(EmittedItems().Single().ModelPaths, Is.EqualTo(new Dictionary<int, string>
            {
                [1] = "models/item/01010027.glb",
                [2] = "models/item/02010025.glb",
                [3] = "models/item/01010027.glb",
            }), "slots 28 and 32 show over the swords in the hands");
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
        public void An_item_with_no_model_writes_its_png_icon_under_the_icons_folder()
        {
            var png = TextureConversion.ToPng(File.ReadAllBytes(Fixtures.Path("dds/010022.dds")));
            AddIcon("n1651.png", png);

            Run(Converter([IconItem(231, "N1651")]), "items");

            Assert.That(File.ReadAllBytes(_client.ConvertedTexture("icons", "n1651.png")), Is.EqualTo(png));
        }

        [Test]
        public void An_icon_in_another_texture_format_is_written_as_png()
        {
            AddIcon("n0010.dds", File.ReadAllBytes(Fixtures.Path("dds/010022.dds")));

            Run(Converter([IconItem(5, "n0010")]), "items");

            var png = File.ReadAllBytes(_client.ConvertedTexture("icons", "n0010.png"));

            Assert.That(png[..8], Is.EqualTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        }

        [Test]
        public void An_icon_with_no_source_file_is_reported_with_its_item()
        {
            Run(Converter([IconItem(5, "n0010")]), "items");

            Assert.That(File.Exists(_client.ConvertedTexture("icons", "n0010.png")), Is.False);
            Assert.That(_log.Warnings, Has.Some.Contains("item 5 'item 5': no source file for icon n0010"));
        }

        [Test]
        public void An_item_with_no_icon_writes_no_icon()
        {
            Run(Converter([IconItem(5, "0")]), "items");

            Assert.That(Directory.Exists(Path.Combine(_client.OutputRoot, "textures", "icons")), Is.False);
            Assert.That(_log.Warnings, Has.None.Contains("icon"));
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

        private record Bonus(float Percent, float Min, float Max);

        private record Range(float Min, float Max);

        private record Effect(ItemEffectTrigger Trigger, int EffectId, int? Dummy);

        private record CharacterEffect(int EffectId, int? Dummy, int CharacterId);

        private static Dictionary<CharacterStat, Bonus> Bonuses(ItemEntry entry)
        {
            return Bonuses(entry.Stats);
        }

        private static Dictionary<CharacterStat, Bonus> Bonuses(Dictionary<CharacterStat, ItemStatBonus> stats)
        {
            return stats.ToDictionary(pair => pair.Key,
                pair => new Bonus(pair.Value.Percent, pair.Value.Min, pair.Value.Max));
        }

        private static Range RangeOf(ItemRange range)
        {
            return range == null ? null : new Range(range.Min, range.Max);
        }

        private JArray EmittedJson(string fileName)
        {
            return JArray.Parse(File.ReadAllText(Path.Combine(_client.OutputRoot, "tables", fileName)));
        }

        private static ItemInfoRecord ShortSword()
        {
            return new ItemInfoRecord
            {
                Id = 1, Name = "Short Sword", Icon = "w0001", Type = ItemType.Sword,
                Modules = ["0", "01010001", "02010001", "03010070", "0"],
                ForgeLevel = 0, ForgeSteady = 7, Tradeable = true, Pickable = true, Discardable = true,
                Deletable = true, PileMax = 1, Instanced = true, Price = 1015, Body = [1, 2, 3, -2], NeedLevel = 10,
                Jobs = [1, 8, 9, 10, -2], EquipSlots = [9, 6, -2], NeedSlots = [-1, -2], AttackSpeedCoef = 50,
                StrengthValue = [0, 10], LuckValue = [0, 0], MinAttackValue = [30, 58], MaxAttackValue = [38, 70],
                PhysicalResist = [0, 0], LeftHandValue = 1, Energy = [0, 1000], Endure = [10000, 10000], Holes = 3,
                AttrEffect = "0", ItemEffect = [0, 0], AreaEffect = [0], UseItemEffect = [0],
                Description = "Sword that is slightly shorter", Cooldown = 1f,
            };
        }

        private static ItemInfoRecord Item(int id, ItemType type)
        {
            return new ItemInfoRecord
            {
                Id = id, Name = $"Item {id}", Type = type, Modules = ["0", "0", "0", "0", "0"], AttrEffect = "0",
            };
        }

        [Test]
        public void An_item_writes_the_fields_of_the_format()
        {
            Run(Converter([ShortSword()], rows: Row(42, "Stone01.lgo")), "items");

            Assert.That(EmittedJson("items.json")[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":1,\"name\":\"Short Sword\",\"description\":\"Sword that is slightly shorter\","
                + "\"iconPath\":\"textures/icons/w0001.png\",\"typeId\":1,\"modelPaths\":{"
                + "\"1\":\"models/item/01010001.glb\",\"2\":\"models/item/02010001.glb\","
                + "\"3\":\"models/item/03010070.glb\"},\"price\":1015,\"maxStackSize\":1,"
                + "\"canTrade\":true,\"canPickUp\":true,\"canThrow\":true,\"canDelete\":true,"
                + "\"isCargo\":false,\"randomized\":true,\"isApparel\":false,"
                + "\"requiredLevel\":10,\"requiredJobIds\":[1,8,9,10],\"requiredCharacterIds\":[1,2,3],"
                + "\"equipSlots\":[9,6],\"occupiedSlots\":[],\"usesOffHandEfficiency\":true,"
                + "\"stats\":{\"strength\":{\"percent\":0.0,\"min\":0.0,\"max\":10.0},"
                + "\"attackSpeed\":{\"percent\":0.05,\"min\":0.0,\"max\":0.0},"
                + "\"minAttack\":{\"percent\":0.0,\"min\":30.0,\"max\":58.0},"
                + "\"maxAttack\":{\"percent\":0.0,\"min\":38.0,\"max\":70.0}},"
                + "\"durability\":{\"min\":200.0,\"max\":200.0},\"maxSockets\":3,"
                + "\"forge\":{\"maxLevel\":0,\"safeLevel\":7},\"use\":null,\"effects\":[]}"),
                "a rolled item has no rarity, and a ranked item has no energy");
        }

        [Test]
        public void An_item_any_job_or_character_can_use_requires_none()
        {
            var ring = Item(281, ItemType.Ring);
            ring.Jobs = [-1, -2, -2];
            ring.Body = [-1, -2];
            ring.EquipSlots = [7, 8, -2];
            ring.NeedSlots = [-1, -2];

            var entry = EmittedItem(ring);

            Assert.That(entry.RequiredJobIds, Is.Empty, "an empty list is no requirement");
            Assert.That(entry.RequiredCharacterIds, Is.Empty);
            Assert.That(entry.EquipSlots, Is.EqualTo(new[] { 7, 8 }));
            Assert.That(entry.OccupiedSlots, Is.Empty);
        }

        [Test]
        public void An_item_that_goes_into_no_equip_slot_has_no_equip_slots()
        {
            var rum = Item(1847, ItemType.Medicine);
            rum.EquipSlots = [-1, -2, -2];

            Assert.That(EmittedItem(rum).EquipSlots, Is.Empty);
        }

        [Test]
        public void An_item_writes_each_legacy_flag_as_what_it_allows()
        {
            var pouch = Item(949, ItemType.QuestItem);
            pouch.Pickable = true;
            pouch.Deletable = true;

            var entry = EmittedItem(pouch);

            Assert.That(entry.CanTrade, Is.False);
            Assert.That(entry.CanPickUp, Is.True);
            Assert.That(entry.CanThrow, Is.False);
            Assert.That(entry.CanDelete, Is.True);
            Assert.That(entry.Randomized, Is.False);
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(255, true)]
        public void An_item_is_cargo_for_any_place_other_than_the_bag(int pickTo, bool isCargo)
        {
            var item = Item(6948, ItemType.Medicine);
            item.PickTo = (ItemPickTo)pickTo;

            Assert.That(EmittedItem(item).IsCargo, Is.EqualTo(isCargo));
        }

        [Test]
        public void A_left_hand_value_other_than_0_or_1_does_not_use_the_off_hand_efficiency_and_is_reported()
        {
            var armor = Item(6264, ItemType.Armor);
            armor.LeftHandValue = 7000;

            Assert.That(EmittedItem(armor).UsesOffHandEfficiency, Is.False);
            Assert.That(_log.Warnings, Has.One.Contains("item 6264"));
        }

        [Test]
        public void An_item_writes_its_stats_in_the_units_of_the_character_stats()
        {
            var boots = Item(500, ItemType.Shoe);
            boots.MoveSpeedCoef = 50;
            boots.MoveSpeedValue = [40, 60];
            boots.AttackRangeValue = [150, 150];
            boots.CriticalValue = [5, 10];
            boots.MagicFindValue = [2, 2];
            boots.DefenseValue = [28, 38];
            boots.PhysicalResist = [22, 24];

            Assert.That(Bonuses(EmittedItem(boots)), Is.EquivalentTo(new Dictionary<CharacterStat, Bonus>
            {
                [CharacterStat.MoveSpeed] = new(0.05f, 0.4f, 0.6f),
                [CharacterStat.AttackRange] = new(0f, 1.5f, 1.5f),
                [CharacterStat.CriticalChance] = new(0f, 0.05f, 0.1f),
                [CharacterStat.DropChanceBonus] = new(0f, 0.02f, 0.02f),
                [CharacterStat.Defense] = new(0f, 28f, 38f),
                [CharacterStat.PhysicalResist] = new(0f, 22f, 24f),
            }), "move speed in m/s, range in metres, chances and the percent as fractions");
            Assert.That(_log.Warnings, Has.None.StartsWith("item "));
        }

        [Test]
        public void A_stat_with_a_minimum_above_its_maximum_is_kept_and_reported()
        {
            var ring = Item(282, ItemType.Ring);
            ring.StrengthValue = [5, 3];

            Assert.That(Bonuses(EmittedItem(ring))[CharacterStat.Strength], Is.EqualTo(new Bonus(0f, 5f, 3f)));
            Assert.That(_log.Warnings, Has.One.Contains("item 282"));
        }

        [Test]
        public void An_item_writes_its_durability_in_points_with_no_rounding()
        {
            var sword = Item(2, ItemType.Sword);
            sword.Endure = [6666, 6666];

            Assert.That(RangeOf(EmittedItem(sword).Durability), Is.EqualTo(new Range(133.32f, 133.32f)));
        }

        [TestCase(ItemType.Armor, 25000, 0, TestName = "apparel")]
        [TestCase(ItemType.Sword, 0, 1000, TestName = "no durability")]
        [TestCase((ItemType)77, 750, 0, TestName = "type 77")]
        [TestCase((ItemType)80, 1000, 0, TestName = "type 80")]
        [TestCase(ItemType.Mount, 1000, 1000, TestName = "a mount")]
        [TestCase(ItemType.Wing, 5000, 0, TestName = "wings with durability 5000")]
        public void An_item_writes_no_durability_for(ItemType type, int durability, int energy)
        {
            var item = Item(3, type);
            item.Endure = [durability, durability];
            item.Energy = [energy, energy];

            Assert.That(EmittedItem(item).Durability, Is.Null);
        }

        [TestCase(ItemType.Armor, 25000, 0, true)]
        [TestCase(ItemType.Armor, 25000, 1000, false)]
        [TestCase(ItemType.Armor, 20000, 0, false)]
        public void An_item_is_apparel_when_its_durability_is_25000_and_its_energy_0(ItemType type, int durability,
            int energy, bool isApparel)
        {
            var item = Item(8835, type);
            item.Endure = [durability, durability];
            item.Energy = [0, energy];

            Assert.That(EmittedItem(item).IsApparel, Is.EqualTo(isApparel));
        }

        [TestCase(ItemType.Sword, 7000, 7000, 7)]
        [TestCase(ItemType.Armor, 240, 240, 0)]
        [TestCase(ItemType.Wing, 3000, 3000, 3)]
        [TestCase((ItemType)81, 5000, 5000, 5)]
        public void A_ranked_item_with_a_fixed_energy_writes_its_rarity(ItemType type, int minimum, int maximum,
            int rarity)
        {
            var item = Item(4, type);
            item.Energy = [minimum, maximum];

            var entry = EmittedItem(item);

            Assert.That(entry.Rarity, Is.EqualTo(rarity));
            Assert.That(entry.Energy, Is.Null, "a ranked item has no energy");
        }

        [TestCase(ItemType.Sword, 0, 1000, TestName = "a rolled rarity")]
        [TestCase(ItemType.Sword, 0, 0, TestName = "no energy")]
        [TestCase(ItemType.Axe, 7000, 7000, TestName = "an axe")]
        [TestCase(ItemType.Face, 7000, 7000, TestName = "a face")]
        [TestCase(ItemType.Medicine, 7000, 7000, TestName = "a type that is not ranked")]
        public void An_item_writes_no_rarity_for(ItemType type, int minimum, int maximum)
        {
            var item = Item(5, type);
            item.Energy = [minimum, maximum];

            Assert.That(EmittedItem(item).Rarity, Is.Null);
            Assert.That(_log.Warnings, Has.None.StartsWith("item "));
        }

        [TestCase(0, 5000)]
        [TestCase(0, 100)]
        public void A_ranked_item_with_an_unknown_energy_scale_has_no_rarity_and_is_reported(int minimum,
            int maximum)
        {
            var item = Item(6, ItemType.Necklace);
            item.Energy = [minimum, maximum];

            Assert.That(EmittedItem(item).Rarity, Is.Null);
            Assert.That(_log.Warnings, Has.One.Contains("item 6"));
        }

        [Test]
        public void An_item_of_a_type_that_is_not_ranked_writes_its_energy()
        {
            var coral = Item(7, ItemType.Conch);
            coral.Energy = [1800, 1800];

            Assert.That(RangeOf(EmittedItem(coral).Energy), Is.EqualTo(new Range(1800f, 1800f)));
        }

        [TestCase(ItemType.Conch, 0, 0, TestName = "no energy")]
        [TestCase((ItemType)77, 10, 10, TestName = "type 77")]
        [TestCase((ItemType)80, 10, 10, TestName = "type 80")]
        [TestCase(ItemType.Mount, 1000, 1000, TestName = "a mount")]
        public void An_item_writes_no_energy_for(ItemType type, int minimum, int maximum)
        {
            var item = Item(8, type);
            item.Energy = [minimum, maximum];

            Assert.That(EmittedItem(item).Energy, Is.Null);
        }

        [Test]
        public void A_usable_item_writes_its_script_and_its_cooldown()
        {
            var crab = Item(48, ItemType.Medicine);
            crab.AttrEffect = "AmplifierItem";
            crab.Cooldown = 1.4f;

            var use = EmittedItem(crab).Use;

            Assert.That(use.Script, Is.EqualTo("AmplifierItem"));
            Assert.That(use.Cooldown, Is.EqualTo(1.4f));
            Assert.That(use.SkillId, Is.Null);
        }

        [Test]
        public void A_skill_item_writes_the_skill_it_uses()
        {
            var book = Item(1135, (ItemType)71);
            book.AttrEffect = "0329";
            book.Cooldown = 1f;

            var use = EmittedItem(book).Use;

            Assert.That(use.SkillId, Is.EqualTo(329));
            Assert.That(use.Script, Is.Null);
            Assert.That(use.Cooldown, Is.Null);
        }

        [Test]
        public void An_item_with_use_0_has_no_use()
        {
            var rope = Item(57, ItemType.General);
            rope.Cooldown = 1f;

            Assert.That(EmittedItem(rope).Use, Is.Null);
        }

        [Test]
        public void An_item_writes_an_effect_for_each_trigger()
        {
            var wings = Item(128, ItemType.Wing);
            wings.ItemEffect = [537, 24];
            wings.AreaEffect = [404, 0];
            wings.UseItemEffect = [354];

            var effects = EmittedItem(wings).Effects;

            Assert.That(effects.Select(effect => new Effect(effect.Trigger, effect.EffectId, effect.Dummy)),
                Is.EqualTo(new[]
                {
                    new Effect(ItemEffectTrigger.Equipped, 537, 24),
                    new Effect(ItemEffectTrigger.Ground, 404, null),
                    new Effect(ItemEffectTrigger.Used, 354, 0),
                }), "a ground effect has no dummy, and a missing dummy is dummy 0");
            Assert.That(effects.Select(effect => effect.CharacterIds), Is.All.Null);
        }

        [TestCase(360, false)]
        [TestCase(361, true)]
        [TestCase(369, true)]
        [TestCase(370, false)]
        [TestCase(563, false)]
        [TestCase(564, true)]
        [TestCase(599, true)]
        [TestCase(600, false)]
        [TestCase(3354, true)]
        [TestCase(3359, true)]
        [TestCase(3360, false)]
        public void Only_a_firework_effect_stays_in_place(int effectId, bool staysInPlace)
        {
            var firework = Item(3348, ItemType.Medicine);
            firework.UseItemEffect = [effectId];

            Assert.That(EmittedItem(firework).Effects.Single().StaysInPlace, Is.EqualTo(staysInPlace));
        }

        [Test]
        public void An_effect_with_dummy_minus_1_has_no_dummy()
        {
            var ring = Item(9, ItemType.Ring);
            ring.ItemEffect = [500, -1];

            var effect = EmittedItem(ring).Effects.Single();

            Assert.That(effect.Dummy, Is.Null);
            Assert.That(EmittedJson("items.json")[0]["effects"][0].ToString(Formatting.None),
                Is.EqualTo("{\"trigger\":\"equipped\",\"effectId\":500}"));
        }

        [Test]
        public void A_cloak_writes_one_equipped_effect_for_each_player_character()
        {
            var cloak = Item(9604, ItemType.Cloak);
            cloak.ItemEffect = [4015, 3];

            var effects = EmittedItem(cloak).Effects;

            Assert.That(
                effects.Select(effect => new CharacterEffect(effect.EffectId, effect.Dummy, effect.CharacterIds.Single())),
                Is.EqualTo(new[]
                {
                    new CharacterEffect(4015, 3, 1), new CharacterEffect(4016, 3, 2), new CharacterEffect(4017, 3, 3),
                    new CharacterEffect(4018, 3, 4),
                }),
                "character 879 is a main character that no player plays");
            Assert.That(effects.Select(effect => effect.Scale), Is.EqualTo(new Float3?[]
            {
                new Float3(1f, 0.4f, 1f), null, null, null,
            }));
        }

        [Test]
        public void An_item_of_type_77_writes_no_effects()
        {
            var spirit = Item(6847, (ItemType)77);
            spirit.ItemEffect = [947, 0];

            Assert.That(EmittedItem(spirit).Effects, Is.Empty);
        }

        [Test]
        public void A_mount_writes_the_character_it_shows_and_no_effect()
        {
            var mount = Item(9500, ItemType.Mount);
            mount.ItemEffect = [791, 0];

            var entry = EmittedItem(mount);

            Assert.That(entry.Mount.CharacterId, Is.EqualTo(791));
            Assert.That(entry.Effects, Is.Empty);
        }

        [Test]
        public void A_mount_writes_the_seat_of_its_mountinfo_row_in_metres()
        {
            var mount = Item(9500, ItemType.Mount);
            mount.ItemEffect = [791, 0];

            var entry = EmittedItem(mount).Mount;

            Assert.That(entry.BoneId, Is.EqualTo(3));
            Assert.That(entry.RiderHeights, Is.EqualTo(new[] { -0.1f, -0.1f, 0.2f, 0.2f }));
            Assert.That(entry.Offset.X, Is.EqualTo(0.05f));
            Assert.That(entry.Offset.Y, Is.EqualTo(0.3f));
            Assert.That(entry.RiderActionIds, Is.EqualTo(new[] { 30, 30, 16, 16 }));
        }

        [Test]
        public void A_mount_with_no_mountinfo_row_writes_no_mount_and_is_reported()
        {
            var mount = Item(9509, ItemType.Mount);
            mount.ItemEffect = [1320, 0];

            Assert.That(EmittedItem(mount).Mount, Is.Null);
            Assert.That(_log.Warnings, Has.Some.Contains("item 9509").And.Contains("mountinfo"));
        }

        [Test]
        public void An_item_with_no_mount_writes_no_mount()
        {
            Assert.That(EmittedItem(ShortSword()).Mount, Is.Null);
            Assert.That(EmittedJson("items.json")[0]["mount"], Is.Null);
        }

        [Test]
        public void An_item_emits_its_gathering_speed_bonus()
        {
            var pickaxe = Item(9500, ItemType.MetalPickaxe);
            pickaxe.CollectCoef = 10;
            pickaxe.CollectValue = [2, 4];

            Assert.That(Bonuses(EmittedItem(pickaxe)), Is.EquivalentTo(new Dictionary<CharacterStat, Bonus>
            {
                [CharacterStat.GatheringSpeed] = new(0.01f, 2f, 4f),
            }));
        }

        [TestCase(ItemType.Boat)]
        [TestCase(ItemType.Hull)]
        [TestCase(ItemType.Embolon)]
        [TestCase(ItemType.Mobility)]
        [TestCase(ItemType.Artillery)]
        [TestCase(ItemType.Airscrew)]
        [TestCase(ItemType.BoatSign)]
        public void A_ship_part_writes_a_full_row(ItemType type)
        {
            var deed = new ItemInfoRecord
            {
                Id = 3988, Name = "Vessel Deed", Icon = "n0185", Type = type,
                Modules = ["0", "0", "0", "0", "0"],
                Pickable = true, Discardable = true, Deletable = true, PileMax = 1, Price = 500, Jobs = [-1],
                EquipSlots = [-1], NeedSlots = [-1], MinAttackValue = [10, 20], AttrEffect = "0",
                Description = "Right click to view attributes of ship", Cooldown = 1f,
            };

            var entry = EmittedItem(deed);

            Assert.That(entry.Name, Is.EqualTo("Vessel Deed"));
            Assert.That(entry.TypeId, Is.EqualTo((int)type));
            Assert.That(entry.CanPickUp, Is.True);
            Assert.That(entry.CanThrow, Is.True);
            Assert.That(entry.MaxStackSize, Is.EqualTo(1));
            Assert.That(entry.Price, Is.EqualTo(500));
            Assert.That(Bonuses(entry), Is.EquivalentTo(new Dictionary<CharacterStat, Bonus>
            {
                [CharacterStat.MinAttack] = new(0f, 10f, 20f),
            }));
            Assert.That(entry.Description, Is.EqualTo("Right click to view attributes of ship"));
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
        public void The_dock_arrow_clip_turns_at_its_inner_point_and_other_clips_have_no_turn()
        {
            var dock = new CharacterInfoRecord
            {
                Id = 455, Name = "Landing Sign", ModalType = CharacterModalType.Other, Model = 268, ActionId = 304,
            };
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[1], dock]),
                null, null, ReadActions(ActionRows + "\n304\n\\t1\\t0\\t75\n"));

            Run(new TableConverter(_client.Settings(), tables), "rigs");

            var rigs = EmittedRigs().ToDictionary(entry => entry.Id);

            Assert.That(rigs[304].Clips.Single().TurnTime, Is.EqualTo(25f / 30f).Within(1e-6f), "frame 25 of 30 per second");
            Assert.That(rigs[9].Clips.Select(clip => clip.TurnTime), Is.All.Null);
        }

        [Test]
        public void Monsters_on_different_models_that_play_one_action_set_share_one_rig()
        {
            var other = new CharacterInfoRecord
            {
                Id = 7, Name = "Other Weird Monster", ModalType = CharacterModalType.Other, Model = 56, ActionId = 9,
            };
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[1], other]),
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
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[1], other]),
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
                tables = new ClientTables(OpenPKO.Legacy.Tables.TableFile.Read<CharacterInfoRecord>(characters),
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
                Is.EqualTo(new[] { ("footstep", 0f), ("mark", 0.267f) }),
                "a run cycle has two key frames, and the original steps only at the first");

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
                tables = new ClientTables(OpenPKO.Legacy.Tables.TableFile.Read<CharacterInfoRecord>(characters),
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
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[0]]),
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
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[0]]),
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
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([..CharacterRows]),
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
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[1]]),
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
        public void Only_the_first_key_frame_of_a_run_is_a_footstep_and_the_others_are_marks()
        {
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[1]]),
                null, null, ReadActions("9\n\\t5\\t10\\t20\\t11\\t15\\t18\n\\t6\\t30\\t40\\t29\\t33\n"));

            Run(new TableConverter(_client.Settings(), tables), "rigs");

            Assert.That(EmittedRigs().Single().Actions.Select(action => action.Events.Select(e => (e.Name, e.Time))),
                Is.EqualTo(new[]
                {
                    new[] { ("footstep", 0.033f), ("mark", 0.167f), ("mark", 0.267f) },
                    new[] { ("mark", 0.1f) },
                }), "the original plays the footstep only at key frame 0, and key frame 29 is outside its pose");
        }

        [Test]
        public void A_key_frame_outside_its_pose_is_reported_and_left_out()
        {
            var tables = new ClientTables(new OpenPKO.Legacy.Tables.Table<CharacterInfoRecord>([CharacterRows[0]]),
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
                "scene-objects", "terrains", "maps", "areas", "npcs", "spawn-areas", "monster-list", "quests", "tips",
                "name-filter", "scene-events",
                "characters", "jobs", "items", "item-types", "item-prefixes", "gems", "rigs", "ships", "ship-parts",
                "effects", "refine-effects", "projectiles", "projectile-groups", "skills", "skill-states",
                "fairy-skills",
            }));
            Assert.That(results.Select(result => result.Outcome),
                Is.All.EqualTo(ConversionOutcome.Converted));
            Assert.That(results[0].Artifacts, Is.Empty);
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
        public void A_gem_emits_its_name_its_item_its_color_its_glow_class_and_its_bonus_per_level()
        {
            Run(Converter(), "gems");

            var gem = EmittedTable<GemEntry>("gems.json").Single(entry => entry.Id == 1);

            Assert.That(gem.Name, Is.EqualTo("Fiery Gem"));
            Assert.That(gem.ItemId, Is.EqualTo(878));
            Assert.That(gem.Color, Is.EqualTo(new Rgb(0xF6, 0xD2, 0x43)));
            Assert.That(gem.GlowClass, Is.EqualTo(1));
            Assert.That(gem.ItemTypeIds, Is.EqualTo(new[] { 1 }), "the item types the gem can be socketed into");
            Assert.That(EmittedJson("gems.json")[0].ToString(Formatting.None), Is.EqualTo(
                "{\"id\":1,\"name\":\"Fiery Gem\",\"itemId\":878,\"color\":\"#F6D243\",\"glowClass\":1,"
                + "\"itemTypeIds\":[1],\"bonus\":{\"minAttack\":{\"percent\":0.0,\"min\":4.0,\"max\":4.0},"
                + "\"maxAttack\":{\"percent\":0.0,\"min\":4.0,\"max\":4.0}}}"));
        }

        [Test]
        public void A_gem_fits_no_item_type_0()
        {
            Run(Converter(), "gems");

            var gem = EmittedTable<GemEntry>("gems.json").Single(entry => entry.Id == 17);

            Assert.That(gem.ItemTypeIds, Is.EqualTo(new[] { 14 }));
        }

        [TestCase(10, CharacterStat.Accuracy, 5f, TestName = "Added Accuracy gives accuracy")]
        [TestCase(14, CharacterStat.PhysicalResist, 3f, TestName = "Resist gives physical resist")]
        [TestCase(17, CharacterStat.Defense, 10f, TestName = "Defense gives defense")]
        [TestCase(20, CharacterStat.CriticalChance, 0.1f, TestName = "Critical hit-rate gives a critical chance fraction")]
        public void A_gem_hint_label_gives_a_stat_bonus_per_level(int gemId, CharacterStat stat, float perLevel)
        {
            Run(Converter(), "gems");

            var gem = EmittedTable<GemEntry>("gems.json").Single(entry => entry.Id == gemId);

            Assert.That(Bonuses(gem.Bonus), Is.EquivalentTo(new Dictionary<CharacterStat, Bonus>
            {
                [stat] = new(0f, perLevel, perLevel),
            }));
        }

        [Test]
        public void A_gem_whose_hint_is_not_a_level_formula_is_reported_and_emits_no_bonus()
        {
            Run(Converter(), "gems");

            var gem = EmittedTable<GemEntry>("gems.json").Single(entry => entry.Id == 40);

            Assert.That(gem.Name, Is.EqualTo("Key of Apollo"));
            Assert.That(gem.Bonus, Is.Empty);
            Assert.That(_log.Warnings, Has.Some.Contains("gem 40"));
        }

        [Test]
        public void The_item_type_table_names_the_types_a_bag_holds_and_no_ship_part_type()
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

        [Test]
        public void A_fairy_skill_emits_its_name_its_type_and_its_level()
        {
            Run(Converter(), "fairy-skills");

            var entries = EmittedTable<FairySkillEntry>("fairy-skills.json");

            Assert.That(entries, Has.Count.EqualTo(27));
            Assert.That(EmittedJson("fairy-skills.json")[0].ToString(Formatting.None),
                Is.EqualTo("{\"id\":1,\"name\":\"Novice Protection\",\"typeId\":1,\"level\":1}"));
            Assert.That(entries.Single(entry => entry.Id == 27).Name, Is.EqualTo("Advanced Cooking"));
            Assert.That(entries.Single(entry => entry.Id == 27).TypeId, Is.EqualTo(16));
            Assert.That(entries.Single(entry => entry.Id == 27).Level, Is.EqualTo(3));
        }
    }
}
