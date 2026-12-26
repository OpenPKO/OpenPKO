using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPKO.Contracts;
using OpenPKO.Logging;
using OpenPKO.Legacy.Tables;
using OpenPKO.Legacy.Tables.Custom;
using OpenPKO.Legacy.Tables.Records;
using ShipSlot = OpenPKO.Contracts.Tables.Characters.Bodies.ShipSlot;
using ShipSlots = OpenPKO.Contracts.Tables.Characters.Bodies.ShipSlots;
using TowerSlots = OpenPKO.Contracts.Tables.Characters.Bodies.TowerSlots;

namespace OpenPKO.Conversion.Pipeline
{
    /// <summary>
    /// The client tables the pipeline resolves units from, read once per run
    /// and only when a converter asks.
    /// </summary>
    public class ClientTables
    {
        private const string NoModule = "0";

        private const int NoSound = -1;

        private static readonly IReadOnlyCollection<int> NoBodyTypes = Array.Empty<int>();

        private static readonly EquipmentSlot[] PartSlots =
        [
            EquipmentSlot.Head, EquipmentSlot.Face, EquipmentSlot.Body, EquipmentSlot.Gloves, EquipmentSlot.Shoes,
            EquipmentSlot.LeftHand, EquipmentSlot.RightHand,
        ];

        private readonly Lazy<Table<CharacterInfoRecord>> _characters;
        private readonly Lazy<Table<ItemInfoRecord>> _items;
        private readonly Lazy<Table<SceneObjectInfoRecord>> _sceneObjects;
        private readonly Lazy<CharacterActionTable> _actions;
        private readonly Lazy<Table<TerrainInfoRecord>> _terrain;
        private readonly Lazy<Table<MapInfoRecord>> _maps;
        private readonly Lazy<Table<ShipInfoRecord>> _ships;
        private readonly Lazy<Table<ShipItemInfoRecord>> _shipParts;
        private readonly Lazy<Table<AreaRecord>> _areas;
        private readonly Lazy<TipsList> _tips;
        private readonly Lazy<NameFilterScript> _nameFilter;
        private readonly Lazy<ClientAttributeScript> _clientAttributes;
        private readonly Lazy<Table<StoneInfoRecord>> _stones;
        private readonly Lazy<Table<ItemPreRecord>> _itemPrefixes;
        private readonly Lazy<GemHintScript> _gemHints;
        private readonly Lazy<Table<MusicInfoRecord>> _music;
        private readonly Lazy<Table<NpcListRecord>> _npcs;
        private readonly Lazy<Table<MonsterInfoRecord>> _spawnAreas;
        private readonly Lazy<Table<MonsterListRecord>> _monsterList;
        private readonly Lazy<MissionInfoScript> _questNames;
        private readonly Lazy<Table<ObjectEventRecord>> _sceneEvents;
        private readonly Lazy<Table<SceneEffectInfoRecord>> _effects;
        private readonly Lazy<Table<ItemRefineInfoRecord>> _refines;
        private readonly Lazy<Table<ItemRefineEffectInfoRecord>> _refineEffects;
        private readonly Lazy<ItemLitTable> _itemLights;
        private readonly Lazy<Table<MagicSingleInfoRecord>> _projectiles;
        private readonly Lazy<Table<MagicGroupInfoRecord>> _projectileGroups;
        private readonly Lazy<Table<SkillInfoRecord>> _skills;
        private readonly Lazy<Table<SkillEffectRecord>> _skillStates;
        private readonly Lazy<Table<ElfSkillInfoRecord>> _fairySkills;
        private readonly Lazy<AnimLightTable> _lightAnimations;
        private readonly Lazy<Table<MountInfoRecord>> _mounts;
        private readonly Lazy<Dictionary<string, SortedSet<int>>> _bodyTypesByModule;
        private readonly Lazy<HashSet<string>> _faceModules;

