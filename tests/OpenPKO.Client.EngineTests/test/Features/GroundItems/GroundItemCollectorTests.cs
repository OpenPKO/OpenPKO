using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.EngineTests.Test.Features.Maps;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.GroundItems;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.GroundItems;

[TestSuite]
[RequireGodotRuntime]
public class GroundItemCollectorTests
{
    private const int ChunkSize = 16;

    private const ushort LandRegion = 0x1;

    private const int LanceTypeId = 1;

    private const int BanditTypeId = 93;

    private const int AppleItemId = 1847;

    private const int ChestOfCabalItemId = 24;

    private const int ShortSwordItemId = 1;

    private const uint PlayerWorldId = 1;

    private const uint BanditWorldId = 2;

    private const uint NearAppleId = 100;

    private const uint OverStandingRangeAppleId = 101;

    private const uint UnderMovingRangeAppleId = 102;

    private const uint WaitingAppleId = 103;

    private const uint ChestId = 104;

    private const uint FilteredSwordId = 105;

    private const double WalkSecondsLimit = 10;

    private static readonly TimeSpan HitWaitLimit = TimeSpan.FromSeconds(1.5);

    private static readonly System.Numerics.Vector2 PlayerPosition = new(2f, 8f);

    private Node3D _root = null!;

    private CharacterRegistry _registry = null!;

    private GroundItemSpawner _spawner = null!;

    private GroundItemCollector _collector = null!;

    private PredictedMotion _motion = null!;

    private readonly List<uint> _picked = [];

    [BeforeTest]
    public async Task AddWorld()
    {
        _root = AutoFree(new Node3D())!;

        var camera = new FollowCamera();

        _root.AddChild(camera);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_root);

        var mapGrid = WrittenMap.Read(CreateLandMap());
        var effectRenderer = CreateEffectRenderer();

        var items = await TestContent.ServerContent.TableReader.ReadItems();

        await ImportGroundModels(items);

        _registry = await CreateRegistry(camera, mapGrid, effectRenderer);
        _spawner = new GroundItemSpawner
        {
            ItemScene = GD.Load<PackedScene>("res://Features/GroundItems/GroundItem.tscn"),
        };
        _root.AddChild(_spawner);
        _spawner.Setup(items, TestContent.ServerContent.ModelFactory, effectRenderer, mapGrid, new Localizer("en"),
            new HashSet<int> { ShortSwordItemId });

        _collector = new GroundItemCollector { Spawner = _spawner, AutoPickTimer = new Timer() };
        _collector.AddChild(_collector.AutoPickTimer);
        _root.AddChild(_collector);
        _picked.Clear();
        _collector.PickUpRequested += (worldId, _) => _picked.Add(worldId);

        var player = CreateState(PlayerWorldId, CharacterControlType.Player, LanceTypeId, PlayerPosition);

