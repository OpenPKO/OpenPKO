using Godot;

namespace OpenPKO.Client.Features.Chat;

public partial class BroadcastBox : PanelContainer
{
    private const double StaySeconds = 120;

    private double _secondsLeft;

    [Export] public ChatTextLabel TextLabel { get; set; } = null!;

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Control TimerBar { get; set; } = null!;

    public void Setup(EmoticonSet emoticons)
    {
        TextLabel.Setup(emoticons);
    }

    public override void _Ready()
    {
        CloseButton.Pressed += Hide;
        VisibilityChanged += () => SetProcess(Visible);

        SetProcess(Visible);
    }

    public override void _Process(double delta)
    {
        _secondsLeft -= delta;

        if (_secondsLeft <= 0)
        {
            Hide();

            return;
        }

        UpdateTimerBar();
    }

    public void ShowBroadcast(string text)
    {
        TextLabel.SetChatText(ChatText.Parse(text));
        _secondsLeft = StaySeconds;

        UpdateTimerBar();
        Show();
    }

    private void UpdateTimerBar()
    {
        TimerBar.SetAnchor(Side.Right, (float)(_secondsLeft / StaySeconds), true);
    }
}
