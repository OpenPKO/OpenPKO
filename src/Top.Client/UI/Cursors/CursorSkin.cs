using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.UI.Theming;
using Top.Logging;

namespace Top.Client.UI.Cursors;

public class CursorSkin
{
    private static readonly Input.CursorShape[] Shapes = Enum.GetValues<Input.CursorShape>();

    private readonly Dictionary<CursorKey, Image[]?> _frames = [];

    private readonly Dictionary<Input.CursorShape, (CursorKey Key, int FrameIndex)> _shown = [];

    private CursorKey? _replacementKey;

    private bool _isReplacingEveryShape;

    private ThemeContext? _context;

    private CursorEntries? _entries;

    private int _scaleFactor;

    private ulong _animationStartMilliseconds;

    private bool _isWatchingTree;

    public void Reload(ThemeContext? context)
    {
        _context = context;
        _entries = null;
        _frames.Clear();
        _animationStartMilliseconds = Time.GetTicksMsec();
        _scaleFactor = CursorEntries.ScaleFactorFor(GetWindowHeight());

        ClearShownShapes();
        WatchTree();

        if (context == null)
        {
            return;
        }

        _entries = CursorEntries.Create(
            ThemeRegistry.All.OfType<CursorStateKey>().ToDictionary(key => key.Name, context.Get), _scaleFactor);

        foreach (var shape in Shapes)
        {
            Show(shape);
        }
    }

    public void Replace(CursorKey? key, bool isEveryShape)
    {
        if (key == _replacementKey && isEveryShape == _isReplacingEveryShape)
        {
            return;
        }

        _replacementKey = key;
        _isReplacingEveryShape = isEveryShape;

        ShowCurrentShape();
    }

    // TODO: On a HiDPI screen (macOS Retina, screen scale 2) the window height is in pixels, so a fullscreen window
    // doubles the cursor, and the OS doubles the cursor image again: the cursor shows 4 times its size. Size the
    // cursor from the UI scale setting of #468, or from the window height in points.
    private static int GetWindowHeight()
    {
        return Engine.GetMainLoop() is SceneTree tree ? tree.Root.Size.Y : 0;
    }

    private Image[]? FramesFor(CursorKey key)
    {
        if (!_frames.TryGetValue(key, out var frames))
        {
            frames = CutFrames(_entries!.Resolve(key)!);
            _frames[key] = frames;
        }

        return frames;
    }

    private CursorKey? KeyShownFor(Input.CursorShape shape)
    {
        if (_replacementKey != null && (_isReplacingEveryShape || shape == Input.CursorShape.Arrow))
        {
            return _replacementKey;
        }

        return CursorKeyResolver.KeyFor(shape);
    }

    private Image[]? CutFrames(CursorEntry entry)
    {
        if (_context!.OpenImage(entry.ImagePath) is not { } image)
        {
            Log.Error($"cursor image {entry.ImagePath} did not load");

            return null;
        }

        var frameCount = Math.Max(1, image.GetWidth() / Math.Max(1, entry.FrameSize.X));
        var frames = new Image[frameCount];

        for (var i = 0; i < frameCount; i++)
        {
            frames[i] = image.GetRegion(new Rect2I(new Vector2I(i * entry.FrameSize.X, 0), entry.FrameSize));

            if (_scaleFactor > 1)
            {
                frames[i].Resize(entry.FrameSize.X * _scaleFactor, entry.FrameSize.Y * _scaleFactor,
                    Image.Interpolation.Nearest);
            }
        }

        return frames;
    }

    private void WatchTree()
    {
        if (_isWatchingTree || Engine.GetMainLoop() is not SceneTree tree)
        {
            return;
        }

        _isWatchingTree = true;

        tree.Root.SizeChanged += ReloadWhenScaleChanges;
        tree.ProcessFrame += ShowCurrentShape;
    }

    private void ReloadWhenScaleChanges()
    {
        if (CursorEntries.ScaleFactorFor(GetWindowHeight()) != _scaleFactor)
        {
            Reload(_context);
        }
    }

    private void ShowCurrentShape()
    {
        Show(Input.GetCurrentCursorShape());
    }

    private void Show(Input.CursorShape shape)
    {
        if (_entries == null)
        {
            return;
        }

        if (KeyShownFor(shape) is not { } key || FramesFor(key) is not { } frames)
        {
            ClearShape(shape);

            return;
        }

        var elapsedMilliseconds = (long)(Time.GetTicksMsec() - _animationStartMilliseconds);
        var pose = _entries.PoseAt(key, frames.Length, elapsedMilliseconds)!.Value;
        var frameIndex = Math.Min(pose.FrameIndex, frames.Length - 1);

        if (_shown.TryGetValue(shape, out var shown) && shown.Key == key && shown.FrameIndex == frameIndex)
        {
            return;
        }

        _shown[shape] = (key, frameIndex);

        Input.SetCustomMouseCursor(frames[frameIndex], shape, pose.Hotspot);
    }

    private void ClearShownShapes()
    {
        foreach (var shape in _shown.Keys)
        {
            Input.SetCustomMouseCursor(null, shape);
        }

        _shown.Clear();
    }

    private void ClearShape(Input.CursorShape shape)
    {
        if (_shown.Remove(shape))
        {
            Input.SetCustomMouseCursor(null, shape);
        }
    }
}
