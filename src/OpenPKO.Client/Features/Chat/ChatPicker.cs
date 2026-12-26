using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Chat;

public partial class ChatPicker : PanelContainer
{
    private const float RowGap = 4;

    private const float RowRightInset = 6;

    private Control? _opener;

    [Signal] public delegate void CellPressedEventHandler(int index);

    [Export] public GridContainer Cells { get; set; } = null!;

    public override void _Ready()
    {
        GuiInput += AcceptClick;
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!Visible)
        {
            return;
        }

        if (inputEvent.IsActionPressed(InputActionName.Cancel))
        {
            GetViewport().SetInputAsHandled();
            Hide();
        }
        else if (inputEvent is InputEventMouseButton
                 {
                     Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle
                 } click
                 && IsOutside(click.Position))
        {
            if (GetViewport().FindHoveredBlockingControl() == null)
            {
                GetViewport().SetInputAsHandled();
            }

            Hide();
        }
    }

    public void Fill(IReadOnlyList<BaseButton> cells, int columns)
    {
        foreach (var cell in Cells.GetChildren())
        {
            cell.Free();
        }

        Cells.Columns = columns;

        for (var index = 0; index < cells.Count; index++)
        {
            var cellIndex = index;

            cells[index].Pressed += () =>
            {
                Hide();
                EmitSignal(SignalName.CellPressed, cellIndex);
            };
            Cells.AddChild(cells[index]);
        }
    }

    public void Show(Control opener, Control row)
    {
        var rowRect = row.GetGlobalRect();

        _opener = opener;
        ResetSize();
        GlobalPosition = new Vector2(rowRect.End.X - RowRightInset - Size.X, rowRect.Position.Y - RowGap - Size.Y);
        Show();
    }

    private bool IsOutside(Vector2 point)
    {
        return !GetGlobalRect().HasPoint(point) && _opener?.GetGlobalRect().HasPoint(point) != true;
    }

    private void AcceptClick(InputEvent received)
    {
        if (received is InputEventMouseButton)
        {
            AcceptEvent();
        }
    }
}
