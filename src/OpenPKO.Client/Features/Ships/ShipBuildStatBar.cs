using Godot;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Ships;

public partial class ShipBuildStatBar : Control
{
    public float Ratio { get; private set; }

    public float PreviousRatio { get; private set; }

    public void SetRatio(float ratio, float previousRatio)
    {
        Ratio = Mathf.Clamp(ratio, 0f, 1f);
        PreviousRatio = Mathf.Clamp(previousRatio, 0f, 1f);

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Size.X <= 0f || Size.Y <= 0f)
        {
            return;
        }

        var track = CapsuleShape.Build(new Rect2(Vector2.Zero, Size));
        var changeColor = GetThemeColor(Ratio >= PreviousRatio ? ShipBuildStyle.GainName : ShipBuildStyle.LossName);

        DrawColoredPolygon(track, GetThemeColor(ShipBuildStyle.TrackName));
        DrawSpan(track, Mathf.Max(Ratio, PreviousRatio), changeColor);
        DrawSpan(track, Mathf.Min(Ratio, PreviousRatio), GetThemeColor(ShipBuildStyle.FillName));
    }

    private void DrawSpan(Vector2[] track, float ratio, Color color)
    {
        var span = CapsuleShape.Clip(track, Vector2.Right, Size.X * ratio);

        if (ratio > 0f && span.Length >= 3)
        {
            DrawColoredPolygon(span, color);
        }
    }
}
