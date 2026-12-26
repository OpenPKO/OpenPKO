using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using OpenPKO.Content;
using OpenPKO.Contracts.Tables;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Quests;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Core;

public class TableReader(IContentSource contentSource)
{
    private readonly TableFormat _format = new TableFormat();

    private readonly Dictionary<string, object> _reads = new Dictionary<string, object>();

    public Task<SceneObjectTable> ReadSceneObjects(CancellationToken cancellationToken = default)
    {
        return Resolve<SceneObjectEntry, SceneObjectTable>(SceneObjectTable.Path,
            entries => new SceneObjectTable(entries), cancellationToken);
    }

    public Task<TerrainTable> ReadTerrains(CancellationToken cancellationToken = default)
    {
        return Resolve<TerrainEntry, TerrainTable>(TerrainTable.Path,
            entries => new TerrainTable(entries), cancellationToken);
    }

    public Task<MapTable> ReadMaps(CancellationToken cancellationToken = default)
    {
        return Resolve<MapEntry, MapTable>(MapTable.Path,
            entries => new MapTable(entries), cancellationToken);
    }

    public Task<AreaTable> ReadAreas(CancellationToken cancellationToken = default)
    {
        return Resolve<AreaEntry, AreaTable>(AreaTable.Path,
            entries => new AreaTable(entries), cancellationToken);
    }

    public Task<NpcTable> ReadNpcs(CancellationToken cancellationToken = default)
    {
        return Resolve<NpcEntry, NpcTable>(NpcTable.Path,
            entries => new NpcTable(entries), cancellationToken, isOptional: true);
    }

    public Task<MonsterListTable> ReadMonsterList(CancellationToken cancellationToken = default)
    {
        return Resolve<MonsterListEntry, MonsterListTable>(MonsterListTable.Path,
            entries => new MonsterListTable(entries), cancellationToken, isOptional: true);
    }

    public Task<SpawnAreaTable> ReadSpawnAreas(CancellationToken cancellationToken = default)
    {
        return Resolve<SpawnAreaEntry, SpawnAreaTable>(SpawnAreaTable.Path,
            entries => new SpawnAreaTable(entries), cancellationToken, isOptional: true);
    }

    public Task<QuestTable> ReadQuests(CancellationToken cancellationToken = default)
    {
        return Resolve<QuestEntry, QuestTable>(QuestTable.Path,
            entries => new QuestTable(entries), cancellationToken, isOptional: true);
    }

    public Task<TipTable> ReadTips(CancellationToken cancellationToken = default)
    {
        return Resolve<TipEntry, TipTable>(TipTable.Path,
            entries => new TipTable(entries), cancellationToken, isOptional: true);
    }

    public Task<NameFilterTable> ReadNameFilter(CancellationToken cancellationToken = default)
    {
        return Resolve<NameFilterEntry, NameFilterTable>(NameFilterTable.Path,
            entries => new NameFilterTable(entries), cancellationToken, isOptional: true);
    }

    public Task<SceneEventTable> ReadSceneEvents(CancellationToken cancellationToken = default)
    {
        return Resolve<SceneEventEntry, SceneEventTable>(SceneEventTable.Path,
            entries => new SceneEventTable(entries), cancellationToken, isOptional: true);
    }

    public Task<CharacterTable> ReadCharacters(CancellationToken cancellationToken = default)
    {
        return Resolve<CharacterEntry, CharacterTable>(CharacterTable.Path,
            entries => new CharacterTable(entries), cancellationToken);
    }

    public Task<JobTable> ReadJobs(CancellationToken cancellationToken = default)
    {
        return Resolve<JobEntry, JobTable>(JobTable.Path,
            entries => new JobTable(entries), cancellationToken);
    }

    public Task<ItemTable> ReadItems(CancellationToken cancellationToken = default)
    {
        return Resolve<ItemEntry, ItemTable>(ItemTable.Path,
            entries => new ItemTable(entries), cancellationToken);
    }

    public Task<ItemTypeTable> ReadItemTypes(CancellationToken cancellationToken = default)
    {
        return Resolve<ItemTypeEntry, ItemTypeTable>(ItemTypeTable.Path,
            entries => new ItemTypeTable(entries), cancellationToken);
    }

