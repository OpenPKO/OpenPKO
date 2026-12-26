using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using OpenPKO.Client.Core;
using OpenPKO.Content;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Contracts.Tables.Quests;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Core
{
    public class TableReaderTests
    {
        private CountedContent _content;
        private TableReader _reader;

        [SetUp]
        public void SetUp()
        {
            _content = new CountedContent();

            _content.Add(MapTable.Path, """[{ "id": 1, "name": "garner", "mapPath": "maps/garner.map", "startPosition": { "x": 2202, "y": 2782 } }]""");
            _content.Add(AreaTable.Path, """[{ "id": 1, "name": "Argent City", "kind": "city" }]""");
            _content.Add(NpcTable.Path, """[{ "id": 2, "name": "Senna", "mapName": "Ascaron" }]""");
            _content.Add(QuestTable.Path, """[{ "id": 254, "name": "Sea Haven", "kind": "history" }]""");
            _content.Add(TipTable.Path, """[{ "id": 1, "text": "You can reset your Stats using Stat Reset." }]""");
            _content.Add(JobTable.Path, """[{ "id": 0, "name": "Newbie" }, { "id": 1, "name": "Swordsman" }]""");
            _content.Add(TerrainTable.Path, """[{ "id": 3, "texturePath": "textures/terrain/sand01.png", "editorCategory": 2 }]""");
            _content.Add(SceneObjectTable.Path, """[{ "id": 42, "kind": "model", "enablePointLights": true }]""");
            _content.Add(CharacterTable.Path,
                """
                [
                  { "id": 6, "name": "Weird Monster", "controlType": "monster",
                    "body": { "kind": "creature", "rigId": 9, "modelPath": "models/character/0055.glb" },
                    "size": { "height": 9.0, "radius": 0.2 },
                    "movement": { "terrain": "sea", "seaLevelOffset": 0.3, "rotatable": false, "liftable": true },
                    "portrait": null, "startingStats": null },
                  { "id": 1, "name": "Lance", "controlType": "player",
                    "body": { "kind": "player", "rigId": 1, "defaultItemIds": { "head": 2000, "leftHand": 1 } },
                    "portrait": { "angle": 30, "distance": 2.25, "height": 0.65 },
                    "startingStats": { "nextLevelExperience": 20 } },
                  { "id": 350, "name": "Defense Turret A",
                    "body": {
                      "kind": "tower", "rigId": 500, "partPaths": { "head": "models/machine/3000000001.glb" }
                    } }
                ]
                """);
            _content.Add(ItemTable.Path,
                """
                [
                  { "id": 464, "name": "Novice Tunic", "iconPath": "textures/icons/e0020.png", "typeId": 22,
                    "equipSlots": [2], "modelPaths": { "1": "models/character/0000610002.glb" },
                    "canTrade": true, "rarity": 7, "requiredJobIds": [1, 8], "requiredCharacterIds": [1, 3],
                    "occupiedSlots": [], "stats": { "hp": { "percent": 0.015, "min": 3, "max": 4 } },
                    "durability": { "min": 180.5, "max": 200 }, "maxSockets": 2, "maxStackSize": 1,
                    "forge": { "maxLevel": 3, "safeLevel": 7 }, "use": null,
                    "effects": [{ "trigger": "equipped", "effectId": 537, "dummy": 24 }] },
                  { "id": 231, "name": "Fairy of Luck", "iconPath": "textures/icons/n1651.png", "equipSlots": [16],
                    "modelPaths": {} }
                ]
                """);
            _content.Add(RigTable.Path,
                """
                [{
                  "id": 1,
                  "skeletonPath": "rigs/0000.glb",
                  "clips": [
                    { "name": "04_waiting2", "filePath": "animations/0000/04_waiting2.glb" },
                    { "name": "04_waiting2_two_hand_sword", "filePath": "animations/0000/04_waiting2_two_hand_sword.glb" }
                  ],
                  "actions": [
                    { "id": 4, "clip": "04_waiting2" },
                    { "id": 4, "stance": "twoHandSword", "clip": "04_waiting2_two_hand_sword" }
                  ]
                },
                {
                  "id": 500,
                  "clips": [ { "name": "01_waiting" } ],
                  "actions": [ { "id": 1, "clip": "01_waiting" }, { "id": 17, "clip": "01_waiting" } ]
                }]
                """);
            _content.Add(ShipTable.Path,
                """
                [{ "id": 12, "characterId": 301, "hullPartId": 2, "bowPartIds": [117, 118], "enginePartIds": [143],
                   "maximumStats": { "attack": 441, "speed": 575 } }]
                """);
            _content.Add(ShipPartTable.Path,
                """[{ "id": 143, "modelPath": "models/machine/2000010002.glb", "propellerPartIds": [23, 24] }]""");
            _content.Add(ItemTypeTable.Path, """[{ "id": 22, "name": "Body armor" }]""");
            _content.Add(ItemPrefixTable.Path, """[{ "id": 1, "name": "Mammoth" }]""");
            _content.Add(GemTable.Path,
                """
                [{ "id": 1, "name": "Fiery Gem", "itemId": 878, "color": "#F6D243", "glowClass": 1,
                   "itemTypeIds": [1, 22], "bonus": { "minAttack": { "percent": 0.0, "min": 4.0, "max": 4.0 } } }]
                """);

            _reader = new TableReader(_content);
        }

        [Test]
        public async Task A_table_is_read_the_first_time_it_is_asked_for()
        {
            var characters = await _reader.ReadCharacters();

            Assert.That(characters.TryGetById(6, out var entry), Is.True);
            Assert.That(entry.Name, Is.EqualTo("Weird Monster"));
            Assert.That(entry.Body, Is.TypeOf<CreatureBody>());
            Assert.That(entry.Body.RigId, Is.EqualTo(9));
            Assert.That(((CreatureBody)entry.Body).ModelPath, Is.EqualTo("models/character/0055.glb"));
            Assert.That(entry.Size.Height, Is.EqualTo(9f));
            Assert.That(entry.Size.Radius, Is.EqualTo(0.2f));
        }

        [Test]
        public async Task A_table_asked_for_again_is_the_one_already_read()
        {
            var first = await _reader.ReadMaps();
            var second = await _reader.ReadMaps();

            Assert.That(second, Is.SameAs(first));
            Assert.That(_content.Reads, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task A_table_asked_for_twice_while_it_is_read_is_read_once()
        {
            _content.Gate = new TaskCompletionSource();

            var first = _reader.ReadMaps();
            var second = _reader.ReadMaps();

            _content.Gate.SetResult();

            Assert.That(await second, Is.SameAs(await first));
            Assert.That(_content.Reads, Has.Count.EqualTo(1));
        }

        [Test]
        public void A_table_is_read_off_the_main_thread_and_handed_to_the_caller_on_the_main_thread()
        {
            using var mainThread = new MainThread();
            var callerThreadId = 0;

            mainThread.Run(async () =>
            {
                await _reader.ReadCharacters();

                callerThreadId = Environment.CurrentManagedThreadId;
            });

            Assert.That(_content.ReadThreadIds, Is.Not.Empty);
            Assert.That(_content.ReadThreadIds, Has.None.EqualTo(mainThread.ThreadId));
            Assert.That(callerThreadId, Is.EqualTo(mainThread.ThreadId));
        }

        [Test]
        public void A_table_that_failed_to_read_fails_again_with_no_new_read()
        {
            var content = new CountedContent();
            var reader = new TableReader(content);

            Assert.ThrowsAsync<KeyNotFoundException>(() => reader.ReadMaps());
            Assert.ThrowsAsync<KeyNotFoundException>(() => reader.ReadMaps());
            Assert.That(content.Reads, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task Asking_for_one_table_leaves_the_rest_unread()
        {
            await _reader.ReadTerrains();

            Assert.That(_content.Reads, Is.EqualTo(new[] { TerrainTable.Path }));
        }

        [Test]
        public async Task Every_kind_of_table_is_read_through_the_same_reader()
        {
            Assert.That((await _reader.ReadMaps())[1].Name, Is.EqualTo("garner"));
            Assert.That((await _reader.ReadAreas())[1].Name, Is.EqualTo("Argent City"));
            Assert.That((await _reader.ReadAreas())[1].Kind, Is.EqualTo(AreaKind.City));
            Assert.That((await _reader.ReadMaps())[1].StartPosition, Is.EqualTo(new Float2(2202f, 2782f)));
            Assert.That((await _reader.ReadNpcs())[2].MapName, Is.EqualTo("Ascaron"));
            Assert.That((await _reader.ReadQuests())[254].Kind, Is.EqualTo(QuestKind.History));
            Assert.That((await _reader.ReadTips())[1].Text, Is.EqualTo("You can reset your Stats using Stat Reset."));
            Assert.That((await _reader.ReadTerrains())[3].TexturePath, Is.EqualTo("textures/terrain/sand01.png"));
            Assert.That((await _reader.ReadTerrains())[3].EditorCategory, Is.EqualTo(2));
            Assert.That((await _reader.ReadSceneObjects())[42].Kind, Is.EqualTo(SceneObjectKind.Model));
            Assert.That((await _reader.ReadSceneObjects())[42].EnablePointLights, Is.True);
            Assert.That((await _reader.ReadCharacters())[6].Name, Is.EqualTo("Weird Monster"));
            Assert.That((await _reader.ReadItems())[464].EquipSlots, Is.EqualTo(new[] { 2 }));
            Assert.That((await _reader.ReadItems())[231].Name, Is.EqualTo("Fairy of Luck"));
            Assert.That((await _reader.ReadItems())[231].IconPath, Is.EqualTo("textures/icons/n1651.png"));
            Assert.That((await _reader.ReadJobs())[1].Name, Is.EqualTo("Swordsman"));
            Assert.That((await _reader.ReadShips())[12].HullPartId, Is.EqualTo(2));
            Assert.That((await _reader.ReadShips())[12].CharacterId, Is.EqualTo(301));
            Assert.That((await _reader.ReadShips())[12].BowPartIds, Is.EqualTo(new[] { 117, 118 }));
            Assert.That((await _reader.ReadShips())[12].CannonPartIds, Is.Empty);
            Assert.That((await _reader.ReadShips())[12].MaximumStats.Speed, Is.EqualTo(575));
            Assert.That((await _reader.ReadShipParts())[143].PropellerPartIds, Is.EqualTo(new[] { 23, 24 }));
            Assert.That((await _reader.ReadItemTypes())[22].Name, Is.EqualTo("Body armor"));
            Assert.That((await _reader.ReadItemPrefixes())[1].Name, Is.EqualTo("Mammoth"));
            Assert.That((await _reader.ReadGems())[1].Color, Is.EqualTo(new Rgb(246, 210, 67)));
            Assert.That((await _reader.ReadGems())[1].ItemTypeIds, Is.EqualTo(new[] { 1, 22 }));
        }

        [Test]
        public async Task The_multi_word_tables_are_read_from_their_kebab_case_files()
        {
            await _reader.ReadItemTypes();
            await _reader.ReadItemPrefixes();
            await _reader.ReadSceneObjects();
            await _reader.ReadShipParts();

            Assert.That(_content.Reads, Is.EqualTo(new[]
            {
                "tables/item-types.json", "tables/item-prefixes.json", "tables/scene-objects.json",
                "tables/ship-parts.json",
            }));
        }

        [Test]
        public async Task An_item_reads_its_requirements_stats_wear_and_forge_levels()
        {
            var item = (await _reader.ReadItems())[464];

            Assert.That(item.TypeId, Is.EqualTo(22));
            Assert.That(item.CanTrade, Is.True);
            Assert.That(item.Rarity, Is.EqualTo(7));
            Assert.That(item.RequiredJobIds, Is.EqualTo(new[] { 1, 8 }));
            Assert.That(item.RequiredCharacterIds, Is.EqualTo(new[] { 1, 3 }));
            Assert.That(item.Stats[CharacterStat.Hp].Percent, Is.EqualTo(0.015f));
            Assert.That((item.Durability.Min, item.Durability.Max), Is.EqualTo((180.5f, 200f)));
            Assert.That(item.Energy, Is.Null);
            Assert.That((item.MaxSockets, item.MaxStackSize), Is.EqualTo((2, 1)));
            Assert.That((item.Forge.MaxLevel, item.Forge.SafeLevel), Is.EqualTo((3, 7)));
            Assert.That(item.Use, Is.Null);
            Assert.That(item.Effects.Single().Trigger, Is.EqualTo(ItemEffectTrigger.Equipped));
        }

        [Test]
        public async Task A_job_index_with_no_entry_reads_as_the_name_of_job_zero()
        {
            var jobs = await _reader.ReadJobs();

            Assert.That(jobs.NameOf(1), Is.EqualTo("Swordsman"));
            Assert.That(jobs.NameOf(19), Is.EqualTo("Newbie"));
            Assert.That(jobs.NameOf(-1), Is.EqualTo("Newbie"));
        }

        [Test]
        public async Task A_character_reads_its_groups_its_slot_objects_and_its_empty_groups_as_null()
        {
            var characters = await _reader.ReadCharacters();

            Assert.That(characters[6].ControlType, Is.EqualTo(ControlType.Monster));
            Assert.That(characters[6].Movement.Terrain, Is.EqualTo(MovementTerrain.Sea));
            Assert.That(characters[6].Movement.SeaLevelOffset, Is.EqualTo(0.3f));
            Assert.That(characters[6].Portrait, Is.Null);
            Assert.That(characters[6].StartingStats, Is.Null);
            Assert.That(((PlayerBody)characters[1].Body).DefaultItemIds, Is.EqualTo(
                new Dictionary<EquipmentSlot, int> { [EquipmentSlot.Head] = 2000, [EquipmentSlot.LeftHand] = 1 }));
            Assert.That(characters[1].Portrait.Distance, Is.EqualTo(2.25f));
            Assert.That(characters[1].StartingStats.NextLevelExperience, Is.EqualTo(20));
            Assert.That(((TowerBody)characters[350].Body).PartPaths, Is.EqualTo(
                new Dictionary<TowerSlot, string> { [TowerSlot.Head] = "models/machine/3000000001.glb" }));
        }

        [Test]
        public async Task A_content_pack_with_no_tip_table_reads_as_no_tips()
        {
            var reader = new TableReader(new CountedContent());

            Assert.That(await reader.ReadTips(), Is.Empty);
        }

        [Test]
        public async Task A_content_pack_with_no_quest_table_reads_as_no_quests()
        {
            var reader = new TableReader(new CountedContent());

            Assert.That(await reader.ReadQuests(), Is.Empty);
        }

        [Test]
        public async Task A_content_pack_with_no_npc_table_reads_as_no_npcs()
        {
            var reader = new TableReader(new CountedContent());

            Assert.That(await reader.ReadNpcs(), Is.Empty);
        }

        [Test]
        public async Task A_tower_rig_resolves_an_action_to_a_clip_in_the_part_that_plays_it()
        {
            var clip = (await _reader.ReadRigs())[500].FindClip(17, Stance.Fists);

            Assert.That(clip.Name, Is.EqualTo("01_waiting"));
            Assert.That(clip.FilePath, Is.Null, "the clip plays from the body glb");
            Assert.That(clip.Animation, Is.Null, "the clip plays the animation of its name");
        }

        [Test]
        public async Task A_worn_item_carries_a_model_only_for_the_rigs_it_has_a_mesh_for()
        {
            var items = await _reader.ReadItems();

            Assert.That(items[464].ModelPaths,
                Is.EqualTo(new Dictionary<int, string> { [1] = "models/character/0000610002.glb" }));
            Assert.That(items[464].ModelPathFor(1), Is.EqualTo("models/character/0000610002.glb"));
            Assert.That(items[231].ModelPaths, Is.Empty);
        }

        [Test]
        public async Task A_rig_resolves_an_action_through_its_table_rows()
        {
            var rig = (await _reader.ReadRigs())[1];

            Assert.That(rig.SkeletonPath, Is.EqualTo("rigs/0000.glb"));
            Assert.That(rig.FindClip(4, Stance.TwoHandSword).Name, Is.EqualTo("04_waiting2_two_hand_sword"));
            Assert.That(rig.FindClip(4, Stance.Bow).Name, Is.EqualTo("04_waiting2"),
                "a row with no stance plays for any stance");
        }

        private class CountedContent : IContentSource
        {
            private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();

            public List<string> Reads { get; } = new List<string>();

            public ConcurrentBag<int> ReadThreadIds { get; } = new ConcurrentBag<int>();

            public TaskCompletionSource Gate { get; set; }

            public void Add(string path, string json)
            {
                _files[path] = Encoding.UTF8.GetBytes(json);
            }

            public async Task<byte[]> Read(string path)
            {
                Reads.Add(path);
                ReadThreadIds.Add(Environment.CurrentManagedThreadId);

                if (Gate != null)
                {
                    await Gate.Task;
                }

                return _files[path];
            }

            public Stream Open(string path)
            {
                throw new NotSupportedException();
            }

            public bool Exists(string path)
            {
                return _files.ContainsKey(path);
            }

            public IEnumerable<string> List(string prefix)
            {
                return _files.Keys.Where(path => path.StartsWith(prefix));
            }
        }

        private class MainThread : SynchronizationContext, IDisposable
        {
            private readonly BlockingCollection<Action> _work = new BlockingCollection<Action>();

            private readonly Thread _thread;

            public MainThread()
            {
                _thread = new Thread(() =>
                {
                    SetSynchronizationContext(this);

                    foreach (var work in _work.GetConsumingEnumerable())
                    {
                        work();
                    }
                });

                _thread.Start();
            }

            public int ThreadId => _thread.ManagedThreadId;

            public void Run(Func<Task> work)
            {
                var completion = new TaskCompletionSource();

                Post(async _ =>
                {
                    try
                    {
                        await work();

                        completion.SetResult();
                    }
                    catch (Exception exception)
                    {
                        completion.SetException(exception);
                    }
                }, null);

                completion.Task.GetAwaiter().GetResult();
            }

            public override void Post(SendOrPostCallback callback, object state)
            {
                _work.Add(() => callback(state));
            }

            public void Dispose()
            {
                _work.CompleteAdding();
                _thread.Join();
                _work.Dispose();
            }
        }
    }
}
