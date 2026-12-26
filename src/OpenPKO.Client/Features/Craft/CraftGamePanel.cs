using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Craft;

public partial class CraftGamePanel : PanelContainer
{
    private Localizer _localizer = null!;

    private CraftGame? _game;

    private string? _gameScenePath;

    private CraftGamePhase? _shownPhase;

    private CraftResult? _shownResult;

    private int? _shownSeconds;

    [Export] public Label Title { get; set; } = null!;

    [Export] public Label Time { get; set; } = null!;

    [Export] public Label ResultLabel { get; set; } = null!;

    [Export] public Container GameArea { get; set; } = null!;

    [Export] public Control ProgressRow { get; set; } = null!;

    [Export] public ProgressBar ProgressLine { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void ShowSkill(CraftSkillDefinition definition)
    {
        _localizer.Bind(Title, Label.PropertyName.Text, $"craft.game.{definition.TextKeyPart}");
        _shownPhase = null;
        _shownResult = null;
        _shownSeconds = null;

        if (_gameScenePath == definition.GameScenePath)
        {
            return;
        }

        _game?.QueueFree();

        var gameScene = GD.Load<PackedScene>(definition.GameScenePath);

        _game = gameScene.Instantiate<CraftGame>();

        // Without this, the garbage collector can free the packed scene while Instantiate still runs in the engine.
        GC.KeepAlive(gameScene);

        _gameScenePath = definition.GameScenePath;
        _game.Setup(_localizer);
        GameArea.AddChild(_game);
        ProgressRow.Visible = !_game.HasRunBar;
    }

    public void ShowSession(CraftSession session)
    {
        if (_game == null)
        {
            return;
        }

        var phase = PhaseOf(session);

        _shownSeconds = null;

        if (phase != _shownPhase || session.GameResult != _shownResult)
        {
            switch (phase)
            {
                case CraftGamePhase.Run:
                    _game.StartRun(session);
                    break;
                case CraftGamePhase.Result:
                    _game.ShowResult(session.GameResult!);
                    break;
                default:
                    _game.Reset();
                    break;
            }

            _shownPhase = phase;
            _shownResult = session.GameResult;
        }

        ResultLabel.Visible = phase == CraftGamePhase.Result;

        if (session.GameResult is { } result)
        {
            var isSuccess = result.IsSuccess;

            ResultLabel.Text = _localizer.Text(isSuccess ? "craft.result.success" : "craft.result.failed");
            ResultLabel.ThemeTypeVariation = isSuccess ? CraftGamePanelStyle.Result : CraftGamePanelStyle.FailedResult;
        }

        ShowProgress(session, phase);
    }

    public void Animate(double delta, CraftSession session)
    {
        _game?.Animate(delta, session);

        ShowProgress(session, PhaseOf(session));
    }

    private void ShowProgress(CraftSession session, CraftGamePhase phase)
    {
        var total = session.RunTime.TotalSeconds;
        var left = session.RunTimeLeft.TotalSeconds;
        var seconds = (int)Math.Ceiling(left);

        Time.Visible = session.Stage == CraftStage.Running;

        if (seconds != _shownSeconds)
        {
            _shownSeconds = seconds;
            Time.Text = _localizer.Text("craft.game.seconds-left",
                new Dictionary<string, object> { ["seconds"] = seconds });
        }

        ProgressLine.Value = phase switch
        {
            CraftGamePhase.Run => total > 0 ? 1 - (left / total) : 1,
            CraftGamePhase.Result => 1,
            _ => 0,
        };
    }

    private static CraftGamePhase PhaseOf(CraftSession session)
    {
        return session.Stage is CraftStage.Running or CraftStage.WaitingForResult ? CraftGamePhase.Run
            : session.GameResult != null ? CraftGamePhase.Result
            : CraftGamePhase.Idle;
    }
}
