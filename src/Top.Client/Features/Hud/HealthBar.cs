using Godot;

namespace Top.Client.Features.Hud;

public partial class HealthBar : HudBar
{
    private const float HighTierRatio = 0.5f;

    private const float LowTierRatio = 0.25f;

    private const double TrailHoldSeconds = 0.5;

    private const double TrailFollowSeconds = 0.8;

    private float _trail;

    private Tween? _trailFollow;

    public void ResetTrail()
    {
        _trailFollow?.Kill();
        _trailFollow = null;

        MoveTrail(Ratio);
    }

    protected override void OnRatioChanged()
    {
        _trailFollow?.Kill();
        _trailFollow = null;

        if (Ratio >= _trail || !IsInsideTree())
        {
            _trail = Ratio;

            return;
        }

        _trailFollow = CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _trailFollow.TweenInterval(TrailHoldSeconds);
        _trailFollow.TweenMethod(Callable.From<float>(MoveTrail), _trail, Ratio, TrailFollowSeconds);
    }

    protected override void DrawFill()
    {
        DrawSpan(_trail, GetThemeColor(HudBarStyle.TrailName));
        DrawSpan(Ratio, GetThemeColor(SelectTierColor()));
    }

    private StringName SelectTierColor()
    {
        return Ratio > HighTierRatio ? HudBarStyle.HighName
            : Ratio > LowTierRatio ? HudBarStyle.MiddleName
            : HudBarStyle.LowName;
    }

    private void MoveTrail(float trail)
    {
        _trail = trail;

        QueueRedraw();
    }
}
