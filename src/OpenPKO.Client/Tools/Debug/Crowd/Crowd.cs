using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Logging;

namespace OpenPKO.Client.Tools.Debug.Crowd;

public partial class Crowd : Node
{
    private const int SpawnsPerFrame = 20;

    private const uint FirstWorldId = 0xF000_0000;

    private const float SquareHalfExtent = 20f;

    private const int PercentScale = 100;

    private const float WalkChancePerSecond = 0.2f;

    private const float WalkDistance = 12f;

    private const float MoveSpeed = 4f;

    private const float CellSize = 0.5f;

    private const int PositionAttempts = 20;

    private const int LookSlotCount = (int)EquipmentSlot.RightHand + 1;

    private const int EffectLookSlotCount = (int)EquipmentSlot.GlowApparel + 1;

    private const int LookChangeCount = 20;

    private const int AuraPercent = 30;

    private const float SkillChancePerSecond = 0.05f;

    private const int ForgeAttempts = 20;

    private const int MaxGemLevel = 9;

    // TODO: Read the skill effects from the skill table when the converter writes one. These are the character effects
    // and the character attacked effects of skillinfo.txt in the original.
    private static readonly int[] SkillEffectIds =
    [
        100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111, 112, 114, 115, 116, 117, 118, 119, 120, 121, 122,
        123, 124, 125, 126, 128, 129, 130, 131, 133, 135, 137, 138, 139, 140, 141, 142, 143, 144, 147, 148, 151, 153,
        157, 159, 160, 162, 164, 168, 170, 175, 186, 187, 190, 191, 192, 193, 195, 196, 198, 199, 202, 203, 204, 205,
        213, 215, 216, 219, 226, 229, 230, 231, 232, 233, 234, 235, 237, 241, 244, 246, 248, 249, 251, 252, 254, 258,
        261, 262, 263, 267, 269, 270, 272, 273, 275, 276, 278, 281, 282, 284, 285, 286, 288, 289, 294, 296, 298, 299,
        300, 303, 304, 305, 307, 308, 310, 311, 314, 317, 318, 320, 322, 323, 325, 327, 328, 332, 336, 337, 338, 339,
        340, 341, 344, 349, 350, 352, 371, 372, 373, 374, 375, 379, 380, 390, 800, 801, 802, 803, 804, 808, 881, 882,
        883, 886, 888, 889, 891, 893, 900, 902, 903, 904, 905, 906, 907, 909, 910, 911, 913, 914, 915, 916, 917, 919,
        923, 924, 925, 927, 928, 929, 930, 931, 940
    ];

    private static readonly EquipmentSlot[] WornSlots =
    [
        EquipmentSlot.Head, EquipmentSlot.Face, EquipmentSlot.Body, EquipmentSlot.Gloves, EquipmentSlot.Shoes
    ];

    private Random _random = null!;

    private Random _walkRandom = null!;

    private Random _effectRandom = null!;

    private Random _effectLookRandom = null!;

    private readonly List<uint> _worldIds = [];

    private readonly List<Character> _walkers = [];

    private CharacterRegistry _registry = null!;

    private EffectRenderer _effectRenderer = null!;

    private ItemEntry[] _fairies = [];

    private ItemEntry[] _auras = [];

    private GemEntry[] _glowGems = [];

    private Walkability _walkability = null!;

    private Pathfinder _pathfinder = null!;

    private CharacterState _player = null!;

    private Vector2 _center;

    private Race[] _races = [];

    public CrowdSettings Settings { get; private init; } = null!;

    private int _shownCount;

    private int _changingLookCount;

    public bool IsSpawned => _worldIds.Count >= Settings.Count && _shownCount >= Settings.Count;

    public bool IsChangingLooks => _changingLookCount > 0;

    public int SpawnCount => _worldIds.Count;

    public int WalkCount { get; private set; }

    public EffectRenderer EffectRenderer => _effectRenderer;

    public static Crowd Create(WorldScene world, CrowdSettings settings)
    {
        var registry = world.CharacterRegistry;

        return new Crowd
        {
            Name = nameof(Crowd),
            Settings = settings,
            _random = new Random(settings.Seed),
            _walkRandom = new Random(settings.Seed),
            _effectRandom = new Random(settings.Seed),
            _effectLookRandom = new Random(settings.Seed),
            _registry = registry,
            _effectRenderer = world.EffectRenderer,
            _walkability = world.Walkability!,
            _pathfinder = new Pathfinder(world.Walkability!),
            _player = world.Player!.State,
            _center = world.Player.Motion.MapPosition,
            _races = FindRaces(registry.CharacterTable, registry.ItemTable, registry.RefineEffectTable),
            _fairies = FindEffectItems(registry.ItemTable, EquipmentSlot.Fairy),
            _auras = FindEffectItems(registry.ItemTable, EquipmentSlot.GlowApparel),
            _glowGems = registry.GemTable.Where(gem => gem.GlowClass > 0).ToArray()
        };
    }

