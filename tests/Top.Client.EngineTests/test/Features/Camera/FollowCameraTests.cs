using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Camera;
using Top.Client.UI.Cursors;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Camera;

[TestSuite]
[RequireGodotRuntime]
public class FollowCameraTests
{
    private const int SettleFrames = 10;

    private static readonly Rect2 PanelRect = new(100, 100, 200, 200);

    private Node3D _world = null!;

    private FollowCamera _camera = null!;

    [BeforeTest]
    public void AddCamera()
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var target = new Node3D();

        _world = AutoFree(new Node3D())!;
        _camera = new FollowCamera();
        _world.AddChild(target);
        _world.AddChild(_camera);
        root.AddChild(_world);
        _camera.Current = true;
        _camera.Follow(target, new InputGate(), new WorldCursorService(new CursorSkin()));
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
        var panel = AutoFree(new PanelContainer { Position = PanelRect.Position, Size = PanelRect.Size })!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(panel);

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
