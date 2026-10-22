using Godot;

namespace Top.Client.Features.Hud;

public partial class HealthBar : HudBar
{
    private const float HighTierFraction = 0.5f;

    private const float LowTierFraction = 0.25f;

    private const double TrailHoldSeconds = 0.5;

    private const double TrailFollowSeconds = 0.8;

    private float _trail;

    private Tween? _trailFollow;

    protected override void OnFractionChanged()
    {
        _trailFollow?.Kill();
        _trailFollow = null;

        if (Fraction >= _trail || !IsInsideTree())
        {
            _trail = Fraction;

            return;
        }

        _trailFollow = CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _trailFollow.TweenInterval(TrailHoldSeconds);
        _trailFollow.TweenMethod(Callable.From<float>(MoveTrail), _trail, Fraction, TrailFollowSeconds);
    }

    protected override void DrawFill()
    {
        DrawSpan(_trail, GetThemeColor(HudBarStyle.TrailName));
        DrawSpan(Fraction, GetThemeColor(SelectTierColor()));
    }

    private StringName SelectTierColor()
    {
        return Fraction > HighTierFraction ? HudBarStyle.HighName
            : Fraction > LowTierFraction ? HudBarStyle.MiddleName
            : HudBarStyle.LowName;
    }

    private void MoveTrail(float trail)
    {
        _trail = trail;

        QueueRedraw();
    }
}
