using Godot;

namespace OpenPKO.Client.UI;

public static class MenuClicks
{
    public static void Accept(Control menu, InputEvent received)
    {
        if (received is InputEventMouseButton)
        {
            menu.AcceptEvent();
        }
    }

    public static bool HandleOutsideClick(Control menu, InputEventMouseButton click)
    {
        if (click.ButtonIndex is not (MouseButton.Left or MouseButton.Right or MouseButton.Middle)
            || menu.GetGlobalRect().HasPoint(click.Position))
        {
            return false;
        }

        if (menu.GetViewport().FindHoveredBlockingControl() == null)
        {
            menu.GetViewport().SetInputAsHandled();
        }

        return true;
    }
}
