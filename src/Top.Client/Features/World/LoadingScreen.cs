using System;
using Godot;
using Top.Client.Features.Maps;
using Top.Client.UI;
using Top.Client.UI.Localization;

namespace Top.Client.Features.World;

public partial class LoadingScreen : Panel
{
    private const double FadeSeconds = 0.3;

    private const double EaseRate = 1.2;

    private const double StageEndGap = 0.1;

    private const double FullProgress = 100;

    private const string ReturnKey = "world.loading.returning";

    private static readonly StageShare[] StageShares =
    [
        new StageShare(MapLoadStage.Tables, "world.loading.tables", 5),
        new StageShare(MapLoadStage.MapFile, "world.loading.map-file", 10),
        new StageShare(MapLoadStage.Materials, "world.loading.materials", 10),
        new StageShare(MapLoadStage.ModelCache, "world.loading.models", 60),
        new StageShare(MapLoadStage.TerrainAndWater, "world.loading.terrain", 15)
    ];

    private Localizer _localizer = null!;

    private Tween? _fade;

    private Tween? _destinationFade;

    private double _progress;

    private double _stageEnd;

    private bool _isRunning;

    [Export] public BusyIndicator Diamond { get; set; } = null!;

    [Export] public ProgressBar Bar { get; set; } = null!;

    [Export] public Label StageWord { get; set; } = null!;

    [Export] public Label Percent { get; set; } = null!;

    [Export] public Label Title { get; set; } = null!;

    [Export] public Control ZoneLine { get; set; } = null!;

    [Export] public Label ZoneTypeWord { get; set; } = null!;

    [Export] public Label ZoneSeparator { get; set; } = null!;

    [Export] public Label ZoneRuleWord { get; set; } = null!;

    [Export] public Label Tip { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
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

        var eased = _progress + ((_stageEnd - _progress) * (1 - Math.Exp(-EaseRate * delta)));

        ShowProgress(Math.Max(_progress, Math.Min(eased, _stageEnd - StageEndGap)));
    }

    public new void Show()
    {
        Open();

        _isRunning = true;

        Percent.Show();

        ShowStage(StageShares[0].Stage);
    }

    public void Return()
    {
        Open();

        _localizer.Bind(StageWord, Label.PropertyName.Text, ReturnKey);
        Percent.Hide();
    }

    public void ShowStage(MapLoadStage stage)
    {
        var stageEnd = 0.0;

        foreach (var share in StageShares)
        {
            stageEnd += share.Share;

            if (share.Stage == stage)
            {
                _localizer.Bind(StageWord, Label.PropertyName.Text, share.Key);
                _stageEnd = stageEnd;

                return;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(stage), stage, "The loading screen has no share for this stage.");
    }

    public void ShowDestination(Destination destination)
    {
        Title.Text = destination.Title;

        ZoneTypeWord.Visible = destination.ZoneType != null;
        ZoneSeparator.Visible = destination.ZoneType != null;

        if (destination.ZoneType is { } type)
        {
            ShowZoneWord(ZoneTypeWord, ToZoneWord(type));
        }

        ShowZoneWord(ZoneRuleWord, ToZoneWord(destination.ZoneRule));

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

        ShowProgress(FullProgress);

        _fade = CreateTween();
        _fade.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
        _fade.TweenCallback(Callable.From(() => base.Hide()));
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

    private static ZoneWord ToZoneWord(ZoneType type)
    {
        return type switch
        {
            ZoneType.City => new ZoneWord("world.loading.zone-city", LoadingScreenStyle.CityZoneWord),
            ZoneType.Field => new ZoneWord("world.loading.zone-field", LoadingScreenStyle.FieldZoneWord),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "The loading screen has no word for this type.")
        };
    }

    private static ZoneWord ToZoneWord(ZoneRule rule)
    {
        return rule switch
        {
            ZoneRule.Safe => new ZoneWord("world.loading.zone-safe", LoadingScreenStyle.SafeZoneWord),
            ZoneRule.PlayerKilling => new ZoneWord("world.loading.zone-player-killing", LoadingScreenStyle.BattleZoneWord),
            ZoneRule.Battle => new ZoneWord("world.loading.zone-battle", LoadingScreenStyle.BattleZoneWord),
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "The loading screen has no word for this rule.")
        };
    }

    private void ShowZoneWord(Label label, ZoneWord word)
    {
        _localizer.Bind(label, Label.PropertyName.Text, word.Key);
        label.ThemeTypeVariation = word.ThemeType;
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

        ShowProgress(0);
        base.Show();
    }

    private void ShowProgress(double progress)
    {
        _progress = progress;

        Bar.Value = progress;
        Percent.Text = $"{Math.Floor(progress)}%";
    }

    private record StageShare(MapLoadStage Stage, string Key, double Share);

    private record ZoneWord(string Key, StringName ThemeType);
}
