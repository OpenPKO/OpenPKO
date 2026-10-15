using Godot;

namespace Top.Client.Features.NpcDialogs;

public partial class NpcDialogRow : Button
{
    private bool _isFocused;

    public bool IsFocused
    {
        get => _isFocused;
        set
        {
            _isFocused = value;

            ShowFocus();
        }
    }

    public bool IsEnabled
    {
        get => !Disabled;
        set
        {
            Disabled = !value;
            MouseDefaultCursorShape = value ? CursorShape.PointingHand : CursorShape.Arrow;
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged)
        {
            ShowFocus();
        }
    }

    public override void _Draw()
    {
        if (_isFocused && !Disabled)
        {
            DrawStyleBox(GetThemeStylebox("focus"), new Rect2(Vector2.Zero, Size));
        }
    }

    private void ShowFocus()
    {
        var focusedBox = _isFocused ? GetThemeStylebox("hover") : null;
        var focusedColor = _isFocused ? GetThemeColor("font_hover_color") : (Color?)null;

        if (FindStyleOverride("normal") == focusedBox && FindColorOverride("font_color") == focusedColor)
        {
            return;
        }

        BeginBulkThemeOverride();

        if (focusedBox is not null && focusedColor is { } color)
        {
            AddThemeStyleboxOverride("normal", focusedBox);
            AddThemeColorOverride("font_color", color);
        }
        else
        {
            RemoveThemeStyleboxOverride("normal");
            RemoveThemeColorOverride("font_color");
        }

        EndBulkThemeOverride();
        QueueRedraw();
    }

    private StyleBox? FindStyleOverride(StringName name)
    {
        return HasThemeStyleboxOverride(name) ? GetThemeStylebox(name) : null;
    }

    private Color? FindColorOverride(StringName name)
    {
        return HasThemeColorOverride(name) ? GetThemeColor(name) : null;
    }
}
