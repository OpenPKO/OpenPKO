using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI.Cursors;

public class CursorEntry(ThemeCursor cursor, int scaleFactor = 1)
{
    private readonly IReadOnlyList<int>? _steps = cursor.Steps;

    private readonly IReadOnlyList<int>? _durations = cursor.Durations;

    public string ImagePath { get; } = cursor.ImagePath;

    public Vector2I FrameSize { get; } = cursor.FrameSize;

    public IReadOnlyList<Vector2I> Hotspots { get; } = cursor.Hotspots;

    public CursorPose PoseAt(int frameCount, long elapsedMilliseconds)
    {
        var stepCount = _steps?.Count ?? frameCount;

        if (_durations == null || stepCount == 0)
        {
            return CreatePose(0);
        }

        var total = 0L;

        for (var step = 0; step < stepCount; step++)
        {
            total += DurationOf(step);
        }

        if (total <= 0)
        {
            return CreatePose(0);
        }

        var position = elapsedMilliseconds % total;

        for (var step = 0; step < stepCount; step++)
        {
            var duration = DurationOf(step);

            if (position < duration)
            {
                return CreatePose(step);
            }

            position -= duration;
        }

        return CreatePose(0);
    }

    private int DurationOf(int step)
    {
        return _durations![Math.Min(step, _durations.Count - 1)];
    }

    private CursorPose CreatePose(int step)
    {
        var frameIndex = _steps?[step] ?? step;

        var hotspot = Hotspots[Math.Min(frameIndex, Hotspots.Count - 1)];

        return new CursorPose(frameIndex, hotspot * scaleFactor);
    }
}
