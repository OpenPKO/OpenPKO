using System;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Maps;
using Top.Client.Features.Poses;
using Top.Client.Features.SceneEvents;
using Top.Client.Messages.Play.Data;
using Top.Client.UI.Cursors;

namespace Top.Client.Features.Characters.Movement;

public partial class PlayerController : Node
{
    private static readonly StringName MoveAction = "move";

    private Camera3D _camera = null!;

    private MapGrid _mapGrid = null!;

    private GroundPicker _groundPicker = null!;

    private CharacterPicker _characterPicker = null!;

    private SceneEventPicker _sceneEventPicker = null!;

    private PostureObjectPicker _postureObjectPicker = null!;

    private WorldCursorService _worldCursorService = null!;

    private InputGate _inputGate = null!;

    private PredictedMotion _predictedMotion = null!;

    private MainCharacterPose _mainCharacterPose = null!;

    private Vector2 _lastTarget;

    private double _repeatEnd;

    private MoveInputState _state;

    private double _stateCountdown;

    [Export] public double RepeatWindow { get; set; } = 0.1;

    [Export] public double HoldDuration { get; set; } = 0.2;

    [Export] public double FollowInterval { get; set; } = 0.5;

    [Export] public MoveTargetMarker MoveTargetMarker { get; set; } = null!;

    [Export] public ClickRing ClickRing { get; set; } = null!;

    [Signal]
    public delegate void NpcClickedEventHandler(uint npcId);

    [Signal]
    public delegate void SceneEventClickedEventHandler(uint worldId);

    [Signal]
    public delegate void GroundClickedEventHandler();

    public event Action<PlacedPostureObject>? PostureObjectClicked;

    public event Action<Vector2>? RestClicked;

    public override void _Ready()
    {
        SetProcess(false);
        SetProcessUnhandledInput(false);
    }

    public void Setup(Camera3D camera, Node3D worldRoot, MapGrid mapGrid, PredictedMotion predictedMotion,
        InputGate inputGate, CharacterPicker characterPicker, SceneEventPicker sceneEventPicker,
        PostureObjectPicker postureObjectPicker, MainCharacterPose mainCharacterPose,
        WorldCursorService worldCursorService)
    {
        _camera = camera;
        _mapGrid = mapGrid;
        _groundPicker = new GroundPicker(mapGrid, worldRoot);
        _characterPicker = characterPicker;
        _sceneEventPicker = sceneEventPicker;
        _postureObjectPicker = postureObjectPicker;
        _worldCursorService = worldCursorService;
        _inputGate = inputGate;
        _predictedMotion = predictedMotion;
        _mainCharacterPose = mainCharacterPose;
        _state = MoveInputState.Idle;

        SetProcess(true);
        SetProcessUnhandledInput(true);
    }

    public void Release()
    {
        SetProcess(false);
        SetProcessUnhandledInput(false);

        _state = MoveInputState.Idle;

        MoveTargetMarker.Hide();
    }

    public override void _UnhandledInput(InputEvent received)
    {
        if (_inputGate.IsBlocked || received is not InputEventMouseButton { Pressed: true } press
            || IsWheel(press.ButtonIndex))
        {
            return;
        }

        var isMovePress = press.IsAction(MoveAction);
        var isFollowingCursor = _state == MoveInputState.FollowingCursor;

        if (isFollowingCursor)
        {
            _state = MoveInputState.Idle;

            if (!isMovePress)
            {
                _predictedMotion.Stop();
            }
        }

        if (!isMovePress)
        {
            return;
        }

        GetViewport().SetInputAsHandled();

        var groundPoint = PickGround(press.Position);

        if (!isFollowingCursor && _mainCharacterPose.IsResting)
        {
            _state = MoveInputState.Pressed;
            _stateCountdown = HoldDuration;

            if (groundPoint is { } restPoint)
            {
                RestClicked?.Invoke(restPoint);
            }

            return;
        }

        if (groundPoint is { } ringCenter)
        {
            ClickRing.PlayAt(_mapGrid, ringCenter);
        }

        if (_sceneEventPicker.Pick(_camera, press.Position) is { IsClickable: true } sceneEvent)
        {
            _state = MoveInputState.Idle;

            EmitSignal(SignalName.SceneEventClicked, sceneEvent.Spot.WorldId);

            return;
        }

        if (PickNpc(press.Position) is { } npc)
        {
            _state = MoveInputState.Idle;

            EmitSignal(SignalName.NpcClicked, npc.State.WorldId);

            return;
        }

        if (_postureObjectPicker.Pick(_camera, press.Position) is { } postureObject)
        {
            _state = MoveInputState.Idle;

            MoveTargetMarker.Hide();
            PostureObjectClicked?.Invoke(postureObject);

            return;
        }

        EmitSignal(SignalName.GroundClicked);

        _state = MoveInputState.Pressed;
        _stateCountdown = HoldDuration;

        MoveToClick(groundPoint);
    }

