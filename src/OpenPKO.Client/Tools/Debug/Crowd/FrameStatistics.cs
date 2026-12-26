using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Client.Tools.Debug.Crowd;

public record FrameStatistics(double Median, double Percentile99, double Longest, int SlowFrames)
{
    public const double SlowFrameMilliseconds = 33;

    private const int Percentile = 99;

    private const int PercentScale = 100;

    public static FrameStatistics From(IReadOnlyList<double> frameMilliseconds)
    {
        if (frameMilliseconds.Count == 0)
        {
            return new FrameStatistics(0, 0, 0, 0);
        }

        var sorted = frameMilliseconds.Order().ToArray();
        var middle = sorted.Length / 2;
        var median = sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
        var nearestRank = (Percentile * sorted.Length + PercentScale - 1) / PercentScale;

        return new FrameStatistics(median, sorted[nearestRank - 1], sorted[^1],
            sorted.Count(frame => frame > SlowFrameMilliseconds));
    }
}