    public override void _Process(double delta)
    {
        Spawn();
        Walk((float)delta);
        PlaySkillEffects((float)delta);
    }

    public void Despawn()
    {
        SetProcess(false);

        foreach (var worldId in _worldIds)
        {
            _registry.Remove(worldId);
        }

        _worldIds.Clear();
        _walkers.Clear();
        _shownCount = 0;
    }

    public void ChangeLooks()
    {
        var shownModelPaths = _worldIds.Append(_player.WorldId)
            .Select(_registry.Find)
            .OfType<Character>()
            .SelectMany(character => (character.State.Look?.EquipmentIds ?? [])
                .Concat(((PlayerBody)character.Entry.Body).DefaultItemIds.Values)
                .Select(itemId => _registry.ItemTable.TryGetById(itemId, out var item)
                    ? item.ModelPathFor(character.Entry.Body.RigId)
                    : null))
            .OfType<string>()
            .ToHashSet();

        foreach (var character in _worldIds.Take(LookChangeCount).Select(_registry.Find).OfType<Character>())
        {
            var race = _races.First(race => race.Entry.Id == character.Entry.Id);

            _changingLookCount++;
            character.LookShown += () => _changingLookCount--;
            character.ChangeLook(CreateLook(race, (_, slot) => PickUnshownItem(race, slot, shownModelPaths)));
        }
    }

    private static Race[] FindRaces(CharacterTable characterTable, ItemTable itemTable,
        RefineEffectTable refineEffectTable)
    {
        return characterTable
            .Where(entry => entry is { StartingStats: not null, Body: PlayerBody })
            .Select(entry => new Race(entry, Enum.GetValues<EquipmentSlot>()
                .Take(LookSlotCount)
                .ToDictionary(slot => slot, slot => FindItems(itemTable, entry, slot)
                    .Where(item => slot != EquipmentSlot.RightHand || HasRefineGlow(refineEffectTable, item, entry))
                    .ToArray())))
            .ToArray();
    }

    private static bool HasRefineGlow(RefineEffectTable refineEffectTable, ItemEntry item, CharacterEntry entry)
    {
        return refineEffectTable.TryGetById(item.Id, out var refineEffects)
               && refineEffects.Effects.Any(effect => effect.CharacterId == entry.Id);
    }

    private static ItemEntry[] FindEffectItems(ItemTable itemTable, EquipmentSlot slot)
    {
        return itemTable
            .Where(item => item.CanEquipAt((int)slot) && item.RequiredCharacterIds.Length == 0
                           && item.Effects.Any(effect => effect.Trigger == ItemEffectTrigger.Equipped
                                                         && effect.CharacterIds is not { Length: > 0 }))
            .ToArray();
    }

    private static ItemEntry[] FindItems(ItemTable itemTable, CharacterEntry entry, EquipmentSlot slot)
    {
        return itemTable
            .Where(item => item.CanEquipAt((int)slot)
                           && item.ModelPathFor(entry.Body.RigId) != null
                           && (item.RequiredCharacterIds.Length == 0 || item.RequiredCharacterIds.Contains(entry.Id)))
            .ToArray();
    }

    private static System.Numerics.Vector2 ToContractPoint(Vector2 mapPoint)
    {
        return new System.Numerics.Vector2(mapPoint.X, mapPoint.Y);
    }

    private void Spawn()
    {
        for (var batch = 0; batch < SpawnsPerFrame && _worldIds.Count < Settings.Count && _races.Length > 0; batch++)
        {
            var index = _worldIds.Count;
            var race = _races[_random.Next(_races.Length)];
            var state = new CharacterState(FirstWorldId + (uint)index, CharacterControlType.Player, race.Entry.Id,
                $"Crowd {index}", ToContractPoint(FindWalkablePoint(_center, PickSpawnOffset)), _random.Next(360), 0,
                0, 0, "", "", 0, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, MoveSpeed, CreateLook(race, PickItem), null, FirstWorldId + (uint)index, $"Crowd {index}");
            var character = _registry.Add(state, _player);

            character.BodyShown += () => _shownCount++;
            _worldIds.Add(state.WorldId);

            if (_random.Next(PercentScale) < Settings.WalkerPercent)
            {
                _walkers.Add(character);
            }
        }
    }

    private void PlaySkillEffects(float delta)
    {
        if (!Settings.HasEffects)
        {
            return;
        }

        foreach (var worldId in _worldIds)
        {
            if (_effectRandom.NextSingle() < SkillChancePerSecond * delta && _registry.Find(worldId) is { } character)
            {
                _ = character.PlayEffect(SkillEffectIds[_effectRandom.Next(SkillEffectIds.Length)], Character.NoDummy,
                    loops: false);
            }
        }
    }

