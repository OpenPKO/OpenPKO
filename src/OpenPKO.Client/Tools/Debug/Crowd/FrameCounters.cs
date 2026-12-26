using System;
using Godot;
using Monitor = Godot.Performance.Monitor;

namespace OpenPKO.Client.Tools.Debug.Crowd;

public record FrameCounters(
    ulong Microseconds,
    ulong PreDrawMicroseconds,
    ulong PostDrawMicroseconds,
    TimeSpan CollectionPause,
    int Generation0Collections,
    int Generation1Collections,
    int Generation2Collections,
    long AllocatedBytes,
    double CanvasPipelines,
    double MeshPipelines,
    double SurfacePipelines,
    double DrawPipelines,
    double SpecializationPipelines,
    double Nodes,
    int Spawns,
    int Walks)
{
    private const double MicrosecondsPerMillisecond = 1000;

    private const double BytesPerKilobyte = 1024;

    public double MillisecondsSince(FrameCounters previous)
    {
        return ToMilliseconds(Microseconds - previous.Microseconds);
    }

    public double? DrawMillisecondsSince(FrameCounters previous)
    {
        return HasDrawSince(previous) ? ToMilliseconds(PostDrawMicroseconds - PreDrawMicroseconds) : null;
    }

    public double PipelinesSince(FrameCounters previous)
    {
        return CanvasPipelines + MeshPipelines + SurfacePipelines + DrawPipelines + SpecializationPipelines
               - (previous.CanvasPipelines + previous.MeshPipelines + previous.SurfacePipelines
                  + previous.DrawPipelines + previous.SpecializationPipelines);
    }

    public static FrameCounters Read(Crowd crowd, ulong preDrawMicroseconds, ulong postDrawMicroseconds)
    {
        return new FrameCounters(Time.GetTicksUsec(), preDrawMicroseconds, postDrawMicroseconds,
            GC.GetTotalPauseDuration(), GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2),
            GC.GetTotalAllocatedBytes(),
            ReadMonitor(Monitor.PipelineCompilationsCanvas), ReadMonitor(Monitor.PipelineCompilationsMesh),
            ReadMonitor(Monitor.PipelineCompilationsSurface), ReadMonitor(Monitor.PipelineCompilationsDraw),
            ReadMonitor(Monitor.PipelineCompilationsSpecialization), ReadMonitor(Monitor.ObjectNodeCount),
            crowd.SpawnCount, crowd.WalkCount);
    }

    public string FormatSince(FrameCounters previous, double gpuMilliseconds)
    {
        return $"{MillisecondsSince(previous):0.0} ms, {FormatDrawSince(previous)}, GPU {gpuMilliseconds:0.0} ms, "
               + $"GC {Generation0Collections - previous.Generation0Collections}/"
               + $"{Generation1Collections - previous.Generation1Collections}/"
               + $"{Generation2Collections - previous.Generation2Collections} "
               + $"pause {(CollectionPause - previous.CollectionPause).TotalMilliseconds:0.0} ms, "
               + $"allocated {(AllocatedBytes - previous.AllocatedBytes) / BytesPerKilobyte:0} KB, "
               + $"pipelines canvas/mesh/surface/draw/specialization {CanvasPipelines - previous.CanvasPipelines}/"
               + $"{MeshPipelines - previous.MeshPipelines}/{SurfacePipelines - previous.SurfacePipelines}/"
               + $"{DrawPipelines - previous.DrawPipelines}/"
               + $"{SpecializationPipelines - previous.SpecializationPipelines}, "
               + $"nodes {Nodes - previous.Nodes:+0;-0;0}, spawns {Spawns - previous.Spawns}, "
               + $"walks {Walks - previous.Walks}";
    }

    private string FormatDrawSince(FrameCounters previous)
    {
        if (DrawMillisecondsSince(previous) is not { } draw)
        {
            return "no draw";
        }

        return $"process {ToMilliseconds(PreDrawMicroseconds - previous.Microseconds):0.0} ms, "
               + $"draw {draw:0.0} ms, after draw {ToMilliseconds(Microseconds - PostDrawMicroseconds):0.0} ms";
    }

    private bool HasDrawSince(FrameCounters previous)
    {
        return PreDrawMicroseconds >= previous.Microseconds && PostDrawMicroseconds >= PreDrawMicroseconds;
    }

    private static double ToMilliseconds(ulong microseconds)
    {
        return microseconds / MicrosecondsPerMillisecond;
    }

    private static double ReadMonitor(Monitor monitor)
    {
        return Godot.Performance.GetMonitor(monitor);
    }
}
