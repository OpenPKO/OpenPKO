using System;
using Godot;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.World;

public partial class LoadingScreen : Panel
{
    private const double FadeSeconds = 0.3;

    private const double EaseRate = 1.2;

    private const double StageEndGap = 0.1;

    private const double FullProgress = 100;

    private const string ReturnKey = "world.loading.returning";

    private static readonly StageShare[] StageShares =
    [
        new StageShare(MapLoadStage.Tables, "world.loading.tables", 10, IsMeasured: false),
        new StageShare(MapLoadStage.MapFile, "world.loading.map-file", 15, IsMeasured: false),
        new StageShare(MapLoadStage.Materials, "world.loading.materials", 20, IsMeasured: false),
        new StageShare(MapLoadStage.TerrainAndWater, "world.loading.terrain", 25, IsMeasured: false),
        new StageShare(MapLoadStage.SceneObjects, "world.loading.scene-objects", 30, IsMeasured: true)
    ];

    private Localizer _localizer = null!;

    private Tween? _fade;

    private Tween? _destinationFade;

    private double _progress;

    private double _stageStart;

    private double _stageEnd;

    private double _target;

    private bool _isRunning;

    public event Action? FadedOut;

    [Export] public BusyIndicator Diamond { get; set; } = null!;

    [Export] public ProgressBar Bar { get; set; } = null!;

    [Export] public Label StageWord { get; set; } = null!;

    [Export] public Label Percent { get; set; } = null!;

    [Export] public Label Title { get; set; } = null!;

    [Export] public ZoneLine ZoneLine { get; set; } = null!;

    [Export] public Label Tip { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;

        ZoneLine.Setup(localizer);
    }

    public override void _Ready()
    {
        VisibilityChanged += ShowBusyCursor;

        ShowBusyCursor();
    }

    public override void _Process(double delta)
    {
        if (!_isRunning)
        {
            return;
        }

        var eased = _progress + ((_target - _progress) * (1 - Math.Exp(-EaseRate * delta)));

        SetProgress(Math.Max(_progress, Math.Min(eased, _stageEnd - StageEndGap)));
    }

    public new void Show()
    {
        Open();

        _isRunning = true;

        Percent.Show();

        SetStage(StageShares[0].Stage);
    }

    public void Return()
    {
        Open();

        _localizer.Bind(StageWord, Label.PropertyName.Text, ReturnKey);
        Percent.Hide();
    }

    public void SetStage(MapLoadStage stage)
    {
        var stageStart = 0.0;

        foreach (var share in StageShares)
        {
            if (share.Stage == stage)
            {
                _localizer.Bind(StageWord, Label.PropertyName.Text, share.Key);
                _stageStart = stageStart;
                _stageEnd = stageStart + share.Share;
                _target = share.IsMeasured ? _stageStart : _stageEnd;

                return;
            }

            stageStart += share.Share;
        }

        throw new ArgumentOutOfRangeException(nameof(stage), stage, "The loading screen has no share for this stage.");
    }

    public void SetStageFraction(double fraction)
    {
        _target = _stageStart + ((_stageEnd - _stageStart) * Math.Clamp(fraction, 0, 1));
    }

    public void ShowDestination(Destination destination)
    {
        Title.Text = destination.Title;

        ZoneLine.ShowZone(destination.ZoneType);

        _destinationFade?.Kill();
        _destinationFade = CreateTween().SetParallel();
        _destinationFade.TweenProperty(Title, "modulate:a", 1f, FadeSeconds);
        _destinationFade.TweenProperty(ZoneLine, "modulate:a", 1f, FadeSeconds);
    }

    public void ShowTip(string tip)
    {
        Tip.Text = tip;
        Tip.Show();
    }

    public void Finish()
    {
        _isRunning = false;

        SetProgress(FullProgress);

        _fade = CreateTween();
        _fade.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
        _fade.TweenCallback(Callable.From(() =>
        {
            base.Hide();

            FadedOut?.Invoke();
        }));
    }

    public new void Hide()
    {
        _fade?.Kill();
        _destinationFade?.Kill();
        _isRunning = false;

        base.Hide();
    }

    public void Fail()
    {
        _isRunning = false;

        Diamond.IsPulsing = false;

        _localizer.Bind(StageWord, Label.PropertyName.Text, ReturnKey);
        Percent.Hide();
        Bar.ThemeTypeVariation = LoadingScreenStyle.FailedBar;
    }

    private void ShowBusyCursor()
    {
        MouseDefaultCursorShape = Visible ? CursorShape.Busy : CursorShape.Arrow;
    }

    private void Open()
    {
        _fade?.Kill();
        _destinationFade?.Kill();
        _isRunning = false;

        Title.Modulate = Colors.Transparent;
        ZoneLine.Modulate = Colors.Transparent;
        Tip.Hide();

        Modulate = Colors.White;
        Bar.ThemeTypeVariation = LoadingScreenStyle.Bar;
        Diamond.IsPulsing = true;

        SetProgress(0);
        base.Show();
    }

    private void SetProgress(double progress)
    {
        _progress = progress;

        Bar.Value = progress;
        Percent.Text = $"{Math.Floor(progress)}%";
    }

    private record StageShare(MapLoadStage Stage, string Key, double Share, bool IsMeasured);
}
