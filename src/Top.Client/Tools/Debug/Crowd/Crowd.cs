using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Features.Characters;
using Top.Client.Features.Characters.Movement;
using Top.Client.Features.World;
using Top.Client.Messages.Play.Data;
using Top.Contracts;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Characters.Bodies;
using Top.Contracts.Tables.Items;

namespace Top.Client.Tools.Debug.Crowd;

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

    private const int LookChangeCount = 20;

    private static readonly EquipmentSlot[] WornSlots =
    [
        EquipmentSlot.Head, EquipmentSlot.Face, EquipmentSlot.Body, EquipmentSlot.Gloves, EquipmentSlot.Shoes
    ];

    private Random _random = null!;

    private Random _walkRandom = null!;

    private readonly List<uint> _worldIds = [];

    private readonly List<Character> _walkers = [];

    private CharacterRegistry _registry = null!;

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

    public static Crowd Create(WorldScene world, CrowdSettings settings)
    {
        var registry = world.CharacterRegistry;

        return new Crowd
        {
            Name = nameof(Crowd),
            Settings = settings,
            _random = new Random(settings.Seed),
            _walkRandom = new Random(settings.Seed),
            _registry = registry,
            _walkability = world.Walkability!,
            _pathfinder = new Pathfinder(world.Walkability!),
            _player = world.Player!.State,
            _center = world.Player.Motion.MapPosition,
            _races = FindRaces(registry.CharacterTable, registry.ItemTable)
        };
    }

    public override void _Process(double delta)
    {
        Spawn();
        Walk((float)delta);
    }

    public void Disperse()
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

    private static Race[] FindRaces(CharacterTable characterTable, ItemTable itemTable)
    {
        return characterTable
            .Where(entry => entry is { StartingStats: not null, Body: PlayerBody })
            .Select(entry => new Race(entry, Enum.GetValues<EquipmentSlot>()
                .Take(LookSlotCount)
                .ToDictionary(slot => slot, slot => FindItems(itemTable, entry, slot))))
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
                0, 0, "", "", 0, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, MoveSpeed, CreateLook(race, PickItem), null);
            var character = _registry.Add(state, _player);

            character.BodyShown += () => _shownCount++;
            _worldIds.Add(state.WorldId);

            if (_random.Next(PercentScale) < Settings.WalkerPercent)
            {
                _walkers.Add(character);
            }
        }
    }

    private static CharacterLook CreateLook(Race race, Func<Race, EquipmentSlot, ItemEntry?> pickItem)
    {
        var equipmentIds = new int[LookSlotCount];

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

        return new CharacterLook(0, equipmentIds);
    }

    private ItemEntry? PickItem(Race race, EquipmentSlot slot)
    {
        return PickFrom(race.ItemsBySlot[slot]);
    }

    private ItemEntry? PickUnshownItem(Race race, EquipmentSlot slot, HashSet<string> shownModelPaths)
    {
        return PickFrom(race.ItemsBySlot[slot]
            .Where(item => !shownModelPaths.Contains(item.ModelPathFor(race.Entry.Body.RigId)!))
            .ToArray());
    }

    private ItemEntry? PickFrom(ItemEntry[] items)
    {
        return items.Length > 0 ? items[_random.Next(items.Length)] : null;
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
                _registry.Follow(walker.State.WorldId, path.Select(ToContractPoint).ToArray(), MoveStates.Arrive);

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
