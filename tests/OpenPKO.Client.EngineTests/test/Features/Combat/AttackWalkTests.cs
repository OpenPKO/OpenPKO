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
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Contracts.Tables.Rigs;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Combat;

[TestSuite]
[RequireGodotRuntime]
public class AttackWalkTests
{
    private const int ChunkSize = 16;

    private const ushort LandRegion = 0x1;

    private const int LanceTypeId = 1;

    private const int SleepySnailTypeId = 71;

    private const int DefaultSkillId = 28;

    private const uint PlayerWorldId = 1;

    private const uint SnailWorldId = 2;

    private const double BodySecondsLimit = 60;

    private const double ServerAnswerSeconds = 1;

    private static readonly TimeSpan HitWaitLimit = TimeSpan.FromSeconds(1.5);

    private static readonly int[] SwingActions = [7, 8, 9];

    private static readonly System.Numerics.Vector2 PlayerPosition = new(2f, 8f);

    private static readonly System.Numerics.Vector2 SnailPosition = new(12f, 8f);

    private Node3D _root = null!;

    private Character _player = null!;

    private Character _snail = null!;

    private PredictedMotion _motion = null!;

    private SkillEntry _skill = null!;

    private List<int> _begun = null!;

    [BeforeTest]
    public async Task AddWorld()
    {
        _root = AutoFree(new Node3D())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_root);

        var mapGrid = WrittenMap.Read(CreateLandMap());
        var registry = await CreateRegistry(mapGrid);

        _player = await AddShown(registry,
            CreateState(PlayerWorldId, CharacterControlType.Player, LanceTypeId, PlayerPosition));
        _snail = await AddShown(registry,
            CreateState(SnailWorldId, CharacterControlType.Monster, SleepySnailTypeId, SnailPosition));
        _motion = new PredictedMotion(_player, new FakeServerConnection(),
            new Pathfinder(new Walkability(mapGrid, CharacterControlType.Player, MovementTerrain.Land)));
        _skill = (await TestContent.ServerContent.TableReader.ReadSkills())[DefaultSkillId];
        _begun = RecordBegunActions(_player);
    }

    [TestCase]
    public async Task Attack_sent_while_a_move_waits_for_the_server_does_not_swing_before_the_walk_to_the_target()
    {
        _motion.MoveTo(new Vector2(PlayerPosition.X, PlayerPosition.Y + 6f));
        StartAttack();
        await WaitForSeconds(ServerAnswerSeconds);

        AssertThat(_begun).NotContains(SwingActions);

        AnswerAtPlayer(MoveStates.Cancel);
        await WaitForFrames(2);

        AssertThat(_player.Motion.IsMoving).IsTrue();
        AssertThat(_begun).NotContains(SwingActions);
    }

    private void StartAttack()
    {
        _player.Attack.Start(_skill, _snail, TimeSpan.FromSeconds(1));
        _motion.MoveToAttack(_snail, _skill.Id,
            AttackRange.Measure(_player.Entry.Size.Radius, _skill.Target.Distance, _snail.Entry.Size.Radius));
    }

    private void AnswerAtPlayer(MoveStates moveState)
    {
        var position = _player.Motion.MapPosition;

        _motion.Correct(new System.Numerics.Vector2(position.X, position.Y), moveState);
    }

    private static List<int> RecordBegunActions(Character character)
    {
        var begun = new List<int>();

        character.AnimationEvent += (action, name) =>
        {
            if (name == AnimationEvent.Begin)
            {
                begun.Add(action);
            }
        };

        return begun;
    }

    private static async Task<Character> AddShown(CharacterRegistry registry, CharacterState state)
    {
        var character = registry.Add(state, state);
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (!character.IsBodyShown && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }

        AssertThat(character.IsBodyShown).OverrideFailureMessage(
            $"the body of {state.Name} did not show in {BodySecondsLimit} s").IsTrue();

        return character;
    }

    private static async Task WaitForSeconds(double seconds)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(seconds * Stopwatch.Frequency);

        while (Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }
    }

    private static async Task WaitForFrames(int count)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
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

    private static CharacterState CreateState(uint worldId, CharacterControlType controlType, int typeId,
        System.Numerics.Vector2 position)
    {
        return new CharacterState(worldId, controlType, typeId, "Tester", position, 0, 0, 0, 0, string.Empty,
            string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, worldId, "Tester");
    }

    private async Task<CharacterRegistry> CreateRegistry(MapGrid mapGrid)
    {
        var content = TestContent.ServerContent;
        var tables = content.TableReader;
        var camera = new FollowCamera();
        var nameplates = new NameplateLayer
        {
            NameplateScene = GD.Load<PackedScene>("res://Features/Characters/Nameplate.tscn"),
        };
        var effectRenderer = new EffectRenderer();

        _root.AddChild(camera);
        _root.AddChild(nameplates);
        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
        nameplates.Setup(camera, new InputGate(), new Localizer("en"));
        effectRenderer.Setup(content.TextureCache, content.ModelFactory, content.EffectLibrary, tables);
        _root.AddChild(effectRenderer);

        return new CharacterRegistry(_root, nameplates, await tables.ReadCharacters(), content.ModelFactory,
            content.TextureCache, await tables.ReadRigs(), await tables.ReadItems(), await tables.ReadRefineEffects(),
            await tables.ReadGems(), await tables.ReadShips(), await tables.ReadShipParts(), mapGrid,
            effectRenderer, new HitQueue(TimeProvider.System, HitWaitLimit), await tables.ReadSkillStates(),
            new PositionalSound(TestAudioSystem.Shared, camera, _root));
    }
}
