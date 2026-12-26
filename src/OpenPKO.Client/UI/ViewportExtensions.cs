using Godot;

namespace OpenPKO.Client.UI;

public static class ViewportExtensions
{
    public static readonly StringName WorldPassThroughGroup = "world_pass_through";

    public static bool HasTextFieldFocus(this Viewport viewport)
    {
        var focusOwner = viewport.GuiGetFocusOwner();

        return focusOwner is LineEdit || focusOwner is TextEdit;
    }

    public static Control? FindHoveredBlockingControl(this Viewport viewport)
    {
        var hovered = viewport.GuiGetHoveredControl();

        for (var control = hovered; control != null; control = control.GetParentControl())
        {
            if (control.IsInGroup(WorldPassThroughGroup))
            {
                return null;
            }

            if (control.MouseFilter == Control.MouseFilterEnum.Stop || control.TopLevel)
            {
                return hovered;
            }
        }

        return hovered;
    }
}
