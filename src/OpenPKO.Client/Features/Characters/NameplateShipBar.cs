using Godot;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Characters;

public partial class NameplateShipBar : Control
{
    private const float HighTierRatio = 0.5f;

    private const float LowTierRatio = 0.25f;

    private const float EdgeWidth = 1f;

    private float _ratio;

    public float Ratio
    {
        get => _ratio;
        set
        {
            var clamped = Mathf.Clamp(value, 0f, 1f);

            if (clamped == _ratio)
            {
                return;
            }

            _ratio = clamped;

            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var track = new Rect2(Vector2.Zero, Size).Grow(-EdgeWidth);

        if (track.Size.X <= 0f || track.Size.Y <= 0f)
        {
            return;
        }

        DrawCapsule(new Rect2(Vector2.Zero, Size), GetThemeColor(NameplateStyle.EdgeName));
        DrawCapsule(track, GetThemeColor(NameplateStyle.TrackName));

        if (_ratio > 0f)
        {
            DrawCapsule(track with { Size = track.Size with { X = track.Size.X * _ratio } },
                GetThemeColor(SelectTierColor()));
        }
    }

    private void DrawCapsule(Rect2 area, Color color)
    {
        var shape = CapsuleShape.Build(area);

        DrawColoredPolygon(shape, color);
        DrawPolyline([..shape, shape[0]], color, 1f, true);
    }

    private StringName SelectTierColor()
    {
        return _ratio > HighTierRatio ? NameplateStyle.HighName
            : _ratio > LowTierRatio ? NameplateStyle.MiddleName
            : NameplateStyle.LowName;
    }
}
