using Godot;
using OpenPKO.Client.Core;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public partial class Stepper : VBoxContainer
{
    [Signal]
    public delegate void SteppedEventHandler(int step);

    [Export] public Label Label { get; set; } = null!;

    [Export] public Label ValueLabel { get; set; } = null!;

    [Export] public Button PreviousButton { get; set; } = null!;

    [Export] public Button NextButton { get; set; } = null!;

    public override void _Ready()
    {
        PreviousButton.Pressed += () => Step(-1);
        NextButton.Pressed += () => Step(1);
        PreviousButton.GuiInput += StepByKey;
        NextButton.GuiInput += StepByKey;
    }

    public void ShowValue(string text)
    {
        ValueLabel.Text = text;
    }

    private void StepByKey(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed(InputActionName.Left, allowEcho: true))
        {
            Step(-1);
        }
        else if (inputEvent.IsActionPressed(InputActionName.Right, allowEcho: true))
        {
            Step(1);
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    private void Step(int step)
    {
        EmitSignal(SignalName.Stepped, step);
    }
}
