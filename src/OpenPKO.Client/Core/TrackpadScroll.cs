using System;
using Godot;

namespace OpenPKO.Client.Core;

public partial class TrackpadScroll : Node
{
    private const float WheelStep = 1f;

    private Vector2 _pan;

    public override void _Input(InputEvent received)
    {
        if (received is not InputEventPanGesture pan)
        {
            return;
        }

        _pan = new Vector2(Gather(_pan.X, pan.Delta.X), Gather(_pan.Y, pan.Delta.Y));
        _pan.Y = SendSteps(_pan.Y, MouseButton.WheelUp, MouseButton.WheelDown, pan);
        _pan.X = SendSteps(_pan.X, MouseButton.WheelLeft, MouseButton.WheelRight, pan);

        GetViewport().SetInputAsHandled();
    }

    private static float Gather(float gathered, float delta)
    {
        return MathF.Sign(gathered) == -MathF.Sign(delta) ? delta : gathered + delta;
    }

    private float SendSteps(float gathered, MouseButton back, MouseButton forward, InputEventPanGesture pan)
    {
        while (MathF.Abs(gathered) >= WheelStep)
        {
            SendWheel(gathered < 0 ? back : forward, pan);
            gathered -= MathF.Sign(gathered) * WheelStep;
        }

        return gathered;
    }

    private void SendWheel(MouseButton button, InputEventPanGesture pan)
    {
        var held = Input.GetMouseButtonMask();

        foreach (var pressed in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventMouseButton
            {
                ButtonIndex = button,
                Pressed = pressed,
                Factor = 1f,
                Position = pan.Position,
                GlobalPosition = pan.Position,
                ButtonMask = pressed ? held | (MouseButtonMask)(1 << ((int)button - 1)) : held,
                AltPressed = pan.AltPressed,
                ShiftPressed = pan.ShiftPressed,
                CtrlPressed = pan.CtrlPressed,
                MetaPressed = pan.MetaPressed
            }, inLocalCoords: true);
        }
    }
}
