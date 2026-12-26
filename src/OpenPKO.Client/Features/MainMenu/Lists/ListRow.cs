using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.MainMenu.Lists;

public partial class ListRow : PressablePanel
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
        base._Notification(what);

        switch (what)
        {
            case (int)NotificationThemeChanged when Layout is not null:
                SetHover(_isHovered);
                FitLayout();
                break;
            case (int)NotificationMouseEnter:
                SetHover(true);
                break;
            case (int)NotificationMouseExit:
                SetHover(false);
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

    private void SetHover(bool isHovered)
    {
        _isHovered = isHovered;

        var hover = isHovered ? GetThemeStylebox(PressablePanelStyle.HoverName) : null;
        var hoverPressed = isHovered ? GetThemeStylebox(PressablePanelStyle.HoverPressedName) : null;

        if (FindStyleOverride(PressablePanelStyle.NormalName) == hover && FindStyleOverride(PressablePanelStyle.PressedName) == hoverPressed)
        {
            return;
        }

        BeginBulkThemeOverride();

        if (isHovered)
        {
            AddThemeStyleboxOverride(PressablePanelStyle.NormalName, hover);
            AddThemeStyleboxOverride(PressablePanelStyle.PressedName, hoverPressed);
        }
        else
        {
            RemoveThemeStyleboxOverride(PressablePanelStyle.NormalName);
            RemoveThemeStyleboxOverride(PressablePanelStyle.PressedName);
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
        var padding = GetThemeStylebox(PressablePanelStyle.NormalName);

        Layout.OffsetLeft = padding.GetMargin(Side.Left);
        Layout.OffsetTop = padding.GetMargin(Side.Top);
        Layout.OffsetRight = -padding.GetMargin(Side.Right);
        Layout.OffsetBottom = -padding.GetMargin(Side.Bottom);

        CustomMinimumSize = new Vector2(CustomMinimumSize.X,
            Layout.GetCombinedMinimumSize().Y + padding.GetMinimumSize().Y);
    }
}