        _motion = new PredictedMotion(_registry.Add(player, player), new FakeServerConnection(),
            new Pathfinder(new Walkability(mapGrid, CharacterControlType.Player, MovementTerrain.Land)));
    }

    [TestCase(false, new[] { NearAppleId })]
    [TestCase(true, new[] { NearAppleId, OverStandingRangeAppleId, UnderMovingRangeAppleId })]
    public void Pick_all_picks_up_the_shown_items_that_can_be_picked_up_in_range(bool isMoving, uint[] expected)
    {
        SpawnApple(NearAppleId, 6.9f);
        SpawnApple(OverStandingRangeAppleId, 7.1f);
        SpawnApple(UnderMovingRangeAppleId, 7.9f);
        SpawnWaitingApple(WaitingAppleId, 3f);
        Spawn(ChestId, ChestOfCabalItemId, 4f, GroundItemAppearType.Natural, null);
        Spawn(FilteredSwordId, ShortSwordItemId, 5f, GroundItemAppearType.Natural, null);

        if (isMoving)
        {
            _motion.MoveTo(new Vector2(PlayerPosition.X, PlayerPosition.Y + 6f));
        }

        _collector.CollectAll(_motion);

        AssertThat(_motion.IsMoving).IsEqual(isMoving);
        AssertThat(_picked).ContainsExactlyInAnyOrder(expected);
    }

    [TestCase]
    public void Collect_of_an_item_in_range_of_a_standing_character_picks_it_up_at_once_with_no_walk()
    {
        var walks = RecordWalks();

        SpawnApple(NearAppleId, 6.9f);

        _collector.Collect(NearAppleId, _motion);

        AssertThat(_picked).ContainsExactly(NearAppleId);
        AssertThat(walks).IsEmpty();
    }

    [TestCase]
    public async Task Collect_of_an_item_out_of_range_walks_to_it_and_picks_it_up_when_the_walk_ends()
    {
        var walks = RecordWalks();

        SpawnApple(UnderMovingRangeAppleId, 7.9f);

        _collector.Collect(UnderMovingRangeAppleId, _motion);

        AssertThat(_picked).IsEmpty();
        AssertThat(walks).ContainsExactly(new Vector2(PlayerPosition.X + 7.9f, PlayerPosition.Y));

        await WaitForWalkEnd();

        AssertThat(_picked).ContainsExactly(UnderMovingRangeAppleId);
    }

    [TestCase]
    public async Task Collect_sends_nothing_when_the_item_goes_during_the_walk()
    {
        RecordWalks();
        SpawnApple(UnderMovingRangeAppleId, 7.9f);

        _collector.Collect(UnderMovingRangeAppleId, _motion);
        _spawner.Despawn(UnderMovingRangeAppleId);

        await WaitForWalkEnd();

        AssertThat(_picked).IsEmpty();
    }

    [TestCase]
    public async Task Cancel_during_the_walk_sends_nothing()
    {
        RecordWalks();
        SpawnApple(UnderMovingRangeAppleId, 7.9f);

        _collector.Collect(UnderMovingRangeAppleId, _motion);
        _collector.Cancel();

        await WaitForWalkEnd();

        AssertThat(_picked).IsEmpty();
    }

    [TestCase(WaitingAppleId)]
    [TestCase(ChestId)]
    public async Task Collect_of_an_item_that_waits_or_that_cannot_be_picked_up_does_nothing(uint worldId)
    {
        var walks = RecordWalks();

        SpawnWaitingApple(WaitingAppleId, 3f);
        Spawn(ChestId, ChestOfCabalItemId, 4f, GroundItemAppearType.Natural, null);

        _collector.Collect(worldId, _motion);

        await WaitForWalkEnd();

        AssertThat(_picked).IsEmpty();
        AssertThat(walks).IsEmpty();
    }

    [TestCase]
    public void Hover_pick_finds_a_shown_item_in_its_half_meter_box_and_does_not_find_a_waiting_or_filtered_item()
    {
        SpawnApple(NearAppleId, 6.9f);
        SpawnWaitingApple(WaitingAppleId, 3f);
        Spawn(FilteredSwordId, ShortSwordItemId, 5f, GroundItemAppearType.Natural, null);

        AssertThat(_spawner.Pick(AimDownAt(6.9f + 0.2f), Vector2.Zero)?.WorldId).IsEqual(NearAppleId);
        AssertThat(_spawner.Pick(AimDownAt(6.9f + 1f), Vector2.Zero)).IsNull();
        AssertThat(_spawner.Pick(AimDownAt(3f), Vector2.Zero)).IsNull();
        AssertThat(_spawner.Pick(AimDownAt(5f), Vector2.Zero)).IsNull();
    }

    private PickRay AimDownAt(float distance)
    {
        return new PickRay(_spawner.ToGlobal(new Vector3(PlayerPosition.X + distance, 10f, PlayerPosition.Y)),
            Vector3.Down);
    }

    private List<Vector2> RecordWalks()
    {
        var walks = new List<Vector2>();

        _collector.WalkRequested += point =>
        {
            walks.Add(point);
            _motion.MoveTo(point);
        };

        return walks;
    }

    private async Task WaitForWalkEnd()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var deadline = Stopwatch.GetTimestamp() + (long)(WalkSecondsLimit * Stopwatch.Frequency);

        while (_motion.Character.Motion.IsMoving && Stopwatch.GetTimestamp() < deadline)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            _collector.Update(_motion);
        }

        var end = _motion.Character.Motion.MapPosition;

        _motion.Correct(new System.Numerics.Vector2(end.X, end.Y), MoveStates.Arrive);

        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        _collector.Update(_motion);

        AssertThat(_motion.IsMoving).IsFalse();
    }

    private void SpawnApple(uint worldId, float distance)
    {
        Spawn(worldId, AppleItemId, distance, GroundItemAppearType.Natural, null);
    }

    private void SpawnWaitingApple(uint worldId, float distance)
    {
        var player = CreateState(PlayerWorldId, CharacterControlType.Player, LanceTypeId, PlayerPosition);
        var bandit = _registry.Add(CreateState(BanditWorldId, CharacterControlType.Monster, BanditTypeId,
            PlayerPosition + new System.Numerics.Vector2(0f, 2f)), player);

        Spawn(worldId, AppleItemId, distance, GroundItemAppearType.Monster, bandit);
    }

    private void Spawn(uint worldId, int itemId, float distance, GroundItemAppearType appearType, Character? source)
    {
        _spawner.Spawn(new GroundItemAppearedEvent(worldId, (int)worldId + 1000, itemId,
            PlayerPosition + new System.Numerics.Vector2(distance, 0f), 0, 1, appearType, source?.State.WorldId ?? 0,
            null), source);
    }

    private static async Task ImportGroundModels(ItemTable items)
    {
        var modelFactory = TestContent.ServerContent.ModelFactory;

        foreach (var itemId in new[] { AppleItemId, ChestOfCabalItemId, ShortSwordItemId })
        {
            await modelFactory.Import(items[itemId].GroundModelPath, ImportLevel.Needed, default);
        }

        await modelFactory.WaitForCacheWrites();
    }

    private static MapFile CreateLandMap()
    {
        var map = new MapFile(ChunkSize, ChunkSize, ChunkSize);

        map.Chunks[0, 0] = new MapChunk(ChunkSize);

        for (var index = 0; index < ChunkSize * ChunkSize; index++)
        {
            map.Chunks[0, 0].Tiles[index].Region = LandRegion;
        }

        return map;
    }

    private EffectRenderer CreateEffectRenderer()
    {
        var content = TestContent.ServerContent;
        var effectRenderer = new EffectRenderer();

        effectRenderer.Setup(content.TextureCache, content.ModelFactory, content.EffectLibrary, content.TableReader);
        _root.AddChild(effectRenderer);

        return effectRenderer;
    }

    private async Task<CharacterRegistry> CreateRegistry(FollowCamera camera,
        OpenPKO.Client.Features.Maps.MapGrid mapGrid, EffectRenderer effectRenderer)
    {
        var content = TestContent.ServerContent;
        var tables = content.TableReader;
        var nameplates = new NameplateLayer
        {
            NameplateScene = GD.Load<PackedScene>("res://Features/Characters/Nameplate.tscn"),
        };

        _root.AddChild(nameplates);
        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
        nameplates.Setup(camera, new InputGate(), new Localizer("en"));

        return new CharacterRegistry(_root, nameplates, await tables.ReadCharacters(), content.ModelFactory,
            content.TextureCache, await tables.ReadRigs(), await tables.ReadItems(), await tables.ReadRefineEffects(),
            await tables.ReadGems(), await tables.ReadShips(), await tables.ReadShipParts(), mapGrid,
            effectRenderer, new HitQueue(TimeProvider.System, HitWaitLimit), await tables.ReadSkillStates(),
            new PositionalSound(TestAudioSystem.Shared, camera, _root));
    }

    private static CharacterState CreateState(uint worldId, CharacterControlType controlType, int typeId,
        System.Numerics.Vector2 position)
    {
        return new CharacterState(worldId, controlType, typeId, "Tester", position, 0, 0, 0, 0, string.Empty,
            string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, worldId, "Tester");
    }
}
