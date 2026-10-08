using Godot;

namespace Top.Client.UI;

public partial class WindowFrame : PanelContainer
{
    [Export] public Control TitleBar { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Container Body { get; set; } = null!;

    [Export] public Control Footer { get; set; } = null!;

    [Export] public Container FooterActions { get; set; } = null!;

    public string Title
    {
        get => TitleLabel.Text;
        set => TitleLabel.Text = value;
    }

    public override void _Ready()
    {
        Footer.Visible = FooterActions.GetChildCount() > 0;
    }
}
