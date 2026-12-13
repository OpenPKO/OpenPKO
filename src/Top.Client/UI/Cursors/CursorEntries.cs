using System;
using System.Collections.Generic;
using System.Linq;
using Top.Client.UI.Theming;

namespace Top.Client.UI.Cursors;

public class CursorEntries
{
    // TODO: Read the base height from the project setting display/window/size/viewport_height.
    private const int BaseWindowHeight = 1080;

    private readonly IReadOnlyDictionary<string, CursorEntry> _entries;

    private CursorEntries(IReadOnlyDictionary<string, CursorEntry> entries, int scaleFactor)
    {
        _entries = entries;
        ScaleFactor = scaleFactor;
    }

    public int ScaleFactor { get; }

    public static int ScaleFactorFor(int windowHeight)
    {
        return Math.Max(1, windowHeight / BaseWindowHeight);
    }

    public static CursorEntries Create(IReadOnlyDictionary<string, ThemeCursor> cursors, int scaleFactor = 1)
    {
        return new CursorEntries(
            cursors.ToDictionary(cursor => cursor.Key, cursor => new CursorEntry(cursor.Value, scaleFactor)),
            scaleFactor);
    }

    public CursorEntry? Resolve(CursorKey key)
    {
        for (var current = key; current != null; current = current.Fallback)
        {
            if (_entries.TryGetValue(current.Name, out var entry))
            {
                return entry;
            }
        }

        return _entries.GetValueOrDefault(CursorKey.Normal.Name);
    }

    public CursorPose? PoseAt(CursorKey key, int frameCount, long elapsedMilliseconds)
    {
        return Resolve(key)?.PoseAt(frameCount, elapsedMilliseconds);
    }
}
