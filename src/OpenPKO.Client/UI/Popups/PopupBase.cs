using System.Linq;
using Godot;
using OpenPKO.Client.Core;

namespace OpenPKO.Client.UI.Popups;

public partial class PopupBase : PopupPanel
{
    private const double FadeSeconds = 0.15;

    private Tween? _fade;

    private bool _isFullScreen;

    private Vector2 _windowPosition;

    [Export] public WindowFrame Frame { get; set; } = null!;

    public override void _Ready()
    {
        SetFlag(Flags.Popup, false);

        if (!Exclusive)
        {
            Frame.TitleBarDragged += MoveWindow;
        }

        GetParent().GetViewport().SizeChanged += QueueClampIntoParentArea;
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (IsClosing)
        {
            if (inputEvent is InputEventKey or InputEventJoypadButton)
            {
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        if (inputEvent.IsActionPressed(InputActionName.Cancel))
        {
            Close();
        }
        else if (inputEvent.IsActionPressed(InputActionName.Accept))
        {
            Accept();
        }
        else if (IsDirection(inputEvent) && GuiGetFocusOwner() == null && NavigationStart is { } control)
        {
            control.GrabFocus();
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    protected bool IsClosing { get; private set; }

    protected virtual Control? FirstFocus => null;

    protected virtual Control? NavigationStart => null;

    protected virtual void Accept()
    {
    }

    protected void OpenCentered()
    {
        _fade?.Kill();

        _isFullScreen = false;
        IsClosing = false;

        ResetSize();
        PopupCentered();

        _windowPosition = Position;

        FocusFirst();
    }

    protected void OpenFullScreen()
    {
        _isFullScreen = true;
        IsClosing = false;

        PopupCenteredRatio(1f);

        foreach (var item in GetChildren().OfType<CanvasItem>())
        {
            item.Modulate = Colors.Transparent;
        }

        Fade(1f);
        FocusFirst();
    }

    protected virtual void Close()
    {
        if (IsClosing)
        {
            return;
        }

        if (!_isFullScreen)
        {
            Hide();

            return;
        }

        IsClosing = true;

        Fade(0f).Chain().TweenCallback(Callable.From(FinishClose));
    }

    private void QueueClampIntoParentArea()
    {
        Callable.From(ClampIntoParentArea).CallDeferred();
    }

    private void ClampIntoParentArea()
    {
        if (Visible && !_isFullScreen && !IsClosing)
        {
            MoveWindow(Vector2.Zero);
        }
    }

    private void MoveWindow(Vector2 relative)
    {
        var area = GetParent().GetViewport().GetVisibleRect();

        _windowPosition = (_windowPosition + relative).Clamp(area.Position, area.End - Size);
        Position = (Vector2I)_windowPosition.Round();
    }

    private static bool IsDirection(InputEvent inputEvent)
    {
        return inputEvent.IsActionPressed(InputActionName.Left) || inputEvent.IsActionPressed(InputActionName.Right)
            || inputEvent.IsActionPressed(InputActionName.Up) || inputEvent.IsActionPressed(InputActionName.Down);
    }

    private Tween Fade(float alpha)
    {
        _fade?.Kill();
        _fade = CreateTween().SetParallel();

        foreach (var item in GetChildren().OfType<CanvasItem>())
        {
            _fade.TweenProperty(item, "modulate:a", alpha, FadeSeconds);
        }

        return _fade;
    }

    private void FinishClose()
    {
        IsClosing = false;

        Hide();
    }

    private void FocusFirst()
    {
        if (FirstFocus is { } control)
        {
            Callable.From(control.GrabFocus).CallDeferred();
        }
    }
}
