using Godot;

namespace Top.Client.UI;

public partial class WindowFrame : PanelContainer
{
    private bool _isDragging;

    [Export] public Control TitleBar { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public Label NoteLabel { get; set; } = null!;

    [Export] public Container Body { get; set; } = null!;

    [Export] public Control Footer { get; set; } = null!;

    [Export] public Container FooterActions { get; set; } = null!;

    [Export] public bool IsDraggable { get; set; }

    public string Title
    {
        get => TitleLabel.Text;
        set => TitleLabel.Text = value;
    }

    public string Note
    {
        get => NoteLabel.Text;
        set
        {
            NoteLabel.Text = value;
            NoteLabel.Visible = value.Length > 0;
        }
    }

    public override void _Ready()
    {
        Footer.Visible = FooterActions.GetChildCount() > 0;

        if (IsDraggable)
        {
            TitleBar.GuiInput += DragByTitleBar;
        }
    }

    public void PlaceAt(Vector2 position)
    {
        Position = position.Clamp(Vector2.Zero, GetParentAreaSize() - Size);
    }

    private void DragByTitleBar(InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _isDragging = button.Pressed;
            TitleBar.MouseDefaultCursorShape = _isDragging ? CursorShape.Move : CursorShape.Arrow;
            TitleBar.AcceptEvent();
        }
        else if (received is InputEventMouseMotion motion && _isDragging)
        {
            PlaceAt(Position + motion.Relative);
            TitleBar.AcceptEvent();
        }
    }
}
