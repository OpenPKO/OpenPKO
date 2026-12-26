using Godot;
using OpenPKO.Client.UI.Popups;

namespace OpenPKO.Client.Features.Stall;

public partial class StallOfflinePopup : PopupBase
{
    private const double GateCloseDelaySeconds = 4;

    private Tween? _progress;

    private SceneTreeTimer? _answerWait;

    private bool _isWaitingForAnswer;

    private string _noAnswerText = string.Empty;

    [Export] public Label MessageLabel { get; set; } = null!;

    [Export] public ProgressBar ProgressLine { get; set; } = null!;

    [Export] public Button OkButton { get; set; } = null!;

    [Export] public double AnswerSeconds { get; set; } = 5;

    protected override Control? NavigationStart => OkButton.Visible ? OkButton : null;

    public override void _Ready()
    {
        base._Ready();

        OkButton.Pressed += Close;
    }

    public void OpenWaiting(string title, string waitingText, string noAnswerText)
    {
        Frame.Title = title;
        MessageLabel.Text = waitingText;
        _noAnswerText = noAnswerText;
        _isWaitingForAnswer = true;

        ShowProgress(isIndeterminate: true);
        OpenFullScreen();
        WaitForAnswer();
    }

    public void ShowClosing(string closingText)
    {
        if (!Visible)
        {
            return;
        }

        _isWaitingForAnswer = false;
        MessageLabel.Text = closingText;

        ShowProgress(isIndeterminate: false);

        _progress = CreateTween();
        _progress.TweenProperty(ProgressLine, "value", ProgressLine.MaxValue, GateCloseDelaySeconds);
    }

    protected override void Accept()
    {
        Close();
    }

    protected override void Close()
    {
        if (OkButton.Visible)
        {
            base.Close();
        }
    }

    private void ShowProgress(bool isIndeterminate)
    {
        _progress?.Kill();

        ProgressLine.Visible = true;
        ProgressLine.Indeterminate = isIndeterminate;
        ProgressLine.Value = ProgressLine.MinValue;
        OkButton.Visible = false;
    }

    private void WaitForAnswer()
    {
        var answerWait = GetTree().CreateTimer(AnswerSeconds);

        _answerWait = answerWait;
        answerWait.Timeout += () =>
        {
            if (_answerWait == answerWait && _isWaitingForAnswer && Visible)
            {
                ShowNoAnswer();
            }
        };
    }

    private void ShowNoAnswer()
    {
        _isWaitingForAnswer = false;
        MessageLabel.Text = _noAnswerText;
        ProgressLine.Visible = false;
        OkButton.Visible = true;
        OkButton.GrabFocus();
    }
}
