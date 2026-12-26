using System;
using Godot;

namespace OpenPKO.Client.UI;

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

    [Export] public StringName ToggleAction { get; set; } = new StringName();

    public event Action<Vector2>? TitleBarDragged;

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

        TitleBar.GuiInput += DragByTitleBar;
        GetViewport().SizeChanged += QueueClampIntoParentArea;
    }

    public virtual void Toggle()
    {
        Visible = !Visible;
    }

    public void PlaceAt(Vector2 position)
    {
        Position = position.Clamp(Vector2.Zero, GetParentAreaSize() - Size);
    }

    private void QueueClampIntoParentArea()
    {
        Callable.From(ClampIntoParentArea).CallDeferred();
    }

    private void ClampIntoParentArea()
    {
        if (IsInsideTree() && GetParent() is not Container)
        {
            PlaceAt(Position);
        }
    }

    private void DragByTitleBar(InputEvent received)
    {
        if (!IsDraggable && TitleBarDragged == null)
        {
            return;
        }

        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _isDragging = button.Pressed;
            TitleBar.MouseDefaultCursorShape = _isDragging ? CursorShape.Move : CursorShape.Arrow;
            TitleBar.AcceptEvent();
        }
        else if (received is InputEventMouseMotion motion && _isDragging)
        {
            if (IsDraggable)
            {
                PlaceAt(Position + motion.Relative);
            }

            TitleBarDragged?.Invoke(motion.Relative);
            TitleBar.AcceptEvent();
        }
    }
}
