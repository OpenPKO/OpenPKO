using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Tools.Debug.Crowd;

namespace OpenPKO.Client.Tests.Tools.Debug.Crowd;

public class FrameStatisticsTests
{
    [Test]
    public void Statistics_of_a_known_list_of_frame_times()
    {
        double[] frames = [16, 40, 12, 14, 33, 15, 34, 13, 16, 100];

        var statistics = FrameStatistics.From(frames);

        Assert.That(statistics.Median, Is.EqualTo(16));
        Assert.That(statistics.Percentile99, Is.EqualTo(100));
        Assert.That(statistics.Longest, Is.EqualTo(100));
        Assert.That(statistics.SlowFrames, Is.EqualTo(3));
    }

    [Test]
    public void The_median_of_an_odd_count_is_the_middle_frame()
    {
        Assert.That(FrameStatistics.From([30, 10, 20]).Median, Is.EqualTo(20));
    }

    [Test]
    public void The_percentile_99_of_a_hundred_frames_is_the_99th_frame()
    {
        var frames = Enumerable.Range(1, 100).Select(frame => (double)frame).ToArray();

        Assert.That(FrameStatistics.From(frames).Percentile99, Is.EqualTo(99));
    }

    [Test]
    public void A_frame_of_exactly_33_ms_is_not_slow()
    {
        Assert.That(FrameStatistics.From([33, 33.1]).SlowFrames, Is.EqualTo(1));
    }

    [Test]
    public void A_list_with_no_frames_gives_zeros()
    {
        Assert.That(FrameStatistics.From([]), Is.EqualTo(new FrameStatistics(0, 0, 0, 0)));
    }
}
