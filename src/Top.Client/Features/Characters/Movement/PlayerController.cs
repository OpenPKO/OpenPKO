using System;
using System.Diagnostics.CodeAnalysis;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Combat;
using Top.Client.Features.Maps;
using Top.Client.Features.Poses;
using Top.Client.Features.SceneEvents;
using Top.Client.Features.World;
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

    private Character? _lastAttackTarget;

    private double _attackRepeatEnd;

    private LastHoveredTarget _lastHoveredTarget = null!;

    private MoveInputState _state;

    private double _stateCountdown;

    [Export] public double RepeatWindow { get; set; } = 0.1;

    [Export] public double HoldDuration { get; set; } = 0.2;

    [Export] public double FollowInterval { get; set; } = 0.5;

    [Export] public double HoverWindow { get; set; } = 0.5;

    [Export] public float HoverReach { get; set; } = 2.3f;

    [Export] public MoveTargetMarker MoveTargetMarker { get; set; } = null!;

    [Export] public ClickRing ClickRing { get; set; } = null!;

    [Export] public PlayerAttack PlayerAttack { get; set; } = null!;

    [Export] public AttackSign AttackSign { get; set; } = null!;

    public Character? HoveredCharacter { get; private set; }

    public Character? HighlightedCharacter { get; private set; }

    [Signal]
    public delegate void NpcClickedEventHandler(uint npcId);

    [Signal]
    public delegate void SceneEventClickedEventHandler(uint worldId);

    [Signal]
    public delegate void MonsterClickedEventHandler();

    [Signal]
    public delegate void GroundClickedEventHandler();

    public event Action<PlacedPostureObject>? PostureObjectClicked;

    public event Action<Vector2>? RestClicked;

    public event Action<Character>? MonsterInfoRequested;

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
        _lastHoveredTarget = new LastHoveredTarget(HoverWindow, HoverReach);
        _state = MoveInputState.Idle;

        SetProcess(true);
        SetProcessUnhandledInput(true);
    }

    public void Release()
    {
        SetProcess(false);
        SetProcessUnhandledInput(false);

        _state = MoveInputState.Idle;
        HoveredCharacter = null;
        HighlightedCharacter = null;

        MoveTargetMarker.Hide();
        AttackSign.Clear();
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

        if (press.AltPressed && _characterPicker.Pick(PickRay.From(_camera, press.Position)) is { } inspected
                             && IsMonster(inspected))
        {
            MonsterInfoRequested?.Invoke(inspected);

            return;
        }

        AttackSign.Clear();

        var groundPoint = PickGround(press.Position);

        if (groundPoint is { } ringCenter)
        {
            ClickRing.PlayAt(_mapGrid, ringCenter);
        }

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

        var ray = PickRay.From(_camera, press.Position);

        if (_sceneEventPicker.Pick(ray) is { IsClickable: true } sceneEvent)
        {
            _state = MoveInputState.Idle;

            PlayerAttack.Stop();
            EmitSignal(SignalName.SceneEventClicked, sceneEvent.Spot.WorldId);

            return;
        }

        var character = _characterPicker.Pick(ray);

        if (PlayerAttack.CanAttack(character))
        {
            Attack(character);

            return;
        }

        if (character is { State.ControlType: CharacterControlType.Npc } npc)
        {
            _state = MoveInputState.Idle;

            PlayerAttack.Stop();
            EmitSignal(SignalName.NpcClicked, npc.State.WorldId);

            return;
        }

        if (_postureObjectPicker.Pick(ray) is { } postureObject)
        {
            _state = MoveInputState.Idle;

            PlayerAttack.Stop();
            MoveTargetMarker.Hide();
            PostureObjectClicked?.Invoke(postureObject);

            return;
        }

        if (groundPoint is { } clickPoint && _lastHoveredTarget.FindNear(clickPoint, MeasureNow()) is { } target
            && PlayerAttack.CanAttack(target))
        {
            Attack(target);

            return;
        }

        PlayerAttack.Stop();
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

        HoveredCharacter = null;
        HighlightedCharacter = null;

        if (_inputGate.IsBlocked || viewport.GuiGetHoveredControl() != null)
        {
            return;
        }

        var ray = PickRay.From(_camera, viewport.GetMousePosition());

        if (_state == MoveInputState.FollowingCursor)
        {
            _worldCursorService.Show(WorldCursor.Land);

            return;
        }

        if (_sceneEventPicker.Pick(ray) is { } sceneEvent)
        {
            _worldCursorService.Show(sceneEvent.Cursor);

            return;
        }

        var character = _characterPicker.Pick(ray);

        HoveredCharacter = character;

        if (character is { State.ControlType: CharacterControlType.Npc })
        {
            HighlightedCharacter = character;
            _worldCursorService.Show(WorldCursor.Chat);
        }
        else if (Input.IsKeyPressed(Key.Alt) && IsMonster(character))
        {
            HighlightedCharacter = character;
            StoreHoveredMonster(character);
            _worldCursorService.Show(WorldCursor.Search);
        }
        else if (PlayerAttack.CanAttack(character))
        {
            HighlightedCharacter = character;
            StoreHoveredMonster(character);
            _worldCursorService.Show(WorldCursor.Attack);
        }
        else if (_postureObjectPicker.Pick(ray) != null)
        {
            _worldCursorService.Show(WorldCursor.Active);
        }
    }

    private static bool IsMonster([NotNullWhen(true)] Character? character)
    {
        return character is { State.ControlType: CharacterControlType.Monster };
    }

    private void StoreHoveredMonster(Character monster)
    {
        if (!PlayerAttack.CanAttack(monster))
        {
            return;
        }

        _lastHoveredTarget.Store(monster, MeasureNow());
    }

    private static double MeasureNow()
    {
        return Time.GetTicksMsec() / 1000.0;
    }

    private void Attack(Character monster)
    {
        var now = MeasureNow();

        _state = MoveInputState.Idle;

        MoveTargetMarker.Hide();
        AttackSign.ShowOn(monster);
        EmitSignal(SignalName.MonsterClicked);

        if (monster == _lastAttackTarget && now <= _attackRepeatEnd)
        {
            return;
        }

        _attackRepeatEnd = now + RepeatWindow;
        _lastAttackTarget = monster;

        PlayerAttack.Start(monster);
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
        var now = MeasureNow();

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
