using System;
using System.Linq;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.SkillStates;

public record SkillState(SkillStateEntry Entry, int Level, TimeSpan? TimeLeft, DateTime ReceivedAt,
    TimeSpan? Duration = null)
{
    private static readonly TimeSpan EndTolerance = TimeSpan.FromSeconds(2);

    public int Id => Entry.Id;

    public string? IconPath => Entry.LevelIconPaths.FirstOrDefault() is { } first
        ? Entry.LevelIconPaths.ElementAtOrDefault(Level - 1) ?? first
        : null;

    public TimeSpan? MeasureTimeLeft(DateTime now)
    {
        if (TimeLeft is not { } timeLeft)
        {
            return null;
        }

        var left = timeLeft - (now - ReceivedAt);

        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    public bool HasSameLevelAndTime(SkillState other)
    {
        if (Level != other.Level || Duration != other.Duration)
        {
            return false;
        }

        if (TimeLeft is not { } timeLeft || other.TimeLeft is not { } otherTimeLeft)
        {
            return TimeLeft == other.TimeLeft;
        }

        return (ReceivedAt + timeLeft - (other.ReceivedAt + otherTimeLeft)).Duration() < EndTolerance;
    }

    public float MeasureFill(DateTime now)
    {
        if (MeasureTimeLeft(now) is not { } left || Duration is not { } duration)
        {
            return 0f;
        }

        return duration > TimeSpan.Zero ? Math.Clamp(1f - (float)(left / duration), 0f, 1f) : 1f;
    }
}
