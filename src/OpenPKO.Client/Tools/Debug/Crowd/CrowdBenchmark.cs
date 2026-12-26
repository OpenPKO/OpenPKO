using System;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Logging;

namespace OpenPKO.Client.Tools.Debug.Crowd;

public partial class CrowdBenchmark : Node
{
    private const double NamesHeldSeconds = 10;

    private const double MicrosecondsPerSecond = 1_000_000;

    private Crowd _crowd = null!;

    private Rid _viewport;

    private BenchmarkStep _step;

    private BenchmarkRecorder _recorder = null!;

    private ulong _stepStartMicroseconds;

    private FrameCounters? _lastCounters;

    private ulong _preDrawMicroseconds;

    private ulong _postDrawMicroseconds;

    public event Action<BenchmarkResult>? StepFinished;

    public event Action? Finished;

    public static CrowdBenchmark Create(Crowd crowd)
    {
        return new CrowdBenchmark
        {
            Name = nameof(CrowdBenchmark),
            ProcessPriority = int.MinValue,
            _crowd = crowd
        };
    }

    public override void _Ready()
    {
        _viewport = GetTree().Root.GetViewportRid();

        RenderingServer.ViewportSetMeasureRenderTime(_viewport, true);
        RenderingServer.FramePreDraw += ReadPreDrawTime;
        RenderingServer.FramePostDraw += ReadPostDrawTime;

        Log.Info($"crowd benchmark started with {_crowd.Settings}, window focused: {DisplayServer.WindowIsFocused()}, "
                 + $"vsync: {DisplayServer.WindowGetVsyncMode()}");

        BeginStep(BenchmarkStep.Spawn, Time.GetTicksUsec());
    }

    public override void _ExitTree()
    {
        Input.ActionRelease(InputActionName.ShowAllNames);

        RenderingServer.FramePreDraw -= ReadPreDrawTime;
        RenderingServer.FramePostDraw -= ReadPostDrawTime;
    }

    public override void _Process(double delta)
    {
        var counters = FrameCounters.Read(_crowd, _preDrawMicroseconds, _postDrawMicroseconds);
        var now = counters.Microseconds;

        if (_lastCounters is { } last)
        {
            var frameMilliseconds = counters.MillisecondsSince(last);
            var gpuMilliseconds = RenderingServer.ViewportGetMeasuredRenderTimeGpu(_viewport);

            _recorder.Add(frameMilliseconds, counters.DrawMillisecondsSince(last),
                counters.CollectionPause - last.CollectionPause, gpuMilliseconds,
                Godot.Performance.GetMonitor(Godot.Performance.Monitor.RenderTotalDrawCallsInFrame),
                counters.PipelinesSince(last), EffectCounters.Read(_crowd.EffectRenderer));

            if (frameMilliseconds > FrameStatistics.SlowFrameMilliseconds)
            {
                Log.Info($"crowd benchmark slow frame {_step}: {counters.FormatSince(last, gpuMilliseconds)}");
            }
        }

        _lastCounters = counters;

        if (IsStepDone(now))
        {
            FinishStep(now);
        }
    }

    private void ReadPreDrawTime()
    {
        _preDrawMicroseconds = Time.GetTicksUsec();
    }

    private void ReadPostDrawTime()
    {
        _postDrawMicroseconds = Time.GetTicksUsec();
    }

    private bool IsStepDone(ulong now)
    {
        return _step switch
        {
            BenchmarkStep.Spawn => _crowd.IsSpawned,
            BenchmarkStep.Idle or BenchmarkStep.SecondIdle =>
                now - _stepStartMicroseconds >= _crowd.Settings.IdleSeconds * MicrosecondsPerSecond,
            BenchmarkStep.NamesHeld => now - _stepStartMicroseconds >= NamesHeldSeconds * MicrosecondsPerSecond,
            BenchmarkStep.LookChange => !_crowd.IsChangingLooks && _recorder.FrameCount > 0,
            _ => _recorder.FrameCount > 0
        };
    }

    private void FinishStep(ulong now)
    {
        var result = _recorder.Finish();

        Log.Info($"crowd benchmark {result}, {(now - _stepStartMicroseconds) / MicrosecondsPerSecond:0.00} s");

        StepFinished?.Invoke(result);

        var next = _step + 1;

        if (Enum.IsDefined(next) && _step != _crowd.Settings.LastStep)
        {
            BeginStep(next, now);

            return;
        }

        Finished?.Invoke();
        QueueFree();
    }

    private void BeginStep(BenchmarkStep step, ulong now)
    {
        _step = step;
        _recorder = new BenchmarkRecorder(step.ToString());
        _stepStartMicroseconds = now;

        switch (step)
        {
            case BenchmarkStep.NamesHeld:
                Input.ActionPress(InputActionName.ShowAllNames);
                break;
            case BenchmarkStep.NamesReleased:
                Input.ActionRelease(InputActionName.ShowAllNames);
                break;
            case BenchmarkStep.LookChange:
                _crowd.ChangeLooks();
                break;
        }
    }
}
