using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Hud;

public partial class ZoneBanner : Control
{
    private const double FadeInSeconds = 0.3;

    private const double SpacingSeconds = 0.9;

    private const double StaySeconds = 2.5;

    private const double FadeOutSeconds = 0.6;

    private const float StartScale = 0.55f;

    private const float EndScale = 1.04f;

    private const float StartSpacing = 0.46f;

    private const float RestSpacing = 0.14f;

    private const float EndSpacing = 0.46f;

    private const string LevelUpTitleKey = "hud.level-up.title";

    private Localizer _localizer = null!;

    private Tween? _showing;

    [Export] public ZoneLine ZoneLine { get; set; } = null!;

    [Export] public ZoneBannerTitle Title { get; set; } = null!;

    [Export] public Panel Background { get; set; } = null!;

    [Export] public Panel TopLine { get; set; } = null!;

    [Export] public Panel BottomLine { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
        ZoneLine.Setup(localizer);
    }

    public void ShowDestination(Destination destination)
    {
        var hasType = destination.ZoneType != null;

        ZoneLine.ShowZone(destination.ZoneType);
        SetLines(hasType ? ToLine(destination.ZoneRule) : null);

        Play(destination.Title);
    }

    public void ShowLevelUp(int level)
    {
        ZoneLine.ShowLevelUp();
        SetLines(ZoneBannerStyle.LevelUpLine);

        Play(_localizer.Text(LevelUpTitleKey, new Dictionary<string, object> { ["level"] = level }));
    }

    public void ShowTitle(string title)
    {
        ZoneLine.Hide();
        SetLines(ZoneBannerStyle.Line);

        Play(title);
    }

    public new void Hide()
    {
        _showing?.Kill();

        base.Hide();
    }

    private static StringName ToLine(ZoneRule rule)
    {
        return rule switch
        {
            ZoneRule.Safe => ZoneBannerStyle.SafeLine,
            ZoneRule.PlayerKilling => ZoneBannerStyle.PlayerKillingLine,
            ZoneRule.Battle => ZoneBannerStyle.BattleLine,
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "The zone banner has no line for this rule.")
        };
    }

    private static float ToAddedPixels(float em, int fontSize)
    {
        return (em - RestSpacing) * fontSize;
    }

    private void SetLines(StringName? line)
    {
        TopLine.Visible = line != null;
        BottomLine.Visible = line != null;

        if (line != null)
        {
            TopLine.ThemeTypeVariation = line;
            BottomLine.ThemeTypeVariation = line;
        }
    }

    private void SetBandScale(float scale)
    {
        Background.Scale = new Vector2(scale, 1f);
        TopLine.Scale = new Vector2(scale, 1f);
        BottomLine.Scale = new Vector2(scale, 1f);
    }

    private void Play(string title)
    {
        _showing?.Kill();

        Title.Text = title;

        var fontSize = Title.FontSize;
        var spacing = new NodePath(ZoneBannerTitle.PropertyName.AddedLetterSpacing);
        var fadeOutDelay = FadeInSeconds + StaySeconds;

        Title.AddedLetterSpacing = ToAddedPixels(StartSpacing, fontSize);
        Modulate = new Color(Modulate, 0f);
        SetBandScale(StartScale);
        base.Show();

        _showing = CreateTween().SetParallel();
        _showing.TweenProperty(this, "modulate:a", 1f, FadeInSeconds)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _showing.TweenMethod(Callable.From<float>(SetBandScale), StartScale, 1f, FadeInSeconds)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _showing.TweenProperty(Title, spacing, ToAddedPixels(RestSpacing, fontSize), SpacingSeconds)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _showing.TweenProperty(this, "modulate:a", 0f, FadeOutSeconds).SetDelay(fadeOutDelay)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _showing.TweenMethod(Callable.From<float>(SetBandScale), 1f, EndScale, FadeOutSeconds)
            .SetDelay(fadeOutDelay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _showing.TweenProperty(Title, spacing, ToAddedPixels(EndSpacing, fontSize), FadeOutSeconds)
            .SetDelay(fadeOutDelay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _showing.TweenCallback(Callable.From(base.Hide)).SetDelay(fadeOutDelay + FadeOutSeconds);
    }
}
