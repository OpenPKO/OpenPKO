namespace Top.Client.Tools.Debug.Crowd;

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
    double PipelineCompilations)
{
    public override string ToString()
    {
        return $"{Step}: median {Frames.Median:0.0} ms, p99 {Frames.Percentile99:0.0} ms, "
               + $"longest {Frames.Longest:0.0} ms, over {FrameStatistics.SlowFrameMilliseconds:0} ms {Frames.SlowFrames}, "
               + $"draw median {Draws.Median:0.0} ms, draw p99 {Draws.Percentile99:0.0} ms, "
               + $"GC {Generation0Collections}/{Generation1Collections}/{Generation2Collections}, "
               + $"longest GC pause {LongestCollectionPauseMilliseconds:0.0} ms, GPU {AverageGpuMilliseconds:0.0} ms, "
               + $"draw calls {AverageDrawCalls:0}, pipeline compilations {PipelineCompilations:0}";
    }
}
