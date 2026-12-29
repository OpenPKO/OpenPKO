using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.SkillStates;

[TestSuite]
[RequireGodotRuntime]
public class AreaStateLookTests
{
    private const string MapName = "garner";

    private const uint PlayerId = 1;

    private const int LanceTypeId = 1;

    private const int BareHandSkillId = 25;

    private const int HealingSpringStateId = 2;

    private const int AbyssMireStateId = 7;

    private const int WhirlpoolStateId = 12;

    private const int FogStateId = 13;

    private const int SecondWhirlpoolStateId = 144;

    private const int MissingStateId = 250;

    private const string HealingSpringEffect = "spagh";

    private const string WhirlpoolEffect = "eddyc";

    private const string FogEffect = "fogc";

    private const double LoadSecondsLimit = 120;

    private const int SceneChangeFrames = 2;

    private const int SettleFrames = 10;

    private const float CentreTolerance = 0.5f;

    private static readonly System.Numerics.Vector2 StartPosition = new(2300f, 2900f);

    private static readonly System.Numerics.Vector2 CellCorner = new(2302f, 2900f);

    private static readonly Vector2 CellCentre = new(2303f, 2901f);

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private FakeServerConnection _connection = null!;

    private SceneRouter _router = null!;

    [BeforeTest]
    public void StartFromEmptyScene()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _runnerScene = _tree.CurrentScene;

        var emptyScene = new Node();

        _tree.Root.AddChild(emptyScene);
        _tree.CurrentScene = emptyScene;

