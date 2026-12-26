using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.UI;

public partial class InlineConfirmation : MarginContainer
{
    [Signal]
    public delegate void ConfirmedEventHandler();

    [Signal]
    public delegate void CancelledEventHandler();

    [Export] public Label QuestionLabel { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    private bool _isKeyboardInput;

    public bool IsOpen { get; private set; }

    public bool WasOpenedWithKeyboard { get; private set; }

    public override void _Input(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton)
        {
            _isKeyboardInput = false;
        }
        else if (inputEvent is InputEventKey or InputEventJoypadButton && inputEvent.IsPressed())
        {
            _isKeyboardInput = true;
        }

        if (IsAnswerable() && inputEvent.IsActionPressed(InputActionName.Accept)
            && GetViewport().GuiGetFocusOwner() == null)
        {
            GetViewport().SetInputAsHandled();

            Confirm();
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!IsAnswerable() || !NavigationInput.IsNavigation(inputEvent) || GetViewport().GuiGetFocusOwner() != null)
        {
            return;
        }

        ConfirmButton.GrabFocus();

        GetViewport().SetInputAsHandled();
    }

    public override void _Ready()
    {
        ConfirmButton.Pressed += Confirm;
        CancelButton.Pressed += Cancel;

        LinkButtons();
    }

    public void Open(string question)
    {
        QuestionLabel.Text = question;

        Focus();
    }

    public void Open(Localizer localizer, string questionKey)
    {
        localizer.Bind(QuestionLabel, Label.PropertyName.Text, questionKey);

        Focus();
    }

    private void Focus()
    {
        WasOpenedWithKeyboard = _isKeyboardInput;

        IsOpen = true;

        if (WasOpenedWithKeyboard)
        {
            ConfirmButton.GrabFocus();
        }
        else
        {
            GetViewport().GuiReleaseFocus();
        }
    }

    public void Cancel()
    {
        if (!IsOpen)
        {
            return;
        }

        Close();

        EmitSignal(SignalName.Cancelled);
    }

    public void Close()
    {
        IsOpen = false;
    }

    private bool IsAnswerable()
    {
        return IsOpen && IsVisibleInTree();
    }

    private void LinkButtons()
    {
        bool isConfirmFirst = ConfirmButton.GetIndex() < CancelButton.GetIndex();
        var left = isConfirmFirst ? ConfirmButton : CancelButton;
        var right = isConfirmFirst ? CancelButton : ConfirmButton;

        left.FocusNeighborRight = left.GetPathTo(right);
        left.FocusNext = left.GetPathTo(right);
        right.FocusNeighborLeft = right.GetPathTo(left);
        right.FocusPrevious = right.GetPathTo(left);
    }

    private void Confirm()
    {
        if (!IsOpen)
        {
            return;
        }

        Close();

        EmitSignal(SignalName.Confirmed);
    }
}
