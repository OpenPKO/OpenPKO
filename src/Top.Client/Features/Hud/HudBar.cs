using System.Globalization;
using Godot;
using Top.Client.UI;

namespace Top.Client.Features.Hud;

public partial class HudBar : Control
{
    private float _fraction;

    [Export] public Control? Tip { get; set; }

    [Export] public Label? AmountLabel { get; set; }

    public float Fraction
    {
        get => _fraction;
        set
        {
            var clamped = Mathf.Clamp(value, 0f, 1f);

            if (clamped == _fraction)
            {
                return;
            }

            _fraction = clamped;

            OnFractionChanged();
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        if (Tip == null)
        {
            return;
        }

        Tip.Hide();

        MouseEntered += Tip.Show;
        MouseExited += Tip.Hide;
    }

    public override bool _HasPoint(Vector2 point)
    {
        var margin = GetThemeConstant(HudBarStyle.HoverMarginName);

        return new Rect2(0f, -margin, Size.X, Size.Y + (2 * margin)).HasPoint(point);
    }

    public override void _Draw()
    {
        if (Size.X <= 0f || Size.Y <= 0f)
        {
            return;
        }

        var track = BuildShape(Size.X);

        DrawColoredPolygon(track, GetThemeColor(HudBarStyle.TrackName));

        DrawFill();

        var highlightHeight = GetThemeConstant(HudBarStyle.HighlightHeightName);

        if (highlightHeight > 0)
        {
            DrawColoredPolygon(CapsuleShape.Clip(track, Vector2.Down, highlightHeight),
                GetThemeColor(HudBarStyle.HighlightName));
        }
    }

    public void UpdateAmount(int current, int maximum)
    {
        Fraction = maximum > 0 ? (float)current / maximum : 0f;

        AmountLabel?.Text = string.Create(CultureInfo.InvariantCulture, $"{current} / {maximum}");
    }

    protected virtual void OnFractionChanged()
    {
    }

    protected virtual void DrawFill()
    {
        DrawSpan(Fraction, GetThemeColor(HudBarStyle.FillName));
    }

    protected void DrawSpan(float fraction, Color color)
    {
        var width = Size.X * fraction;

        if (width > 0f)
        {
            DrawColoredPolygon(BuildShape(width), color);
        }
    }

    private Vector2[] BuildShape(float width)
    {
        return CapsuleShape.Build(new Rect2(0f, 0f, width, Size.Y));
    }
}