        public ClientTables(ConversionSettings settings)
        {
            _characters = Deferred(() => ReadTable<CharacterInfoRecord>(settings.Source.Table("characterinfo.txt")));
            _items = Deferred(() => ReadTable<ItemInfoRecord>(settings.Source.Table("iteminfo.txt")));
            _sceneObjects = Deferred(() => ReadTable<SceneObjectInfoRecord>(settings.Source.Table("sceneobjinfo.txt")));
            _actions = Deferred(() => Read(settings.Source.CharacterAction, CharacterActionTable.Read));
            _terrain = Deferred(() => ReadTable<TerrainInfoRecord>(settings.Source.Table("terraininfo.txt")));
            _maps = Deferred(() => ReadTable<MapInfoRecord>(settings.Source.Table("mapinfo.txt")));
            _ships = Deferred(() => ReadTable<ShipInfoRecord>(settings.Source.Table("shipinfo.txt")));
            _shipParts = Deferred(() => ReadTable<ShipItemInfoRecord>(settings.Source.Table("shipiteminfo.txt")));
            _areas = Deferred(() => ReadTable<AreaRecord>(settings.Source.Table("areaset.txt")));
            _tips = Deferred(() => Read(settings.Source.Tips, TipsList.Read));
            _nameFilter = Deferred(() => Read(settings.Source.NameFilter, NameFilterScript.Read));
            _clientAttributes = Deferred(() => Read(settings.Source.ClientAttributes, ClientAttributeScript.Read));
            _stones = Deferred(() => ReadTable<StoneInfoRecord>(settings.Source.Table("stoneinfo.txt")));
            _itemPrefixes = Deferred(() => ReadTable<ItemPreRecord>(settings.Source.Table("itempre.txt")));
            _gemHints = Deferred(() => Read(settings.Source.GemHints, GemHintScript.Read));
            _music = Deferred(() => ReadTable<MusicInfoRecord>(settings.Source.Table("musicinfo.txt")));
            _npcs = Deferred(() => ReadTable<NpcListRecord>(settings.Source.Table("npclist.txt")));
            _spawnAreas = Deferred(() => ReadTable<MonsterInfoRecord>(settings.Source.Table("monsterinfo.txt")));
            _monsterList = Deferred(() => ReadTable<MonsterListRecord>(settings.Source.Table("monsterlist.txt")));
            _questNames = Deferred(() => Read(settings.Source.QuestNames, MissionInfoScript.Read));
            _sceneEvents = Deferred(() => ReadTable<ObjectEventRecord>(settings.Source.Table("objevent.txt")));
            _effects = Deferred(() => ReadTable<SceneEffectInfoRecord>(settings.Source.Table("sceneffectinfo.txt")));
            _refines = Deferred(() => ReadTable<ItemRefineInfoRecord>(settings.Source.Table("itemrefineinfo.txt")));
            _refineEffects = Deferred(() =>
                ReadTable<ItemRefineEffectInfoRecord>(settings.Source.Table("itemrefineeffectinfo.txt")));
            _itemLights = Deferred(() => Read(settings.Source.ItemLights, ItemLitTable.Read));
            _projectiles = Deferred(() =>
                ReadTable<MagicSingleInfoRecord>(settings.Source.Table("magicsingleinfo.txt")));
            _projectileGroups = Deferred(() =>
                ReadTable<MagicGroupInfoRecord>(settings.Source.Table("magicgroupinfo.txt")));
            _skills = Deferred(() => ReadTable<SkillInfoRecord>(settings.Source.Table("skillinfo.txt")));
            _skillStates = Deferred(() => ReadTable<SkillEffectRecord>(settings.Source.Table("skilleff.txt")));
            _fairySkills = Deferred(() => ReadTable<ElfSkillInfoRecord>(settings.Source.Table("elfskillinfo.txt")));
            _lightAnimations = Deferred(() => Read(settings.Source.LightAnimations, AnimLightTable.Read));
            _mounts = Deferred(() => ReadTable<MountInfoRecord>(settings.Source.Table("mountinfo.txt")));
            _bodyTypesByModule = Deferred(IndexBodyTypesByModule);
            _faceModules = Deferred(CollectFaceModules);
        }

