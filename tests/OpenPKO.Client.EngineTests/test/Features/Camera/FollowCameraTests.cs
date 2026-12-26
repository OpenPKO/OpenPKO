using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.UI.Cursors;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Camera;

[TestSuite]
[RequireGodotRuntime]
public class FollowCameraTests
{
    private const int SettleFrames = 10;

    private const float TurnDistance = 120;

    private static readonly Rect2 PanelRect = new(100, 100, 200, 200);

    private static readonly Vector2 WorldPoint = new(600, 500);

    private Node3D _world = null!;

    private FollowCamera _camera = null!;

    private WorldCursorService _worldCursorService = null!;

    [BeforeTest]
    public void AddCamera()
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var target = new Node3D();

        _world = AutoFree(new Node3D())!;
        _camera = new FollowCamera();
        _worldCursorService = new WorldCursorService(new CursorSkin());
        _world.AddChild(target);
        _world.AddChild(_camera);
        root.AddChild(_world);
        _camera.Current = true;
        _camera.Follow(target, new InputGate(), _worldCursorService);
    }

    [AfterTest]
    public void ReleaseTurn()
    {
        Input.ActionRelease(InputActionName.CameraTurn);
    }

    [TestCase]
    public async Task A_right_press_on_the_world_holds_the_camera_cursor()
    {
        await PressRight(WorldPoint);

        AssertThat(_worldCursorService.IsHolding).IsTrue();
    }

    [TestCase]
    public async Task A_right_press_on_a_window_does_not_hold_the_camera_cursor()
    {
        AddPanel();

        await PressRight(PanelRect.GetCenter());

        AssertThat(_worldCursorService.IsHolding).IsFalse();
    }

    [TestCase]
    public async Task A_right_drag_on_the_world_turns_the_camera()
    {
        var start = await SettledPosition();

        await PressRight(WorldPoint);
        await MoveMouse(WorldPoint, WorldPoint + new Vector2(TurnDistance, 0));

        AssertThat((await SettledPosition()).IsEqualApprox(start)).IsFalse();
    }

    [TestCase]
    public async Task A_right_drag_from_a_window_to_the_world_does_not_turn_the_camera()
    {
        AddPanel();

        var start = await SettledPosition();

        await PressRight(PanelRect.GetCenter());
        await MoveMouse(PanelRect.GetCenter(), WorldPoint);
        await MoveMouse(WorldPoint, WorldPoint + new Vector2(TurnDistance, 0));

        AssertThat((await SettledPosition()).IsEqualApprox(start)).IsTrue();
    }

    [TestCase]
    public async Task The_wheel_zooms_the_camera_when_the_pointer_is_over_the_world()
    {
        var start = await SettledPosition();

        await Wheel(new Vector2(600, 500));

        AssertThat((await SettledPosition()).IsEqualApprox(start)).IsFalse();
    }

    [TestCase]
    public async Task The_wheel_does_not_zoom_the_camera_when_the_pointer_is_over_a_window()
    {
        AddPanel();

        var start = await SettledPosition();

        await Wheel(PanelRect.GetCenter());

        AssertThat((await SettledPosition()).IsEqualApprox(start)).IsTrue();
    }

    private async Task<Vector3> SettledPosition()
    {
        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }

        return _camera.GlobalPosition;
    }

    private static void AddPanel()
    {
        var panel = AutoFree(new PanelContainer { Position = PanelRect.Position, Size = PanelRect.Size })!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(panel);
    }

    private async Task PressRight(Vector2 position)
    {
        var viewport = _camera.GetViewport();

        viewport.PushInput(new InputEventMouseMotion { Position = position, GlobalPosition = position }, true);
        await ISceneRunner.SyncProcessFrame;

        Input.ActionPress(InputActionName.CameraTurn);
        viewport.PushInput(new InputEventMouseButton
        {
            Position = position, GlobalPosition = position, ButtonIndex = MouseButton.Right, Pressed = true,
            ButtonMask = MouseButtonMask.Right,
        }, true);

        await ISceneRunner.SyncProcessFrame;
        await ISceneRunner.SyncProcessFrame;
    }

    private async Task MoveMouse(Vector2 from, Vector2 to)
    {
        _camera.GetViewport().PushInput(new InputEventMouseMotion
        {
            Position = to, GlobalPosition = to, Relative = to - from, ScreenRelative = to - from,
            ButtonMask = MouseButtonMask.Right,
        }, true);

        await ISceneRunner.SyncProcessFrame;
    }

    private async Task Wheel(Vector2 position)
    {
        var viewport = _camera.GetViewport();

        viewport.PushInput(new InputEventMouseMotion { Position = position, GlobalPosition = position }, true);
        await ISceneRunner.SyncProcessFrame;

        foreach (var isPressed in new[] { true, false })
        {
            viewport.PushInput(new InputEventMouseButton
            {
                Position = position, GlobalPosition = position, ButtonIndex = MouseButton.WheelUp,
                Pressed = isPressed, Factor = 1f,
            }, true);
        }

        await ISceneRunner.SyncProcessFrame;
    }
}
