using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.UI.Cursors;

public class CursorEntries
{
    private readonly IReadOnlyDictionary<string, CursorEntry> _entries;

    private CursorEntries(IReadOnlyDictionary<string, CursorEntry> entries, int scaleFactor)
    {
        _entries = entries;
        ScaleFactor = scaleFactor;
    }

    public int ScaleFactor { get; }

    public static int ScaleFactorFor(float uiScale)
    {
        return Math.Max(1, (int)uiScale);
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
