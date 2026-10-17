using System.Linq;
using Godot;
using Top.Client.Core;
using Top.Client.UI;

namespace Top.Client.Features.MainMenu.Lists;

public partial class ListRow : Button
{
    private bool _isHovered;

    [Signal]
    public delegate void ActivatedEventHandler();

    [Export] public Control Layout { get; set; } = null!;

    [Export] public Control? SelectedMark { get; set; }

    public override void _Ready()
    {
        Layout.MinimumSizeChanged += FitLayout;
        Toggled += ShowSelection;
        FocusEntered += Select;

        foreach (var control in Layout.FindChildren("*", owned: false).OfType<Control>()
                     .Where(control => control.FocusMode != FocusModeEnum.None))
        {
            control.FocusEntered += Select;
        }

        FitLayout();
        ShowSelection(ButtonPressed);
    }

    public override void _Notification(int what)
    {
        switch (what)
        {
            case (int)NotificationThemeChanged when Layout is not null:
                ShowHover(_isHovered);
                FitLayout();
                break;
            case (int)NotificationMouseEnter:
                ShowHover(true);
                break;
            case (int)NotificationMouseExit:
                ShowHover(false);
                break;
        }
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Left, DoubleClick: true, Pressed: true })
        {
            EmitSignal(SignalName.Activated);

            return;
        }

        if (!inputEvent.IsActionPressed(InputActionName.Accept))
        {
            return;
        }

        ButtonPressed = true;

        AcceptEvent();

        EmitSignal(SignalName.Activated);
    }

    private void Select()
    {
        ButtonPressed = true;
    }

    private void ShowHover(bool isHovered)
    {
        _isHovered = isHovered;

        var hover = isHovered ? GetThemeStylebox("hover") : null;
        var hoverPressed = isHovered ? GetThemeStylebox("hover_pressed") : null;

        if (FindStyleOverride("normal") == hover && FindStyleOverride("pressed") == hoverPressed)
        {
            return;
        }

        BeginBulkThemeOverride();

        if (isHovered)
        {
            AddThemeStyleboxOverride("normal", hover);
            AddThemeStyleboxOverride("pressed", hoverPressed);
        }
        else
        {
            RemoveThemeStyleboxOverride("normal");
            RemoveThemeStyleboxOverride("pressed");
        }

        EndBulkThemeOverride();
    }

    private StyleBox? FindStyleOverride(StringName name)
    {
        return HasThemeStyleboxOverride(name) ? GetThemeStylebox(name) : null;
    }

    private void ShowSelection(bool isSelected)
    {
        if (SelectedMark is not null)
        {
            SelectedMark.Visible = isSelected;
        }
    }

    private void FitLayout()
    {
        var padding = GetThemeStylebox("normal");

        Layout.OffsetLeft = padding.GetMargin(Side.Left);
        Layout.OffsetTop = padding.GetMargin(Side.Top);
        Layout.OffsetRight = -padding.GetMargin(Side.Right);
        Layout.OffsetBottom = -padding.GetMargin(Side.Bottom);

        CustomMinimumSize = new Vector2(CustomMinimumSize.X,
            Layout.GetCombinedMinimumSize().Y + padding.GetMinimumSize().Y);
    }
}