        _connection = new FakeServerConnection();

        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);
    }

    [AfterTest]
    public async Task RestoreRunnerScene()
    {
        await WaitForFrames(SceneChangeFrames);

        if (_tree.CurrentScene != _runnerScene)
        {
            _tree.CurrentScene?.Free();
        }

        _tree.CurrentScene = _runnerScene;
    }

    [TestCase]
    public async Task A_cell_shows_one_effect_for_each_different_effect_id_at_its_centre()
    {
        var world = await EnterWorld();
        var effectCount = world.EffectRenderer.Manager.EffectCount;
        var whirlpoolKeys = await ReadDrawKeys(WhirlpoolEffect);
        var healingSpringKeys = await ReadDrawKeys(HealingSpringEffect);

        _connection.Publish(new AreaStatesChangedEvent(CellCorner,
        [
            WhirlpoolStateId, SecondWhirlpoolStateId, HealingSpringStateId, AbyssMireStateId, MissingStateId,
        ]));

        await WaitUntil(() => IsDrawn(world, whirlpoolKeys) && IsDrawn(world, healingSpringKeys));

        AssertThat(world.EffectRenderer.Manager.EffectCount - effectCount).IsEqual(2);
        AssertDrawnAtCellCentre(world, whirlpoolKeys);
        AssertDrawnAtCellCentre(world, healingSpringKeys);
    }

    [TestCase]
    public async Task A_new_state_list_replaces_the_cell_effects_and_an_empty_list_removes_them()
    {
        var world = await EnterWorld();
        var effectCount = world.EffectRenderer.Manager.EffectCount;
        var whirlpoolKeys = await ReadDrawKeys(WhirlpoolEffect);
        var fogKeys = await ReadDrawKeys(FogEffect);

        _connection.Publish(new AreaStatesChangedEvent(CellCorner, [WhirlpoolStateId]));

        await WaitUntil(() => IsDrawn(world, whirlpoolKeys));

        _connection.Publish(new AreaStatesChangedEvent(CellCorner, [FogStateId]));

        await WaitUntil(() => IsDrawn(world, fogKeys) && !IsDrawn(world, whirlpoolKeys));

        AssertThat(IsDrawn(world, whirlpoolKeys)).IsFalse();
        AssertThat(world.EffectRenderer.Manager.EffectCount - effectCount).IsEqual(1);

        _connection.Publish(new AreaStatesChangedEvent(CellCorner, []));

        await WaitUntil(() => !IsDrawn(world, fogKeys));

        AssertThat(IsDrawn(world, fogKeys)).IsFalse();
        AssertThat(world.EffectRenderer.Manager.EffectCount).IsEqual(effectCount);
    }

    [TestCase]
    public async Task A_map_change_removes_all_cell_effects()
    {
        var world = await EnterWorld();
        var whirlpoolKeys = await ReadDrawKeys(WhirlpoolEffect);
        var fogKeys = await ReadDrawKeys(FogEffect);

        _connection.Publish(new AreaStatesChangedEvent(CellCorner, [WhirlpoolStateId]));
        _connection.Publish(new AreaStatesChangedEvent(CellCorner + new System.Numerics.Vector2(2f, 0f),
            [FogStateId]));

        await WaitUntil(() => IsDrawn(world, whirlpoolKeys) && IsDrawn(world, fogKeys));

        var previousPlayer = world.Player;

        _connection.Publish(CreateMapEntry());

        await WaitUntil(() => world.Player != null && world.Player != previousPlayer && world.Hud.Visible);
        await WaitForFrames(SettleFrames);

        AssertThat(IsDrawn(world, whirlpoolKeys)).IsFalse();
        AssertThat(IsDrawn(world, fogKeys)).IsFalse();
    }

    private static async Task<HashSet<DrawKey>> ReadDrawKeys(string effectName)
    {
        return (await TestContent.ServerContent.EffectLibrary.ReadParticleEffect(effectName))!
            .Systems.SelectMany(system => system.ModelEffect?.SubEffects.SelectMany(subEffect => subEffect.DrawKeys)
                                          ?? [system.DrawKey!.Value])
            .ToHashSet();
    }

    private static bool IsDrawn(WorldScene world, HashSet<DrawKey> keys)
    {
        return world.EffectRenderer.Manager.Batches.Any(batch => batch.Count > 0 && keys.Contains(batch.Key));
    }

    private static void AssertDrawnAtCellCentre(WorldScene world, HashSet<DrawKey> keys)
    {
        var expected = world.Map.Grid.GroundPointAt(CellCentre);
        var drawn = world.EffectRenderer.Manager.Batches.Where(batch => batch.Count > 0 && keys.Contains(batch.Key))
            .ToArray();

        foreach (var batch in drawn)
        {
            var centre = batch.Bounds.GetCenter();

            AssertThat(new Vector2(centre.X, centre.Z).DistanceTo(new Vector2(expected.X, expected.Z)))
                .OverrideFailureMessage($"the effect is at {centre}, not at the cell centre {expected}")
                .IsLess(CentreTolerance);
        }
    }

    private MapEnteredEvent CreateMapEntry()
    {
        var player = new CharacterState(PlayerId, CharacterControlType.Player, LanceTypeId, "Sailor", StartPosition,
            0, 0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, 1,
            "Sailor");

        return new MapEnteredEvent(MapName, EnterType.Edge, player, new BagSync(null, []), isBagLocked: false, [],
            [], PlayerId)
        {
            SkillBag = new SkillBagChangedEvent(PlayerId, SkillBagSyncType.Initial, BareHandSkillId, []),
        };
    }

    private async Task<WorldScene> EnterWorld()
    {
        var session = new Session
        {
            CurrentServer = new ServerEntry { Name = "Test", Host = "127.0.0.1", Port = ServerEntry.DefaultPort },
        };

        var settings = new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        var mainWindow = AutoFree(new MainWindow())!;
        mainWindow.Setup(settings, _tree.Root, isVsyncDisabledForRun: false, areFpsLimitsIgnored: false);
        _router = new SceneRouter(_tree,
            new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
            Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())), session, _connection,
            TestContent.ServerContent, new WorldCursorService(new CursorSkin()), new Localizer("en"),
            settings, mainWindow,
            new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders), TestAudioSystem.Shared, []);

        _router.GoToWorld(new WorldPayload(CreateMapEntry()));

        await WaitForFrames(SceneChangeFrames);

        var world = (WorldScene)_tree.CurrentScene;

        await WaitUntil(() => world.Player != null && world.Hud.Visible && world.Player.IsBodyShown);

        AssertThat(world.Player != null && world.Hud.Visible).OverrideFailureMessage(
            $"the world did not place the player on {MapName} in {LoadSecondsLimit} s").IsTrue();

        await WaitForFrames(SettleFrames);

        return world;
    }

    private async Task WaitUntil(Func<bool> isDone)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(LoadSecondsLimit * Stopwatch.Frequency);

        while (!isDone() && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }
    }

    private async Task WaitForFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
