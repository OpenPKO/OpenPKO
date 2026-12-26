using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.EngineTests.Test.Features.Maps;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.Maps.SceneObjects;
using OpenPKO.Client.Features.Poses;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.World;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Poses;

[TestSuite]
[RequireGodotRuntime]
public class PostureObjectPickerTests
{
    private const int ChunkSize = 16;

    private const int Bench = 351;

    private const int Wall = 352;

    private const int Passability = 353;

    private const int CastleWall = 529;

    private static readonly TimeSpan HitWaitLimit = TimeSpan.FromSeconds(1.5);

    private static readonly string[] PostureModels = ["models/scene/yyyy001.glb", "models/scene/yyyy002.glb"];

    private const int LanceTypeId = 1;

    private const uint PlayerWorldId = 1;

    private const uint StrangerWorldId = 2;

    private const double SecondsLimit = 60;

    private static readonly Vector3 CameraOffset = new Vector3(0f, 2f, 6f);

    private Node3D _root = null!;

    private FollowCamera _camera = null!;

    [BeforeTest]
    public void AddRoot()
    {
        _root = AutoFree(new Node3D())!;
        _camera = new FollowCamera();

        _root.AddChild(_camera);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_root);
    }

    [TestCase]
    public async Task A_bench_and_a_wall_are_found_under_the_mouse_with_their_posture()
    {
        var mapGrid = WrittenMap.Read(CreateMap(Place(Bench, 4f, 8f, 90f), Place(Wall, 12f, 8f, 0f)));
        var loader = await LoadPostureObjects(mapGrid, 2);
        var picker = new PostureObjectPicker(loader, await CreateCharacterPicker(mapGrid));

        var bench = picker.Pick(PickRay.From(_camera, AimAt(mapGrid, 4f, 8f)));
        var wall = picker.Pick(PickRay.From(_camera, AimAt(mapGrid, 12f, 8f)));

        AssertThat(bench?.Entry.Posture).IsEqual(PostureKind.Sit);
        AssertThat(bench?.Placement.Yaw).IsEqual(90f);
        AssertThat(wall?.Entry.Posture).IsEqual(PostureKind.Lean);
    }

    [TestCase]
    public async Task A_bench_is_found_when_the_world_origin_moves()
    {
        _root.Position = new Vector3(-8f, 0f, -8f);
        var mapGrid = WrittenMap.Read(CreateMap(Place(Bench, 8f, 8f, 0f)));
        var loader = await LoadPostureObjects(mapGrid, 1);
        var picker = new PostureObjectPicker(loader, await CreateCharacterPicker(mapGrid));

        AssertThat(picker.Pick(PickRay.From(_camera, AimAt(mapGrid, 8f, 8f)))).IsNotNull();
    }

    [TestCase]
    public async Task The_box_turns_with_the_placement()
    {
        var mapGrid = WrittenMap.Read(CreateMap(Place(Wall, 8f, 8f, 45f)));
        var loader = await LoadPostureObjects(mapGrid, 1);

        var bounds = loader.PostureObjects.Single().Bounds;

        AssertThat(bounds.Size.X).IsEqualApprox(0.8f * Mathf.Sqrt2, 0.01f);
        AssertThat(bounds.Size.Y).IsEqualApprox(2f, 0.01f);
        AssertThat(bounds.Size.Z).IsEqualApprox(0.8f * Mathf.Sqrt2, 0.01f);
        AssertThat(bounds.HasPoint(MapSpace.ToWorld(8f, 8f, mapGrid.HeightAt(8f, 8f) + 1f))).IsTrue();
    }

    [TestCase]
    public async Task A_posture_object_creates_no_node()
    {
        var mapGrid = WrittenMap.Read(CreateMap(Place(Bench, 8f, 8f, 0f)));
        var loader = await LoadPostureObjects(mapGrid, 1);

        AssertThat(loader.GetChildren().SelectMany(group => group.GetChildren())).IsEmpty();
    }

    [TestCase]
    public async Task Other_scene_objects_are_not_found()
    {
        var mapGrid = WrittenMap.Read(CreateMap(Place(Bench, 8f, 8f, 0f), Place(CastleWall, 4f, 4f, 0f),
            Place(Passability, 12f, 4f, 0f)));
        var loader = await LoadPostureObjects(mapGrid, 1);
        var picker = new PostureObjectPicker(loader, await CreateCharacterPicker(mapGrid));

        AssertThat(picker.Pick(PickRay.From(_camera, AimAt(mapGrid, 4f, 4f)))).IsNull();
        AssertThat(picker.Pick(PickRay.From(_camera, AimAt(mapGrid, 12f, 4f)))).IsNull();
        AssertThat(loader.PostureObjects.Select(placed => placed.Placement.Id)).ContainsExactly(Bench);
    }

    [TestCase]
    public async Task A_character_in_front_of_a_bench_is_picked_before_the_bench()
    {
        var mapGrid = WrittenMap.Read(CreateMap(Place(Bench, 8f, 8f, 0f)));
        var loader = await LoadPostureObjects(mapGrid, 1);
        var registry = await CreateRegistry(mapGrid);
        var player = CreatePlayerState(PlayerWorldId, new System.Numerics.Vector2(2f, 2f));
        var picker = new PostureObjectPicker(loader, new CharacterPicker(registry, PlayerWorldId));
        var aim = AimAt(mapGrid, 8f, 8f);

        AssertThat(picker.Pick(PickRay.From(_camera, aim))).IsNotNull();

        var stranger = registry.Add(CreatePlayerState(StrangerWorldId, new System.Numerics.Vector2(8f, 8.5f)), player);

        await WaitFor(() => stranger.IsBodyShown);

        AssertThat(new CharacterPicker(registry, PlayerWorldId).Pick(PickRay.From(_camera, aim))).IsSame(stranger);
        AssertThat(picker.Pick(PickRay.From(_camera, aim))).IsNull();
    }

    [TestCase]
    public async Task A_character_is_picked_with_the_pointer_near_its_side_and_not_far_from_it()
    {
        var mapGrid = WrittenMap.Read(CreateMap());
        var registry = await CreateRegistry(mapGrid);
        var player = CreatePlayerState(PlayerWorldId, new System.Numerics.Vector2(2f, 2f));
        var stranger = registry.Add(CreatePlayerState(StrangerWorldId, new System.Numerics.Vector2(8f, 8f)), player);
        var picker = new CharacterPicker(registry, PlayerWorldId);

        await WaitFor(() => stranger.IsBodyShown);

        var radius = Mathf.Max(stranger.Entry.Size.Radius, 0.4f);

        AssertThat(picker.Pick(PickRay.From(_camera, AimBeside(stranger, radius + 0.2f)))).IsSame(stranger);
        AssertThat(picker.Pick(PickRay.From(_camera, AimBeside(stranger, radius + 0.5f)))).IsNull();
    }

    private Vector2 AimBeside(Character character, float distance)
    {
        var target = character.GlobalPosition + (Vector3.Up * character.Entry.Size.Height * 0.5f);

        _camera.LookAtFromPosition(target + CameraOffset, target);

        return _camera.UnprojectPosition(target + (Vector3.Right * distance) + (Vector3.Back * distance));
    }

    private Vector2 AimAt(MapGrid mapGrid, float mapX, float mapY)
    {
        var target = _root.ToGlobal(MapSpace.ToWorld(mapX, mapY, mapGrid.HeightAt(mapX, mapY) + 0.25f));

        _camera.LookAtFromPosition(target + CameraOffset, target);

        return _camera.UnprojectPosition(target);
    }

    private static MapPlacement Place(int id, float mapX, float mapY, float yaw)
    {
        return new MapPlacement { Kind = PlacementKind.Model, Id = id, X = mapX, Y = mapY, Yaw = yaw };
    }

    private static MapFile CreateMap(params MapPlacement[] placements)
    {
        var map = new MapFile(ChunkSize, ChunkSize, ChunkSize);

        map.Chunks[0, 0] = new MapChunk(ChunkSize);
        map.Chunks[0, 0].Placements.AddRange(placements);

        return map;
    }

    private async Task<SceneObjectLoader> LoadPostureObjects(MapGrid mapGrid, int count)
    {
        var content = TestContent.ServerContent;
        var loader = new SceneObjectLoader();

        foreach (var model in PostureModels)
        {
            await content.ModelFactory.ImportSceneObject(model, ImportLevel.Needed);
        }

        loader.Initialize(mapGrid,
            new SceneObjectFactory(await content.TableReader.ReadSceneObjects(), content.ModelFactory));
        _root.AddChild(loader);
        loader.Load(Vector2I.Zero);

        await WaitFor(() => loader.PostureObjects.Count() == count);

        return loader;
    }

    private async Task<CharacterPicker> CreateCharacterPicker(MapGrid mapGrid)
    {
        return new CharacterPicker(await CreateRegistry(mapGrid), PlayerWorldId);
    }

    private async Task<CharacterRegistry> CreateRegistry(MapGrid mapGrid)
    {
        var content = TestContent.ServerContent;
        var tables = content.TableReader;
        var nameplates = new NameplateLayer
        {
            NameplateScene = GD.Load<PackedScene>("res://Features/Characters/Nameplate.tscn"),
        };
        var effectRenderer = new EffectRenderer();

        _root.AddChild(nameplates);
        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
        nameplates.Setup(_camera, new InputGate(), new Localizer("en"));
        effectRenderer.Setup(content.TextureCache, content.ModelFactory, content.EffectLibrary, tables);
        _root.AddChild(effectRenderer);

        return new CharacterRegistry(_root, nameplates, await tables.ReadCharacters(), content.ModelFactory,
            content.TextureCache, await tables.ReadRigs(), await tables.ReadItems(), await tables.ReadRefineEffects(),
            await tables.ReadGems(), await tables.ReadShips(), await tables.ReadShipParts(), mapGrid, effectRenderer,
            new HitQueue(TimeProvider.System, HitWaitLimit), await tables.ReadSkillStates(),
            new PositionalSound(TestAudioSystem.Shared, _camera, _root));
    }

    private static CharacterState CreatePlayerState(uint worldId, System.Numerics.Vector2 position)
    {
        return new CharacterState(worldId, CharacterControlType.Player, LanceTypeId, "Tester",
            position, 0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0,
            0, 0, 4.8f, null, null, worldId, "Tester");
    }

    private static async Task WaitFor(Func<bool> isDone)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var deadline = Stopwatch.GetTimestamp() + (long)(SecondsLimit * Stopwatch.Frequency);

        while (!isDone() && Stopwatch.GetTimestamp() < deadline)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        AssertThat(isDone()).OverrideFailureMessage($"not done in {SecondsLimit} s").IsTrue();
    }
}
