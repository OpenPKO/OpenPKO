using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Core;

[TestSuite]
[RequireGodotRuntime]
public class TrackpadScrollTests
{
    private static readonly Vector2 Point = new Vector2(40, 30);

    private Window _root = null!;

    private Control _target = null!;

    private TrackpadScroll _input = null!;

    private readonly List<InputEvent> _received = [];

    [BeforeTest]
    public void Setup()
    {
        _received.Clear();
        _root = ((SceneTree)Engine.GetMainLoop()).Root;
        _target = new Control { Size = new Vector2(200, 200), MouseFilter = Control.MouseFilterEnum.Stop };
        _target.GuiInput += _received.Add;
        _root.AddChild(_target);
        _input = new TrackpadScroll();
        _root.AddChild(_input);
    }

    [AfterTest]
    public void Cleanup()
    {
        _input.Free();
        _target.Free();
    }

    private void Pan(float x, float y)
    {
        _root.PushInput(new InputEventPanGesture { Position = Point, Delta = new Vector2(x, y) }, true);
    }

    private MouseButton[] ReceivedWheelPresses()
    {
        return _received.OfType<InputEventMouseButton>().Where(press => press.Pressed)
            .Select(press => press.ButtonIndex).ToArray();
    }

    [TestCase]
    public void A_trackpad_scroll_down_turns_into_a_wheel_step_down_for_each_whole_step()
    {
        Pan(0, 2.5f);

        AssertThat(ReceivedWheelPresses()).ContainsExactly(MouseButton.WheelDown, MouseButton.WheelDown);
        AssertThat(_received.OfType<InputEventMouseButton>().All(wheel => wheel.Position == Point)).IsTrue();
        AssertThat(_received.OfType<InputEventPanGesture>()).IsEmpty();
    }

    [TestCase]
    public void The_part_of_a_step_carries_over_to_the_next_trackpad_move()
    {
        Pan(0, -0.6f);
        Pan(0, -0.6f);

        AssertThat(ReceivedWheelPresses()).ContainsExactly(MouseButton.WheelUp);
    }

    [TestCase]
    public void Turning_the_scroll_back_drops_the_part_of_a_step()
    {
        Pan(0.6f, 0);
        Pan(-0.6f, 0);
        Pan(-0.6f, 0);

        AssertThat(ReceivedWheelPresses()).ContainsExactly(MouseButton.WheelLeft);
    }

}
