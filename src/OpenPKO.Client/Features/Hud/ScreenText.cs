using Godot;

namespace OpenPKO.Client.Features.Hud;

public partial class ScreenText : Label
{
    private const double ShowSeconds = 3.0;

    private Tween? _showing;

    public void ShowText(string text)
    {
        _showing?.Kill();

        Text = text;
        Modulate = new Color(Modulate, 1f);
        Show();

        _showing = CreateTween();
        _showing.TweenProperty(this, "modulate:a", 0f, ShowSeconds);
        _showing.TweenCallback(Callable.From(Hide));
    }
}
