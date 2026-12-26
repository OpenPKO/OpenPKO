using Godot;
using OpenPKO.Client.Core;

namespace OpenPKO.Client.UI;

public static class NavigationInput
{
    public static bool IsNavigation(InputEvent inputEvent)
    {
        return inputEvent.IsActionPressed(InputActionName.Left) || inputEvent.IsActionPressed(InputActionName.Right)
            || inputEvent.IsActionPressed(InputActionName.Up) || inputEvent.IsActionPressed(InputActionName.Down)
            || inputEvent.IsActionPressed(InputActionName.FocusNext)
            || inputEvent.IsActionPressed(InputActionName.FocusPrevious);
    }
}
