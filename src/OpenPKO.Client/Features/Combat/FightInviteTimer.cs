using Godot;

namespace OpenPKO.Client.Features.Combat;

public partial class FightInviteTimer : Control
{
    private const float RingWidth = 3f;

    private const int PointCount = 64;

    private float _timeLeft = 1f;

    public void SetTimeLeft(float timeLeft)
    {
        if (timeLeft == _timeLeft)
        {
            return;
        }

        _timeLeft = timeLeft;

        QueueRedraw();
    }

    public override void _Draw()
    {
        var centre = Size / 2f;
        var radius = (Mathf.Min(Size.X, Size.Y) - RingWidth) / 2f;
        var top = -Mathf.Pi / 2f;

        DrawArc(centre, radius, 0f, Mathf.Tau, PointCount,
            GetThemeColor(FightInviteWindowStyle.TimerTrackColorName), RingWidth, true);

        if (_timeLeft > 0f)
        {
            DrawArc(centre, radius, top, top + (Mathf.Tau * _timeLeft), PointCount,
                GetThemeColor(FightInviteWindowStyle.TimerFillColorName), RingWidth, true);
        }
    }
}
