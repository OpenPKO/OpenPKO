using Godot;

namespace OpenPKO.Client.UI;

public partial class ToggleFrame : Panel
{
    private const double PulseSeconds = 0.15;

    private const float Inset = 2f;

    private const float CornerLineLengthRatio = 0.3f;

    private const float CornerLineWidthRatio = 0.05f;

    private const float MinCornerLineWidth = 1f;

    private double _pulseTime;

    private bool _isPulsedOut;

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        _pulseTime += delta;

        if (_pulseTime < PulseSeconds)
        {
            return;
        }

        _pulseTime %= PulseSeconds;
        _isPulsedOut = !_isPulsedOut;

        QueueRedraw();
    }

    public override void _Draw()
    {
        var lines = MeasureCornerLines();
        var shadow = GetThemeColor(ToggleFrameStyle.CornerShadowName);
        var corner = GetThemeColor(ToggleFrameStyle.CornerName);

        foreach (var line in lines)
        {
            DrawRect(line.Grow(1f), shadow);
        }

        foreach (var line in lines)
        {
            DrawRect(line, corner);
        }
    }

    private Rect2[] MeasureCornerLines()
    {
        var inset = _isPulsedOut ? Inset - 1f : Inset;
        var side = Mathf.Min(Size.X, Size.Y);
        var length = Mathf.Round(side * CornerLineLengthRatio);
        var width = Mathf.Max(MinCornerLineWidth, Mathf.Round(side * CornerLineWidthRatio));
        var right = Size.X - inset;
        var bottom = Size.Y - inset;

        return
        [
            new Rect2(inset, inset, length, width), new Rect2(inset, inset, width, length),
            new Rect2(right - length, inset, length, width), new Rect2(right - width, inset, width, length),
            new Rect2(inset, bottom - width, length, width), new Rect2(inset, bottom - length, width, length),
            new Rect2(right - length, bottom - width, length, width),
            new Rect2(right - width, bottom - length, width, length),
        ];
    }
}
