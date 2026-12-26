using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Core;

namespace OpenPKO.Client.UI;

public partial class Dropdown : Button
{
    private const int MenuGap = 4;

    private readonly List<Button> _items = [];

    private string _placeholderText = string.Empty;

    [Signal]
    public delegate void ItemSelectedEventHandler(int index);

    [Export] public Control Menu { get; set; } = null!;

    [Export] public Container MenuItems { get; set; } = null!;

    public int Selected { get; private set; } = -1;

    public string PlaceholderText
    {
        get => _placeholderText;
        set
        {
            _placeholderText = value;
            Select(Selected);
        }
    }

    public override void _Ready()
    {
        Pressed += ToggleMenu;
        Menu.GuiInput += AcceptMenuClick;
        VisibilityChanged += () =>
        {
            if (!IsVisibleInTree())
            {
                Menu.Hide();
            }
        };
    }

    public override void _Input(InputEvent received)
    {
        if (Menu.Visible && received is InputEventMouseButton { Pressed: true } click && IsOutsideClick(click))
        {
            Menu.Hide();

            if (GetViewport().FindHoveredBlockingControl() == null)
            {
                GetViewport().SetInputAsHandled();
            }
        }
    }

    public override void _UnhandledInput(InputEvent received)
    {
        if (Menu.Visible && received.IsActionPressed(InputActionName.Cancel))
        {
            GetViewport().SetInputAsHandled();

            Menu.Hide();
        }
    }

    public void SetItems(IReadOnlyList<string> texts)
    {
        foreach (var item in _items)
        {
            MenuItems.RemoveChild(item);
            item.QueueFree();
        }

        _items.Clear();

        for (var index = 0; index < texts.Count; index++)
        {
            var chosenIndex = index;
            var item = new Button
            {
                Text = texts[index],
                ThemeTypeVariation = DropdownStyle.Item,
                FocusMode = FocusModeEnum.None,
                Alignment = HorizontalAlignment.Left,
            };

            item.Pressed += () => Choose(chosenIndex);

            MenuItems.AddChild(item);
            _items.Add(item);
        }

        Select(Selected);
    }

    public void SetItemDisabled(int index, bool isDisabled)
    {
        _items[index].Disabled = isDisabled;
    }

    public void Select(int index)
    {
        Selected = index >= 0 && index < _items.Count ? index : -1;
        Text = Selected >= 0 ? _items[Selected].Text : PlaceholderText;
    }

    private void Choose(int index)
    {
        Menu.Hide();
        Select(index);
        EmitSignal(SignalName.ItemSelected, index);
    }

    private void ToggleMenu()
    {
        if (Menu.Visible)
        {
            Menu.Hide();

            return;
        }

        var rect = GetGlobalRect();

        Menu.CustomMinimumSize = new Vector2(rect.Size.X, 0);
        Menu.ResetSize();
        Menu.GlobalPosition = new Vector2(rect.Position.X, rect.End.Y + MenuGap);
        Menu.Show();
    }

    private bool IsOutsideClick(InputEventMouseButton click)
    {
        return click.ButtonIndex is MouseButton.Left or MouseButton.Right or MouseButton.Middle
               && !Menu.GetGlobalRect().HasPoint(click.Position)
               && !GetGlobalRect().HasPoint(click.Position);
    }

    private void AcceptMenuClick(InputEvent received)
    {
        if (received is InputEventMouseButton)
        {
            Menu.AcceptEvent();
        }
    }
}
