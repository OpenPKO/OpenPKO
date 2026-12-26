using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Client.Tools.Debug.Crowd;

public class BenchmarkRecorder(string step)
{
    private readonly List<double> _frames = [];

    private readonly List<double> _draws = [];

    private readonly List<double> _effectProcesses = [];

    private readonly List<double> _simulations = [];

    private readonly int _generation0AtStart = GC.CollectionCount(0);

    private readonly int _generation1AtStart = GC.CollectionCount(1);

    private readonly int _generation2AtStart = GC.CollectionCount(2);

    private TimeSpan _longestCollectionPause;

    private double _gpuTotal;

    private double _drawCallTotal;

    private double _pipelineCompilations;

    private double _effectTotal;

    private double _effectDrawTotal;

    private double _instanceTotal;

    public int FrameCount => _frames.Count;

    public void Add(double frameMilliseconds, double? drawMilliseconds, TimeSpan collectionPause,
        double gpuMilliseconds, double drawCalls, double pipelineCompilations, EffectCounters effects)
    {
        _frames.Add(frameMilliseconds);
        _effectProcesses.Add(effects.ProcessMilliseconds);
        _simulations.Add(effects.SimulationMilliseconds);

        if (drawMilliseconds is { } draw)
        {
            _draws.Add(draw);
        }

        _gpuTotal += gpuMilliseconds;
        _drawCallTotal += drawCalls;
        _pipelineCompilations += pipelineCompilations;
        _effectTotal += effects.EffectCount;
        _effectDrawTotal += effects.DrawCount;
        _instanceTotal += effects.InstanceCount;

        if (collectionPause > _longestCollectionPause)
        {
            _longestCollectionPause = collectionPause;
        }
    }

    public BenchmarkResult Finish()
    {
        var frameCount = Math.Max(_frames.Count, 1);

        return new BenchmarkResult(step, FrameStatistics.From(_frames), FrameStatistics.From(_draws),
            GC.CollectionCount(0) - _generation0AtStart,
            GC.CollectionCount(1) - _generation1AtStart,
            GC.CollectionCount(2) - _generation2AtStart,
            _longestCollectionPause.TotalMilliseconds, _gpuTotal / frameCount, _drawCallTotal / frameCount,
            _pipelineCompilations, FrameStatistics.From(_effectProcesses), FrameStatistics.From(_simulations),
            _effectTotal / frameCount, _effectDrawTotal / frameCount, _instanceTotal / frameCount);
    }
}
