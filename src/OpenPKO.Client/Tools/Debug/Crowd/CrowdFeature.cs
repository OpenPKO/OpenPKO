using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.World;

namespace OpenPKO.Client.Tools.Debug.Crowd;

public class CrowdFeature(DebugOverlay overlay) : DebugFeature
{
    private static readonly Vector2I WindowPosition = new Vector2I(320, 64);

    private static readonly Vector2I WindowSize = new Vector2I(700, 420);

    private CrowdWindow? _window;

    private WorldScene? _world;

    private Crowd? _crowd;

    private IReadOnlyList<CrowdSettings> _worldEntryScenes = [];

    public override string DisplayName => "Crowd";

    public override DebugGroup Group => DebugGroup.Characters;

    public override bool IsAvailable(Node? scene)
    {
        return scene is WorldScene { Walkability: not null, Player.IsBodyShown: true };
    }

    public void RunBenchmarkOnWorldEntry(IReadOnlyList<CrowdSettings> scenes)
    {
        _worldEntryScenes = scenes;

        IsOn = true;
    }

    protected override void Enable(Node? scene)
    {
        if (scene is not WorldScene world)
        {
            return;
        }

        _world = world;
        _window = new CrowdWindow { Position = WindowPosition, Size = WindowSize };
        _window.SpawnRequested += () => Spawn(_window!.Settings);
        _window.DespawnRequested += Despawn;
        _window.BenchmarkRequested += () => RunBenchmark(_window!.Settings);
        _window.CloseRequested += TurnOff;

        overlay.AddWindow(_window);

        if (_worldEntryScenes.Count > 0)
        {
            var scenes = _worldEntryScenes;

            _worldEntryScenes = [];

            RunScenes(scenes, 0);
        }
    }

    protected override void Disable()
    {
        Despawn();

        _window?.QueueFree();
        _window = null;
        _world = null;
    }

    private void Spawn(CrowdSettings settings)
    {
        Despawn();

        _crowd = Crowd.Create(_world!, settings);

        _world!.AddChild(_crowd);
    }

    private void Despawn()
    {
        if (GodotObject.IsInstanceValid(_crowd))
        {
            _crowd.Despawn();
            _crowd.QueueFree();
        }

        _crowd = null;
    }

    private CrowdBenchmark RunBenchmark(CrowdSettings settings)
    {
        Spawn(settings);

        var benchmark = CrowdBenchmark.Create(_crowd!);

        benchmark.StepFinished += result => _window?.ShowRow(result.ToString());
        benchmark.Finished += () => _window?.SetBusy(false);

        _window!.ClearRows();
        _window.SetBusy(true);

        _crowd!.AddChild(benchmark);

        return benchmark;
    }

    private void RunScenes(IReadOnlyList<CrowdSettings> scenes, int index)
    {
        if (index >= scenes.Count)
        {
            overlay.GetTree().Quit();

            return;
        }

        RunBenchmark(scenes[index]).Finished += () => RunScenes(scenes, index + 1);
    }

    private void TurnOff()
    {
        IsOn = false;
    }
}