    public override void _Process(double delta)
    {
        ShowWorldHover();
        HideMoveTargetAfterWalk();

        switch (_state)
        {
            case MoveInputState.Pressed:
                WaitForHold(delta);
                break;
            case MoveInputState.FollowingCursor:
                FollowCursor(delta);
                break;
        }
    }

    private static bool IsWheel(MouseButton button)
    {
        return button is MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft
            or MouseButton.WheelRight;
    }

    private void ShowWorldHover()
    {
        var viewport = GetViewport();

        if (_inputGate.IsBlocked || viewport.GuiGetHoveredControl() != null)
        {
            return;
        }

        var mousePosition = viewport.GetMousePosition();

        if (_state == MoveInputState.FollowingCursor)
        {
            _worldCursorService.Show(WorldCursor.Land);
        }
        else if (_sceneEventPicker.Pick(_camera, mousePosition) is { } sceneEvent)
        {
            _worldCursorService.Show(sceneEvent.Cursor);
        }
        else if (PickNpc(mousePosition) != null)
        {
            _worldCursorService.Show(WorldCursor.Chat);
        }
        else if (_postureObjectPicker.Pick(_camera, mousePosition) != null)
        {
            _worldCursorService.Show(WorldCursor.Active);
        }
    }

    private Character? PickNpc(Vector2 screenPosition)
    {
        return _characterPicker.Pick(_camera, screenPosition) is { State.ControlType: CharacterControlType.Npc } npc
            ? npc
            : null;
    }

    private Vector2? PickGround(Vector2 screenPosition)
    {
        return _groundPicker.TryPick(_camera, screenPosition, out var point) ? point : null;
    }

    private void HideMoveTargetAfterWalk()
    {
        if (MoveTargetMarker is { Visible: true, HidesWhenWalkEnds: true } && !_predictedMotion.IsMoving)
        {
            MoveTargetMarker.Hide();
        }
    }

    private void MoveToClick(Vector2? groundPoint)
    {
        var now = Time.GetTicksMsec() / 1000.0;

        MoveTargetMarker.Hide();

        if (groundPoint is not { } target)
        {
            return;
        }

        MoveTargetMarker.ShowAt(_mapGrid.GroundPointAt(target), hidesWhenWalkEnds: true);

        if (IsRepeat(target, now))
        {
            return;
        }

        _repeatEnd = now + RepeatWindow;
        _lastTarget = target;

        _predictedMotion.MoveTo(target);
    }

    private bool IsRepeat(Vector2 target, double now)
    {
        return now <= _repeatEnd && target.IsEqualApprox(_lastTarget);
    }

    private void WaitForHold(double delta)
    {
        if (!_inputGate.IsActionPressed(MoveAction))
        {
            _state = MoveInputState.Idle;

            return;
        }

        _stateCountdown -= delta;

        if (_stateCountdown > 0)
        {
            return;
        }

        _state = MoveInputState.FollowingCursor;
        _stateCountdown = 0;

        MoveTargetMarker.Hide();
    }

    private void FollowCursor(double delta)
    {
        _stateCountdown -= delta;

        if (_stateCountdown > 0 || _inputGate.IsBlocked)
        {
            return;
        }

        _stateCountdown = FollowInterval;

        if (_mainCharacterPose.IsResting)
        {
            return;
        }

        var viewport = GetViewport();

        if (viewport.GuiGetHoveredControl() == null
            && _groundPicker.TryPick(_camera, viewport.GetMousePosition(), out var point))
        {
            _predictedMotion.RunToward(point);
        }
    }
}