    private CharacterLook CreateLook(Race race, Func<Race, EquipmentSlot, ItemEntry?> pickItem)
    {
        var equipmentIds = new int[EffectLookSlotCount];

        foreach (var slot in WornSlots)
        {
            equipmentIds[(int)slot] = pickItem(race, slot)?.Id ?? 0;
        }

        var rightHand = pickItem(race, EquipmentSlot.RightHand);

        equipmentIds[(int)EquipmentSlot.RightHand] = rightHand?.Id ?? 0;

        if (rightHand == null || !rightHand.OccupiedSlots.Contains((int)EquipmentSlot.LeftHand))
        {
            equipmentIds[(int)EquipmentSlot.LeftHand] = pickItem(race, EquipmentSlot.LeftHand)?.Id ?? 0;
        }

        if (!Settings.HasEffects)
        {
            return new CharacterLook(0, equipmentIds);
        }

        equipmentIds[(int)EquipmentSlot.Fairy] = PickFrom(_fairies, _effectLookRandom)?.Id ?? 0;

        if (_effectLookRandom.Next(PercentScale) < AuraPercent)
        {
            equipmentIds[(int)EquipmentSlot.GlowApparel] = PickFrom(_auras, _effectLookRandom)?.Id ?? 0;
        }

        var forgeParameters = new int[LookSlotCount];

        forgeParameters[(int)EquipmentSlot.RightHand] = rightHand != null ? PickForgeParameter(race, rightHand) : 0;

        return new CharacterLook(0, equipmentIds, forgeParameters: forgeParameters);
    }

    private int PickForgeParameter(Race race, ItemEntry weapon)
    {
        if (_registry.RefineEffectTable.TryGetById(weapon.Id, out var refineEffects))
        {
            for (var attempt = 0; attempt < ForgeAttempts && _glowGems.Length > 0; attempt++)
            {
                var gems = Enumerable.Range(0, _effectLookRandom.Next(ItemRefine.GemSlotCount) + 1)
                    .Select(_ => new InsertedGem(_glowGems[_effectLookRandom.Next(_glowGems.Length)].Id,
                        _effectLookRandom.Next(MaxGemLevel) + 1))
                    .ToArray();
                var forgeParameter = ItemRefine.Forge(gems.Length, gems);

                if (ItemRefine.Read(forgeParameter, _registry.GemTable) is { } refine
                    && refineEffects.Effects.Any(effect => effect.RefineType == refine.RefineType
                                                           && effect.CharacterId == race.Entry.Id
                                                           && effect.Level == refine.EffectLevel))
                {
                    return forgeParameter;
                }
            }
        }

        Log.Warning($"crowd {race.Entry.Name} with weapon {weapon.Id} has no refine glow");

        return 0;
    }

    private ItemEntry? PickItem(Race race, EquipmentSlot slot)
    {
        return PickFrom(race.ItemsBySlot[slot], _random);
    }

    private ItemEntry? PickUnshownItem(Race race, EquipmentSlot slot, HashSet<string> shownModelPaths)
    {
        return PickFrom(race.ItemsBySlot[slot]
            .Where(item => !shownModelPaths.Contains(item.ModelPathFor(race.Entry.Body.RigId)!))
            .ToArray(), _random);
    }

    private static ItemEntry? PickFrom(ItemEntry[] items, Random random)
    {
        return items.Length > 0 ? items[random.Next(items.Length)] : null;
    }

    private void Walk(float delta)
    {
        foreach (var walker in _walkers)
        {
            if (walker.Motion.IsMoving || _walkRandom.NextSingle() >= WalkChancePerSecond * delta)
            {
                continue;
            }

            var start = walker.Motion.MapPosition;
            var path = _pathfinder.FindStraightLine(start, FindWalkablePoint(start, PickWalkOffset));

            if (path.Length > 1)
            {
                _registry.MoveAlong(walker.State.WorldId, path.Select(ToContractPoint).ToArray(), MoveStates.Arrive);

                WalkCount++;
            }
        }
    }

    private static Vector2 PickInCircle(Random random, float radius)
    {
        return Vector2.FromAngle(random.NextSingle() * Mathf.Tau) * radius * Mathf.Sqrt(random.NextSingle());
    }

    private Vector2 PickSpawnOffset()
    {
        return Settings.Area == CrowdArea.Square
            ? new Vector2(_random.NextSingle() * 2f - 1f, _random.NextSingle() * 2f - 1f) * SquareHalfExtent
            : PickInCircle(_random, Settings.CircleRadius);
    }

    private Vector2 PickWalkOffset()
    {
        return PickInCircle(_walkRandom, WalkDistance);
    }

    private Vector2 FindWalkablePoint(Vector2 center, Func<Vector2> pickOffset)
    {
        for (var attempt = 0; attempt < PositionAttempts; attempt++)
        {
            var point = center + pickOffset();

            if (_walkability.IsWalkable(Mathf.FloorToInt(point.X / CellSize), Mathf.FloorToInt(point.Y / CellSize)))
            {
                return point;
            }
        }

        return center;
    }

    private record Race(CharacterEntry Entry, Dictionary<EquipmentSlot, ItemEntry[]> ItemsBySlot);
}
