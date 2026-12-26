namespace OpenPKO.Client.Tools.Debug.Crowd;

public record BenchmarkResult(
    string Step,
    FrameStatistics Frames,
    FrameStatistics Draws,
    int Generation0Collections,
    int Generation1Collections,
    int Generation2Collections,
    double LongestCollectionPauseMilliseconds,
    double AverageGpuMilliseconds,
    double AverageDrawCalls,
    double PipelineCompilations,
    FrameStatistics EffectProcesses,
    FrameStatistics Simulations,
    double AverageEffects,
    double AverageEffectDraws,
    double AverageInstances)
{
    public override string ToString()
    {
        return $"{Step}: median {Frames.Median:0.0} ms, p99 {Frames.Percentile99:0.0} ms, "
               + $"longest {Frames.Longest:0.0} ms, over {FrameStatistics.SlowFrameMilliseconds:0} ms {Frames.SlowFrames}, "
               + $"draw median {Draws.Median:0.0} ms, draw p99 {Draws.Percentile99:0.0} ms, "
               + $"GC {Generation0Collections}/{Generation1Collections}/{Generation2Collections}, "
               + $"longest GC pause {LongestCollectionPauseMilliseconds:0.0} ms, GPU {AverageGpuMilliseconds:0.0} ms, "
               + $"draw calls {AverageDrawCalls:0}, pipeline compilations {PipelineCompilations:0}, "
               + $"effects median {EffectProcesses.Median:0.00} ms, "
               + $"effects p99 {EffectProcesses.Percentile99:0.00} ms, simulation median {Simulations.Median:0.00} ms, "
               + $"simulation p99 {Simulations.Percentile99:0.00} ms, "
               + $"live effects {AverageEffects:0}, effect draws {AverageEffectDraws:0}, "
               + $"effect instances {AverageInstances:0}";
    }
}