        public ClientTables(Table<CharacterInfoRecord> characters, Table<ItemInfoRecord> items,
            Table<SceneObjectInfoRecord> sceneObjects, CharacterActionTable actions,
            Table<TerrainInfoRecord> terrain = null, Table<MapInfoRecord> maps = null,
            Table<ShipInfoRecord> ships = null, Table<ShipItemInfoRecord> shipParts = null,
            Table<AreaRecord> areas = null, TipsList tips = null, ClientAttributeScript clientAttributes = null,
            Table<StoneInfoRecord> stones = null, Table<ItemPreRecord> itemPrefixes = null,
            GemHintScript gemHints = null, Table<MusicInfoRecord> music = null,
            Table<NpcListRecord> npcs = null, MissionInfoScript quests = null,
            Table<ObjectEventRecord> sceneEvents = null,
            Table<SceneEffectInfoRecord> effects = null, Table<ItemRefineInfoRecord> refines = null,
            Table<ItemRefineEffectInfoRecord> refineEffects = null, ItemLitTable itemLights = null,
            Table<MagicSingleInfoRecord> projectiles = null, Table<MagicGroupInfoRecord> projectileGroups = null,
            Table<SkillInfoRecord> skills = null, AnimLightTable lightAnimations = null,
            Table<MonsterInfoRecord> spawnAreas = null, Table<MonsterListRecord> monsterList = null,
            Table<SkillEffectRecord> skillStates = null, Table<ElfSkillInfoRecord> fairySkills = null,
            Table<MountInfoRecord> mounts = null, NameFilterScript nameFilter = null)
        {
            _characters = Ready(characters);
            _items = Ready(items);
            _sceneObjects = Ready(sceneObjects);
            _actions = Ready(actions);
            _terrain = Ready(terrain);
            _maps = Ready(maps);
            _ships = Ready(ships);
            _shipParts = Ready(shipParts);
            _areas = Ready(areas);
            _tips = Ready(tips);
            _nameFilter = Ready(nameFilter);
            _clientAttributes = Ready(clientAttributes);
            _stones = Ready(stones);
            _itemPrefixes = Ready(itemPrefixes);
            _gemHints = Ready(gemHints);
            _music = Ready(music);
            _npcs = Ready(npcs);
            _spawnAreas = Ready(spawnAreas);
            _monsterList = Ready(monsterList);
            _questNames = Ready(quests);
            _sceneEvents = Ready(sceneEvents);
            _effects = Ready(effects);
            _refines = Ready(refines);
            _refineEffects = Ready(refineEffects);
            _itemLights = Ready(itemLights);
            _projectiles = Ready(projectiles);
            _projectileGroups = Ready(projectileGroups);
            _skills = Ready(skills);
            _skillStates = Ready(skillStates);
            _fairySkills = Ready(fairySkills);
            _lightAnimations = Ready(lightAnimations);
            _mounts = Ready(mounts);
            _bodyTypesByModule = Deferred(IndexBodyTypesByModule);
            _faceModules = Deferred(CollectFaceModules);
        }

        public Table<CharacterInfoRecord> Characters => _characters.Value;

        public Table<ItemInfoRecord> Items => _items.Value;

        public Table<SceneObjectInfoRecord> SceneObjects => _sceneObjects.Value;

        public CharacterActionTable Actions => _actions.Value;

        public Table<TerrainInfoRecord> Terrain => _terrain.Value;

        public Table<MapInfoRecord> Maps => _maps.Value;

        public Table<ShipInfoRecord> Ships => _ships.Value;

        public Table<ShipItemInfoRecord> ShipParts => _shipParts.Value;

        public Table<AreaRecord> Areas => _areas.Value;

        public TipsList Tips => _tips.Value;

        public NameFilterScript NameFilter => _nameFilter.Value;

        public ClientAttributeScript ClientAttributes => _clientAttributes.Value;

        public Table<StoneInfoRecord> Stones => _stones.Value;

        public Table<ItemPreRecord> ItemPrefixes => _itemPrefixes.Value;

        public GemHintScript GemHints => _gemHints.Value;

        public Table<MusicInfoRecord> Music => _music.Value;
        public Table<NpcListRecord> Npcs => _npcs.Value;

        public Table<MonsterInfoRecord> SpawnAreas => _spawnAreas.Value;

        public Table<MonsterListRecord> MonsterList => _monsterList.Value;

        public MissionInfoScript QuestNames => _questNames.Value;

