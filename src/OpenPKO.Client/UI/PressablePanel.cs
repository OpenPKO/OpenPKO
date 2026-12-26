using Godot;

namespace OpenPKO.Client.UI;

public partial class PressablePanel : BaseButton
{
    public override void _Notification(int what)
    {
        if (what is (int)NotificationFocusEnter or (int)NotificationFocusExit)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, Size);

        DrawStyleBox(FindStateBox(), box);

        if (HasFocus(ignoreHiddenFocus: true))
        {
            DrawStyleBox(GetThemeStylebox(PressablePanelStyle.FocusName), box);
        }
    }

    protected StyleBox FindStateBox()
    {
        return GetThemeStylebox(GetDrawMode() switch
        {
            DrawMode.Hover => PressablePanelStyle.HoverName,
            DrawMode.Pressed => PressablePanelStyle.PressedName,
            DrawMode.HoverPressed when HasThemeStylebox(PressablePanelStyle.HoverPressedName) =>
                PressablePanelStyle.HoverPressedName,
            DrawMode.HoverPressed => PressablePanelStyle.PressedName,
            DrawMode.Disabled => PressablePanelStyle.DisabledName,
            _ => PressablePanelStyle.NormalName
        });
    }
}
