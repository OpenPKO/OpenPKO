using Godot;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.NpcDialogs;

public partial class NpcDialogRow : PressablePanel
{
    private bool _isFocused;

    public bool IsFocused
    {
        get => _isFocused;
        set
        {
            _isFocused = value;

            ShowState();
        }
    }

    public bool IsEnabled
    {
        get => !Disabled;
        set
        {
            Disabled = !value;
            MouseDefaultCursorShape = value ? CursorShape.PointingHand : CursorShape.Arrow;

            ShowState();
        }
    }

    public override void _Notification(int what)
    {
        base._Notification(what);

        if (what is (int)NotificationThemeChanged or (int)NotificationMouseEnter or (int)NotificationMouseExit
            or (int)NotificationMouseEnterSelf or (int)NotificationMouseExitSelf)
        {
            ShowState();
        }
    }

    public override void _Draw()
    {
        base._Draw();

        if (_isFocused && !Disabled)
        {
            DrawStyleBox(GetThemeStylebox(PressablePanelStyle.FocusName), new Rect2(Vector2.Zero, Size));
        }
    }

    protected virtual void ShowState()
    {
        var focusedBox = _isFocused ? GetThemeStylebox(PressablePanelStyle.HoverName) : null;
        var shownBox = HasThemeStyleboxOverride(PressablePanelStyle.NormalName)
            ? GetThemeStylebox(PressablePanelStyle.NormalName)
            : null;

        if (shownBox == focusedBox)
        {
            return;
        }

        if (focusedBox is not null)
        {
            AddThemeStyleboxOverride(PressablePanelStyle.NormalName, focusedBox);
        }
        else
        {
            RemoveThemeStyleboxOverride(PressablePanelStyle.NormalName);
        }

        QueueRedraw();
    }
}