        public Table<ObjectEventRecord> SceneEvents => _sceneEvents.Value;
        public Table<SceneEffectInfoRecord> Effects => _effects.Value;

        public Table<ItemRefineInfoRecord> Refines => _refines.Value;

        public Table<ItemRefineEffectInfoRecord> RefineEffects => _refineEffects.Value;

        public ItemLitTable ItemLights => _itemLights.Value;

        public Table<MagicSingleInfoRecord> Projectiles => _projectiles.Value;

        public Table<MagicGroupInfoRecord> ProjectileGroups => _projectileGroups.Value;

        public Table<SkillInfoRecord> Skills => _skills.Value;

        public Table<SkillEffectRecord> SkillStates => _skillStates.Value;

        public Table<ElfSkillInfoRecord> FairySkills => _fairySkills.Value;

        public AnimLightTable LightAnimations => _lightAnimations.Value;

        public Table<MountInfoRecord> Mounts => _mounts.Value;

        public string FindSoundPath(int soundId)
        {
            return soundId != NoSound && Music != null && Music.TryGetById(soundId, out var sound)
                ? sound.Name
                : null;
        }

        public IReadOnlyList<CharacterInfoRecord> CharactersOn(int model)
        {
            return Characters != null
                ? Characters.Where(record => record.Model == model).ToList()
                : Array.Empty<CharacterInfoRecord>();
        }

        public IReadOnlyCollection<int> FindBodyTypesWearing(string module)
        {
            return _bodyTypesByModule.Value.TryGetValue(module, out var bodyTypes) ? bodyTypes : NoBodyTypes;
        }

        public bool IsFaceModule(string module)
        {
            return _faceModules.Value.Contains(module);
        }

        public static Dictionary<EquipmentSlot, int> SelectDefaultItemIds(CharacterInfoRecord row)
        {
            return PartSlots
                .Zip(row.Parts ?? [], (slot, itemId) => new DefaultItem(slot, itemId))
                .Where(item => item.ItemId != 0)
                .ToDictionary(item => item.Slot, item => item.ItemId);
        }

        public string[] SelectMachineModules(CharacterInfoRecord row)
        {
            return row.ModalType == CharacterModalType.Boat ? SelectDefaultShipModules(row) : SelectTowerModules(row);
        }

        public IEnumerable<(int Slot, string Module)> SelectShipModules(CharacterInfoRecord row)
        {
            foreach (var ship in Ships?.Where(ship => ship.CharacterId == row.Id) ?? [])
            {
                yield return ((int)ShipSlot.Hull, FindShipModule(ship.HullId));

                foreach (var engineId in ship.EngineOptions ?? [])
                {
                    yield return ((int)ShipSlot.Engine, FindShipModule(engineId));

                    var propellers = FindShipPart(engineId)?.Motors ?? [];

                    for (var propeller = 0; propeller < propellers.Length; propeller++)
                    {
                        yield return ((int)ShipSlot.Propeller1 + propeller, FindShipModule(propellers[propeller]));
                    }
                }

                foreach (var bowId in ship.HeadOptions ?? [])
                {
                    yield return ((int)ShipSlot.Bow, FindShipModule(bowId));
                }
            }
        }

        public static string FindShipModule(ShipItemInfoRecord part)
        {
            return part?.ModelId > 0 ? $"{part.ModelId:D10}" : null;
        }

        private string FindShipModule(int partId)
        {
            return FindShipModule(FindShipPart(partId));
        }

        private ShipItemInfoRecord FindShipPart(int partId)
        {
            return ShipParts != null && ShipParts.TryGetById(partId, out var part) ? part : null;
        }

        private string[] SelectTowerModules(CharacterInfoRecord row)
        {
            var modules = new string[TowerSlots.Count];

            for (var slot = 0; slot < modules.Length; slot++)
            {
                modules[slot] = FindModelModule(FindMachineItem(row, slot));
            }

            return modules;
        }

