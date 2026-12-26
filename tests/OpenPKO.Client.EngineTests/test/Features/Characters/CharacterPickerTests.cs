using System;
using System.Diagnostics;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.EngineTests.Test.Features.Maps;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts.Assets.Maps;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class CharacterPickerTests
{
    private const int ChunkSize = 16;

    private const int LanceTypeId = 1;

    private const int BanditTypeId = 93;

    private const int ReviveSkillId = 124;

    private const uint PlayerWorldId = 1;

    private const uint NearWorldId = 2;

    private const uint FarWorldId = 3;

    private const double SecondsLimit = 60;

    private static readonly TimeSpan HitWaitLimit = TimeSpan.FromSeconds(1.5);

    private static readonly Vector3 CameraOffset = new Vector3(0f, 2f, 6f);

    private static readonly System.Numerics.Vector2 NearPosition = new System.Numerics.Vector2(8f, 8.5f);

    private static readonly System.Numerics.Vector2 FarPosition = new System.Numerics.Vector2(8f, 8f);

    private readonly CharacterState _player = CreateState(PlayerWorldId, CharacterControlType.Player, LanceTypeId,
        new System.Numerics.Vector2(2f, 2f));

    private Node3D _root = null!;

    private FollowCamera _camera = null!;

    private MapGrid _mapGrid = null!;

    private CharacterRegistry _registry = null!;

    private CharacterPicker _picker = null!;

    [BeforeTest]
    public async Task AddWorld()
    {
        _root = AutoFree(new Node3D())!;
        _camera = new FollowCamera();

        _root.AddChild(_camera);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_root);

        var map = new MapFile(ChunkSize, ChunkSize, ChunkSize);

        map.Chunks[0, 0] = new MapChunk(ChunkSize);
        _mapGrid = WrittenMap.Read(map);
        _registry = await CreateRegistry();
        _picker = new CharacterPicker(_registry, PlayerWorldId);
    }

    [TestCase]
    public async Task A_live_monster_is_picked_behind_a_dead_one()
    {
        var near = await AddShown(NearWorldId, CharacterControlType.Monster, BanditTypeId, NearPosition);
        var far = await AddShown(FarWorldId, CharacterControlType.Monster, BanditTypeId, FarPosition);
        var ray = AimAtCharacters();

        AssertThat(_picker.Pick(ray)).IsSame(near);

        near.Die();

        AssertThat(_picker.Pick(ray)).IsSame(far);
    }

    [TestCase]
    public async Task A_live_monster_is_picked_in_front_of_a_dead_one()
    {
        var near = await AddShown(NearWorldId, CharacterControlType.Monster, BanditTypeId, NearPosition);
        var far = await AddShown(FarWorldId, CharacterControlType.Monster, BanditTypeId, FarPosition);

        far.Die();

        AssertThat(_picker.Pick(AimAtCharacters())).IsSame(near);
    }

    [TestCase]
    public async Task A_dead_monster_alone_is_not_picked()
    {
        var monster = await AddShown(NearWorldId, CharacterControlType.Monster, BanditTypeId, NearPosition);
        var ray = AimAtCharacters();

        AssertThat(_picker.Pick(ray)).IsSame(monster);

        monster.Die();

        AssertThat(_picker.Pick(ray)).IsNull();
    }

    [TestCase]
    public async Task A_skill_for_a_dead_player_picks_the_dead_player_behind_a_live_monster()
    {
        var monster = await AddShown(NearWorldId, CharacterControlType.Monster, BanditTypeId, NearPosition);
        var deadPlayer = await AddShown(FarWorldId, CharacterControlType.Player, LanceTypeId, FarPosition);
        var skill = (await TestContent.ServerContent.TableReader.ReadSkills())[ReviveSkillId];
        var ray = AimAtCharacters();

        deadPlayer.Die();

        AssertThat(_picker.Pick(ray)).IsSame(monster);
        AssertThat(_picker.PickTarget(ray, character => ArmedSkill.CanCastOn(skill, _player, character.State)))
            .IsSame(deadPlayer);
    }

    private async Task<Character> AddShown(uint worldId, CharacterControlType controlType, int typeId,
        System.Numerics.Vector2 position)
    {
        var character = _registry.Add(CreateState(worldId, controlType, typeId, position), _player);
        var tree = (SceneTree)Engine.GetMainLoop();
        var deadline = Stopwatch.GetTimestamp() + (long)(SecondsLimit * Stopwatch.Frequency);

        while (!character.IsBodyShown && Stopwatch.GetTimestamp() < deadline)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        AssertThat(character.IsBodyShown).OverrideFailureMessage(
            $"the body of character {worldId} did not show in {SecondsLimit} s").IsTrue();

        return character;
    }

    private PickRay AimAtCharacters()
    {
        var middle = (NearPosition + FarPosition) / 2f;
        var target = _root.ToGlobal(MapSpace.ToWorld(middle.X, middle.Y,
            _mapGrid.HeightAt(middle.X, middle.Y) + 0.5f));

        _camera.LookAtFromPosition(target + CameraOffset, target);

        return PickRay.From(_camera, _camera.UnprojectPosition(target));
    }

    private static CharacterState CreateState(uint worldId, CharacterControlType controlType, int typeId,
        System.Numerics.Vector2 position)
    {
        return new CharacterState(worldId, controlType, typeId, "Tester", position, 0, 0, 0, 0, string.Empty,
            string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, worldId, "Tester");
    }

    private async Task<CharacterRegistry> CreateRegistry()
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
            await tables.ReadGems(), await tables.ReadShips(), await tables.ReadShipParts(), _mapGrid, effectRenderer,
            new HitQueue(TimeProvider.System, HitWaitLimit), await tables.ReadSkillStates(),
            new PositionalSound(TestAudioSystem.Shared, _camera, _root));
    }
}
