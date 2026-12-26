using Godot;

namespace OpenPKO.Client.UI;

public partial class Tooltip : PanelContainer
{
    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Label TextLabel { get; set; } = null!;

    public void SetTexts(string title, string text)
    {
        TitleLabel.Text = title;
        TextLabel.Text = text;
    }

    public void MoveUnder(Rect2 host, float gap)
    {
        ResetSize();
        GlobalPosition = new Vector2(host.Position.X, host.End.Y + gap);
    }
}