        private string[] SelectDefaultShipModules(CharacterInfoRecord row)
        {
            var modules = new string[ShipSlots.Count];
            var hull = FindMachineItem(row, (int)ShipSlot.Hull);
            var engine = FindMachineItem(row, (int)ShipSlot.Engine);

            modules[(int)ShipSlot.Hull] = FindModelModule(hull);
            modules[(int)ShipSlot.Bow] = FindModelModule(FindMachineItem(row, (int)ShipSlot.Bow));
            modules[(int)ShipSlot.Engine] = FindModelModule(engine);
            modules[(int)ShipSlot.Flag] = FindModelModule(FindItem(row, hull?.ShipFlag ?? 0));

            for (var propeller = 0; propeller < ShipSlots.PropellerCount; propeller++)
            {
                var itemId = int.TryParse(engine?.Modules?.ElementAtOrDefault(propeller + 1), out var id) ? id : 0;

                modules[(int)ShipSlot.Propeller1 + propeller] = FindModelModule(FindItem(row, itemId));
            }

            return modules;
        }

        public int SelectRigId(CharacterInfoRecord row)
        {
            if (row.ModalType is not (CharacterModalType.MainCharacter or CharacterModalType.Other))
            {
                return row.ActionId;
            }

            return CharactersOn(row.Model).First(other => other.ModalType == row.ModalType).ActionId;
        }

        public Dictionary<int, int> SelectPlayerRigIds()
        {
            return (Characters ?? Enumerable.Empty<CharacterInfoRecord>())
                .Where(row => row.ModalType == CharacterModalType.MainCharacter)
                .DistinctBy(row => row.Model)
                .ToDictionary(row => row.Model, SelectRigId);
        }

        public CharacterAction[] ActionsFor(int actionSetId)
        {
            if (Actions == null)
            {
                return null;
            }

            Actions.TryGetActions(actionSetId, out var actions);

            return actions;
        }

        private static string FindModelModule(ItemInfoRecord item)
        {
            return item?.Modules?.FirstOrDefault() is { } module && module != NoModule ? module : null;
        }

        private ItemInfoRecord FindMachineItem(CharacterInfoRecord row, int slot)
        {
            return FindItem(row, row.Parts?.ElementAtOrDefault(slot) ?? 0);
        }

        private ItemInfoRecord FindItem(CharacterInfoRecord row, int itemId)
        {
            if (itemId == 0)
            {
                return null;
            }

            if (Items != null && Items.TryGetById(itemId, out var item))
            {
                return item;
            }

            Log.Warning($"characterinfo {row.Id}: unknown item {itemId}");

            return null;
        }

        private Dictionary<string, SortedSet<int>> IndexBodyTypesByModule()
        {
            var index = new Dictionary<string, SortedSet<int>>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in Items?.Where(item => ItemModules.IsWearable(item.Type)) ?? [])
            {
                for (var bodyType = 0; bodyType < ItemConverter.Models; bodyType++)
                {
                    if (!ItemModules.CanEquip(item, bodyType) || !ItemModules.TryGetModule(item, bodyType, out var module))
                    {
                        continue;
                    }

                    if (!index.TryGetValue(module, out var bodyTypes))
                    {
                        bodyTypes = new SortedSet<int>();
                        index[module] = bodyTypes;
                    }

                    bodyTypes.Add(bodyType);
                }
            }

            return index;
        }

        private HashSet<string> CollectFaceModules()
        {
            var modules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in Items?.Where(item => item.Type == ItemType.Face) ?? [])
            {
                for (var bodyType = 0; bodyType < ItemConverter.Models; bodyType++)
                {
                    if (ItemModules.TryGetModule(item, bodyType, out var module))
                    {
                        modules.Add(module);
                    }
                }
            }

            return modules;
        }

        private static Lazy<T> Deferred<T>(Func<T> read) => new Lazy<T>(read);

        private static Lazy<T> Ready<T>(T table) => new Lazy<T>(() => table);

        private static Table<T> ReadTable<T>(string path) where T : TableRecord
        {
            return Read(path, TableFile.Read<T>);
        }

        private static T Read<T>(string path, Func<Stream, T> read) where T : class
        {
            if (!File.Exists(path))
            {
                Log.Warning($"missing '{path}'");

                return null;
            }

            using var stream = File.OpenRead(path);

            return read(stream);
        }

        private record DefaultItem(EquipmentSlot Slot, int ItemId);
    }
}
