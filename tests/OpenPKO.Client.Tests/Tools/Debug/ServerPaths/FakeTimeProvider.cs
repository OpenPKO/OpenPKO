using System;

namespace OpenPKO.Client.Tests.Tools.Debug.ServerPaths;

public class FakeTimeProvider : TimeProvider
{
    private long _timestamp;

    public FakeTimeProvider(TimeZoneInfo localTimeZone = null)
    {
        LocalTimeZone = localTimeZone ?? TimeZoneInfo.Utc;
    }

    public override TimeZoneInfo LocalTimeZone { get; }

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        return _timestamp;
    }

    public void Advance(TimeSpan time)
    {
        _timestamp += time.Ticks;
    }
}
