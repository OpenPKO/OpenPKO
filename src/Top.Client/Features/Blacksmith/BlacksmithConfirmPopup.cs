using Godot;
using Top.Client.Core;
using Top.Client.UI.Popups;

namespace Top.Client.Features.Blacksmith;

public partial class BlacksmithConfirmPopup : ConfirmPopup
{
    [Signal]
    public delegate void CancelKeyPressedEventHandler();

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (IsClosing || !inputEvent.IsActionPressed(InputActionName.Cancel))
        {
            base._UnhandledInput(inputEvent);

            return;
        }

        GetViewport().SetInputAsHandled();
        Hide();
        EmitSignal(SignalName.CancelKeyPressed);
    }
}
