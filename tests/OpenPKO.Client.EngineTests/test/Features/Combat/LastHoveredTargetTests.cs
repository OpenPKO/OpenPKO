using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.EngineTests.Test.Features.Maps;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts.Assets.Maps;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Combat;

[TestSuite]
[RequireGodotRuntime]
public class LastHoveredTargetTests
{
    private const int ChunkSize = 16;

    private const int LanceTypeId = 1;

    private const int BanditTypeId = 93;

    private const uint PlayerWorldId = 1;

    private const uint BanditWorldId = 2;

    private const double Window = 0.5;

    private const float MaximumDistance = 2.3f;

    private const double StoredTime = 4.0;

    private static readonly TimeSpan HitWaitLimit = TimeSpan.FromSeconds(1.5);

    private static readonly System.Numerics.Vector2 BanditPosition = new System.Numerics.Vector2(8f, 8f);

    private Node3D _root = null!;

    private CharacterRegistry _registry = null!;

    private Character _bandit = null!;

    [BeforeTest]
    public async Task AddBandit()
    {
        _root = AutoFree(new Node3D())!;

        var camera = new FollowCamera();

        _root.AddChild(camera);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_root);

        _registry = await CreateRegistry(camera);

        var player = CreateState(PlayerWorldId, CharacterControlType.Player, LanceTypeId,
            new System.Numerics.Vector2(2f, 2f));

        _bandit = _registry.Add(CreateState(BanditWorldId, CharacterControlType.Monster, BanditTypeId, BanditPosition),
            player);
    }

    [TestCase]
    public void A_click_near_the_target_in_the_window_finds_it()
    {
        var lastHoveredTarget = Store(_bandit);

        AssertThat(lastHoveredTarget.FindNear(new Vector2(10.2f, 8f), StoredTime + Window)).IsSame(_bandit);
    }

    [TestCase]
    public void A_click_after_the_window_finds_no_target()
    {
        var lastHoveredTarget = Store(_bandit);

        AssertThat(lastHoveredTarget.FindNear(new Vector2(8f, 8f), StoredTime + Window + 0.01)).IsNull();
    }

    [TestCase]
    public void A_click_far_from_the_target_finds_no_target()
    {
        var lastHoveredTarget = Store(_bandit);

        AssertThat(lastHoveredTarget.FindNear(new Vector2(10.4f, 8f), StoredTime)).IsNull();
    }

    [TestCase]
    public void The_distance_uses_the_position_of_the_target_at_the_click()
    {
        var lastHoveredTarget = Store(_bandit);

        _bandit.Motion.SnapTo(new Vector2(14f, 8f));

        AssertThat(lastHoveredTarget.FindNear(new Vector2(13f, 8f), StoredTime)).IsSame(_bandit);
    }

    [TestCase]
    public async Task A_target_that_left_the_view_is_not_found()
    {
        var lastHoveredTarget = Store(_bandit);

        _registry.Remove(BanditWorldId);

        AssertThat(lastHoveredTarget.FindNear(new Vector2(8f, 8f), StoredTime)).IsNull();

        var tree = (SceneTree)Engine.GetMainLoop();

        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        AssertThat(lastHoveredTarget.FindNear(new Vector2(8f, 8f), StoredTime)).IsNull();
    }

    [TestCase]
    public void No_stored_target_finds_no_target()
    {
        AssertThat(new LastHoveredTarget(Window, MaximumDistance).FindNear(new Vector2(8f, 8f), StoredTime)).IsNull();
    }

    private static LastHoveredTarget Store(Character target)
    {
        var lastHoveredTarget = new LastHoveredTarget(Window, MaximumDistance);

        lastHoveredTarget.Store(target, StoredTime);

        return lastHoveredTarget;
    }

    private static CharacterState CreateState(uint worldId, CharacterControlType controlType, int typeId,
        System.Numerics.Vector2 position)
    {
        return new CharacterState(worldId, controlType, typeId, "Tester", position, 0, 0, 0, 0, string.Empty,
            string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, worldId, "Tester");
    }

    private async Task<CharacterRegistry> CreateRegistry(FollowCamera camera)
    {
        var content = TestContent.ServerContent;
        var tables = content.TableReader;
        var map = new MapFile(ChunkSize, ChunkSize, ChunkSize);
        var nameplates = new NameplateLayer
        {
            NameplateScene = GD.Load<PackedScene>("res://Features/Characters/Nameplate.tscn"),
        };
        var effectRenderer = new EffectRenderer();

        map.Chunks[0, 0] = new MapChunk(ChunkSize);

        _root.AddChild(nameplates);
        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
        nameplates.Setup(camera, new InputGate(), new Localizer("en"));
        effectRenderer.Setup(content.TextureCache, content.ModelFactory, content.EffectLibrary, tables);
        _root.AddChild(effectRenderer);

        return new CharacterRegistry(_root, nameplates, await tables.ReadCharacters(), content.ModelFactory,
            content.TextureCache, await tables.ReadRigs(), await tables.ReadItems(), await tables.ReadRefineEffects(),
            await tables.ReadGems(), await tables.ReadShips(), await tables.ReadShipParts(), WrittenMap.Read(map),
            effectRenderer, new HitQueue(TimeProvider.System, HitWaitLimit), await tables.ReadSkillStates(),
            new PositionalSound(TestAudioSystem.Shared, camera, _root));
    }
}
