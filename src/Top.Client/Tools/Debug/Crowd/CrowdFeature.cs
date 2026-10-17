using Godot;
using Top.Client.Features.World;

namespace Top.Client.Tools.Debug.Crowd;

public class CrowdFeature(DebugOverlay overlay) : DebugFeature
{
    private static readonly Vector2I WindowPosition = new Vector2I(320, 64);

    private static readonly Vector2I WindowSize = new Vector2I(700, 420);

    private CrowdWindow? _window;

    private WorldScene? _world;

    private Crowd? _crowd;

    private CrowdSettings? _worldEntryBenchmark;

    public override string DisplayName => "Crowd";

    public override DebugGroup Group => DebugGroup.Characters;

    public override bool IsAvailable(Node? scene)
    {
        return scene is WorldScene { Walkability: not null, Player.IsBodyShown: true };
    }

    public void RunBenchmarkOnWorldEntry(CrowdSettings settings)
    {
        _worldEntryBenchmark = settings;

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
        _window.DisperseRequested += Disperse;
        _window.BenchmarkRequested += () => RunBenchmark(_window!.Settings);
        _window.CloseRequested += TurnOff;

        overlay.AddWindow(_window);

        if (_worldEntryBenchmark is { } settings)
        {
            _worldEntryBenchmark = null;

            RunBenchmark(settings).Finished += () => overlay.GetTree().Quit();
        }
    }

    protected override void Disable()
    {
        Disperse();

        _window?.QueueFree();
        _window = null;
        _world = null;
    }

    private void Spawn(CrowdSettings settings)
    {
        Disperse();

        _crowd = Crowd.Create(_world!, settings);

        _world!.AddChild(_crowd);
    }

    private void Disperse()
    {
        if (GodotObject.IsInstanceValid(_crowd))
        {
            _crowd.Disperse();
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

    private void TurnOff()
    {
        IsOn = false;
    }
}
