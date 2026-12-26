using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI.Popups;

namespace OpenPKO.Client.Features.Blacksmith;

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