    public Task<ItemPrefixTable> ReadItemPrefixes(CancellationToken cancellationToken = default)
    {
        return Resolve<ItemPrefixEntry, ItemPrefixTable>(ItemPrefixTable.Path,
            entries => new ItemPrefixTable(entries), cancellationToken);
    }

    public Task<GemTable> ReadGems(CancellationToken cancellationToken = default)
    {
        return Resolve<GemEntry, GemTable>(GemTable.Path,
            entries => new GemTable(entries), cancellationToken);
    }

    public Task<FairySkillTable> ReadFairySkills(CancellationToken cancellationToken = default)
    {
        return Resolve<FairySkillEntry, FairySkillTable>(FairySkillTable.Path,
            entries => new FairySkillTable(entries), cancellationToken, isOptional: true);
    }

    public Task<RefineEffectTable> ReadRefineEffects(CancellationToken cancellationToken = default)
    {
        return Resolve<RefineEffectEntry, RefineEffectTable>(RefineEffectTable.Path,
            entries => new RefineEffectTable(entries), cancellationToken);
    }

    public Task<RigTable> ReadRigs(CancellationToken cancellationToken = default)
    {
        return Resolve<RigEntry, RigTable>(RigTable.Path,
            entries => new RigTable(entries), cancellationToken);
    }

    public Task<ShipTable> ReadShips(CancellationToken cancellationToken = default)
    {
        return Resolve<ShipEntry, ShipTable>(ShipTable.Path,
            entries => new ShipTable(entries), cancellationToken);
    }

    public Task<ShipPartTable> ReadShipParts(CancellationToken cancellationToken = default)
    {
        return Resolve<ShipPartEntry, ShipPartTable>(ShipPartTable.Path,
            entries => new ShipPartTable(entries), cancellationToken);
    }

    public Task<EffectTable> ReadEffects(CancellationToken cancellationToken = default)
    {
        return Resolve<EffectEntry, EffectTable>(EffectTable.Path,
            entries => new EffectTable(entries), cancellationToken);
    }

    public Task<ProjectileTable> ReadProjectiles(CancellationToken cancellationToken = default)
    {
        return Resolve<ProjectileEntry, ProjectileTable>(ProjectileTable.Path,
            entries => new ProjectileTable(entries), cancellationToken);
    }

    public Task<ProjectileGroupTable> ReadProjectileGroups(CancellationToken cancellationToken = default)
    {
        return Resolve<ProjectileGroupEntry, ProjectileGroupTable>(ProjectileGroupTable.Path,
            entries => new ProjectileGroupTable(entries), cancellationToken);
    }

    public Task<SkillTable> ReadSkills(CancellationToken cancellationToken = default)
    {
        return Resolve<SkillEntry, SkillTable>(SkillTable.Path,
            entries => new SkillTable(entries), cancellationToken);
    }

    public Task<SkillStateTable> ReadSkillStates(CancellationToken cancellationToken = default)
    {
        return Resolve<SkillStateEntry, SkillStateTable>(SkillStateTable.Path,
            entries => new SkillStateTable(entries), cancellationToken);
    }

    public void RemoveCached(string path)
    {
        _reads.Remove(path);
    }

    private Task<TTable> Resolve<TEntry, TTable>(string path, Func<List<TEntry>, TTable> build,
        CancellationToken cancellationToken, bool isOptional = false)
        where TEntry : TableEntry where TTable : Table<TEntry>
    {
        if (_reads.TryGetValue(path, out var known))
        {
            return ((Task<TTable>)known).WaitAsync(cancellationToken);
        }

        var reading = Read(path, build, isOptional);

        _reads[path] = reading;

        return reading.WaitAsync(cancellationToken);
    }

    private Task<TTable> Read<TEntry, TTable>(string path, Func<List<TEntry>, TTable> build, bool isOptional)
        where TEntry : TableEntry where TTable : Table<TEntry>
    {
        return Task.Run(async () =>
        {
            if (isOptional && !contentSource.Exists(path))
            {
                return build([]);
            }

            using var stream = new MemoryStream(await contentSource.Read(path));

            return build(_format.Read<TEntry>(stream));
        });
    }
}
