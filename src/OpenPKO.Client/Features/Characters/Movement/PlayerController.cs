using System;
using System.Diagnostics.CodeAnalysis;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.GroundItems;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.Poses;
using OpenPKO.Client.Features.SceneEvents;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Characters.Movement;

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

    private StateRestrictions _stateRestrictions = null!;

    private Vector2 _lastTarget;

    private double _repeatEnd;

    private Character? _lastAttackTarget;

    private double _attackRepeatEnd;

    private LastHoveredTarget _lastHoveredTarget = null!;

    private MoveInputState _state;

    private double _stateCountdown;

    private double _shortClickEnd;

    private Vector2 _rightPressPosition;

    private bool _isHoldingSkillCursor;

    private bool _resumesHeldWalk;

    [Export] public double RepeatWindow { get; set; } = 0.1;

    [Export] public double HoldDuration { get; set; } = 0.2;

    [Export] public double FollowInterval { get; set; } = 0.5;

    [Export] public double HoverWindow { get; set; } = 0.5;

    [Export] public float HoverDistance { get; set; } = 2.3f;

    [Export] public double ShortClickDuration { get; set; } = 0.2;

    [Export] public float ShortClickDistance { get; set; } = 4f;

    [Export] public MoveTargetMarker MoveTargetMarker { get; set; } = null!;

    [Export] public ClickRing ClickRing { get; set; } = null!;

    [Export] public PlayerAttack PlayerAttack { get; set; } = null!;

    [Export] public AttackSign AttackSign { get; set; } = null!;

    [Export] public AreaMarker AreaMarker { get; set; } = null!;
    [Export] public SkillRangeIndicator SkillRangeIndicator { get; set; } = null!;

    [Export] public GroundItemSpawner GroundItems { get; set; } = null!;

    [Export] public NameplateLayer Nameplates { get; set; } = null!;

    public Character? HoveredCharacter { get; private set; }

    public GroundItem? HoveredGroundItem { get; private set; }

    public Vector2? AimedGroundPoint { get; private set; }

    public Character? HighlightedCharacter { get; private set; }

    [Signal]
    public delegate void NpcClickedEventHandler(uint npcId);

    [Signal]
    public delegate void SceneEventClickedEventHandler(uint worldId);

    [Signal]
    public delegate void GroundItemClickedEventHandler(uint worldId);

    [Signal]
    public delegate void TargetClickedEventHandler();

    [Signal]
    public delegate void GroundClickedEventHandler();

    public event Action<PlacedPostureObject>? PostureObjectClicked;

    public event Action<Vector2>? RestClicked;

    public event Action<Character>? MonsterInfoRequested;

    public event Action<Character, Vector2>? PlayerMenuRequested;

    public event Action<uint>? StallSignClicked;

    public event Action<uint>? FollowRequested;

    public event Action? FollowCancelRequested;

    public override void _Ready()
    {
        SetProcess(false);
        SetProcessUnhandledInput(false);
    }

    public void Setup(Camera3D camera, Node3D worldRoot, MapGrid mapGrid, PredictedMotion predictedMotion,
        InputGate inputGate, CharacterPicker characterPicker, SceneEventPicker sceneEventPicker,
        PostureObjectPicker postureObjectPicker, MainCharacterPose mainCharacterPose,
        WorldCursorService worldCursorService, StateRestrictions stateRestrictions)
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
        _stateRestrictions = stateRestrictions;
        _lastHoveredTarget = new LastHoveredTarget(HoverWindow, HoverDistance);
        _state = MoveInputState.Idle;
        _resumesHeldWalk = false;

        SkillRangeIndicator.Setup(mapGrid, predictedMotion);
        AttackSign.Ring.Setup(mapGrid);
        SetProcess(true);
        SetProcessUnhandledInput(true);
    }

    public void Release()
    {
        SetProcess(false);
        SetProcessUnhandledInput(false);

        _state = MoveInputState.Idle;
        _resumesHeldWalk = false;
        Nameplates.ChangeHoveredStallSign(null);
        HoveredCharacter = null;
        HoveredGroundItem = null;
        HighlightedCharacter = null;
        AimedGroundPoint = null;

        MoveTargetMarker.Hide();
        AttackSign.Clear();
        AreaMarker.Clear();
        SkillRangeIndicator.Clear();
        ReleaseSkillCursor();
    }

    public override void _UnhandledInput(InputEvent received)
    {
        if (_inputGate.IsBlocked || received is not InputEventMouseButton click || IsWheel(click.ButtonIndex))
        {
            return;
        }

        if (click.ButtonIndex == MouseButton.Right)
        {
            FollowRightButton(click);
        }

        if (click is not { Pressed: true } press)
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

        if (PickInspectedMonster(PickRay.From(_camera, press.Position), press.AltPressed) is { } inspected)
        {
            PlayerAttack.StopRepeat();
            MonsterInfoRequested?.Invoke(inspected);

            return;
        }

        if (!_stateRestrictions.CanWalk)
        {
            if (FindFollowTarget(press) == null)
            {
                FollowCancelRequested?.Invoke();
            }

            return;
        }

        if (Nameplates.FindStallSign(press.Position) is { } sellerId)
        {
            _state = MoveInputState.Idle;

            PlayerAttack.Stop();
            StallSignClicked?.Invoke(sellerId);

            return;
        }

        PlayerAttack.StopRepeat();
        AttackSign.Clear();

        if (FindFollowTarget(press) is { } followTarget)
        {
            FollowRequested?.Invoke(followTarget.State.WorldId);

            return;
        }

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
        var isForced = IsForcedAttack(press.CtrlPressed, press.ShiftPressed);

        if (PlayerAttack.ArmedSkill.Skill is { } armedSkill)
        {
            if (PickSkillTarget(ray, isForced) is { } skillTarget
                && (isForced
                    ? CanForceCast(armedSkill, skillTarget)
                    : PlayerAttack.CanTarget(skillTarget) || IsCheckedLifeTarget(armedSkill, skillTarget)))
            {
                if (isForced ? PlayerAttack.CheckCooldown(armedSkill) : PlayerAttack.CheckCast(skillTarget))
                {
                    Attack(skillTarget, armedSkill, press.ShiftPressed, isForced);
                }
            }
            else if (ArmedSkill.FindCastKind(armedSkill) == CastKind.Ground && groundPoint is { } castPoint)
            {
                if (isForced ? PlayerAttack.CheckCooldown(armedSkill) : PlayerAttack.CheckCast(null))
                {
                    CastOnGround(armedSkill, castPoint, press.ShiftPressed);
                }
            }
            else
            {
                ClickGround(groundPoint);
            }

            return;
        }

        var pointerCandidates = PickPointerCandidates(ray, press.Position);

        if (pointerCandidates.SceneEvent is { IsClickable: true } sceneEvent)
        {
            _state = MoveInputState.Idle;

            PlayerAttack.Stop();
            EmitSignal(SignalName.SceneEventClicked, sceneEvent.Spot.WorldId);

            return;
        }

        if (pointerCandidates.GroundItem is { } groundItem)
        {
            if (!groundItem.IsPickable)
            {
                ClickGround(groundPoint);

                return;
            }

            _state = MoveInputState.Idle;

            PlayerAttack.Stop();
            MoveTargetMarker.Hide();
            EmitSignal(SignalName.GroundItemClicked, groundItem.WorldId);

            return;
        }

        var character = pointerCandidates.Character;

        if (isForced && PlayerAttack.CanForceAttack(character))
        {
            if (PlayerAttack.CheckCooldown(PlayerAttack.DefaultSkill))
            {
                Attack(character, isForced: true);
            }

            return;
        }

        if (isForced && PlayerAttack.DefaultSkill is { } defaultSkill
                     && ArmedSkill.FindCastKind(defaultSkill) == CastKind.Ground && groundPoint is { } forcedPoint)
        {
            if (PlayerAttack.CheckCooldown(defaultSkill))
            {
                CastOnGround(defaultSkill, forcedPoint, repeats: false);
            }

            return;
        }

        if (PlayerAttack.CanAttack(character))
        {
            Attack(character);

            return;
        }

        if (character != null && PlayerAttack.FindLifeSkill(character) is { } lifeSkill)
        {
            if (PlayerAttack.CheckCast(lifeSkill, character))
            {
                CastLifeSkill(character, lifeSkill);
            }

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

        ClickGround(groundPoint);
    }

    public void Halt()
    {
        _resumesHeldWalk = _state != MoveInputState.Idle;
        _state = MoveInputState.Idle;

        MoveTargetMarker.Hide();
        PlayerAttack.End();
        _predictedMotion.Halt();
    }

    public void CastArmedSkill(Character target)
    {
        var caster = _predictedMotion.Character;

        if (PlayerAttack.ArmedSkill.Skill is not { } skill || caster.IsDead
            || (target != caster && !_stateRestrictions.CanWalk))
        {
            return;
        }

        PlayerAttack.StopRepeat();

        var isOnGround = ArmedSkill.FindCastKind(skill) == CastKind.Ground;

        if (PlayerAttack.CheckCast(isOnGround ? null : target) && (isOnGround || PlayerAttack.CanTarget(target)))
        {
            Attack(target, skill);
        }
    }

    public void EndHeldWalk()
    {
        _resumesHeldWalk = false;
        _state = MoveInputState.Idle;

        MoveTargetMarker.Hide();
    }

    public void ResumeHeldWalk()
    {
        var resumes = _resumesHeldWalk && _inputGate.IsActionPressed(MoveAction);

        _resumesHeldWalk = false;

        if (!resumes)
        {
            return;
        }

        _state = MoveInputState.FollowingCursor;
        _stateCountdown = 0;

        FollowCursor(0);
    }

    public override void _Process(double delta)
    {
        HoldSkillCursor();
        ShowWorldHover();
        PlaceSkillRangeIndicator();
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
        HoveredGroundItem = null;
        HighlightedCharacter = null;
        AimedGroundPoint = null;
        AreaMarker.Clear();

        var signSellerId = IsPointerOnWorld() && _stateRestrictions.CanWalk
            ? Nameplates.FindStallSign(viewport.GetMousePosition())
            : null;

        Nameplates.ChangeHoveredStallSign(signSellerId);

        if (!IsPointerOnWorld())
        {
            return;
        }

        var ray = PickRay.From(_camera, viewport.GetMousePosition());

        if (!_stateRestrictions.CanWalk)
        {
            HoveredCharacter = _characterPicker.Pick(ray);
            _worldCursorService.SetCursor(WorldCursor.Forbid);

            return;
        }

        if (signSellerId != null)
        {
            _worldCursorService.SetCursor(WorldCursor.Active);

            return;
        }

        var isForced = IsForcedAttack(Input.IsKeyPressed(Key.Ctrl), Input.IsKeyPressed(Key.Shift));

        if (PlayerAttack.ArmedSkill.Skill is { } armedSkill)
        {
            var picked = PickSkillTarget(ray, isForced);
            var isForcedTarget = isForced && CanForceCast(armedSkill, picked);
            var skillTarget = isForcedTarget || PlayerAttack.CanCast(picked) ? picked : null;

            HoveredCharacter = skillTarget;
            HighlightedCharacter = isForcedTarget ? null : skillTarget;

            if (skillTarget == null && ArmedSkill.FindCastKind(armedSkill) == CastKind.Ground)
            {
                AimedGroundPoint = PickGround(viewport.GetMousePosition());
            }

            ShowAreaMarker(armedSkill, skillTarget);

            return;
        }

        if (_state == MoveInputState.FollowingCursor)
        {
            _worldCursorService.SetCursor(WorldCursor.Land);

            return;
        }

        if (PickInspectedMonster(ray, Input.IsKeyPressed(Key.Alt)) is { } inspected)
        {
            HoveredCharacter = inspected;
            HighlightedCharacter = inspected;
            StoreHoveredMonster(inspected);
            _worldCursorService.SetCursor(WorldCursor.Search);

            return;
        }

        var pointerCandidates = PickPointerCandidates(ray, viewport.GetMousePosition());

        if (pointerCandidates.SceneEvent is { } sceneEvent)
        {
            _worldCursorService.SetCursor(sceneEvent.Cursor);

            return;
        }

        if (pointerCandidates.GroundItem is { } groundItem)
        {
            HoveredGroundItem = groundItem;

            if (groundItem.IsPickable)
            {
                _worldCursorService.SetCursor(WorldCursor.Pick);
            }

            return;
        }

        var character = pointerCandidates.Character;

        HoveredCharacter = character;

        if (isForced && PlayerAttack.CanForceAttack(character))
        {
            _worldCursorService.SetCursor(WorldCursor.Attack);
        }
        else if (character is { State.ControlType: CharacterControlType.Npc })
        {
            HighlightedCharacter = character;
            _worldCursorService.SetCursor(WorldCursor.Chat);
        }
        else if (PlayerAttack.CanAttack(character))
        {
            HighlightedCharacter = character;
            StoreHoveredMonster(character);
            _worldCursorService.SetCursor(SelectCursor(WorldCursor.Attack, _stateRestrictions.CanAttack));
        }
        else if (character != null && PlayerAttack.FindLifeSkill(character) != null)
        {
            HighlightedCharacter = character;
            _worldCursorService.SetCursor(SelectCursor(WorldCursor.Attack, _stateRestrictions.CanUseSkills));
        }
        else if (IsOtherPlayerExceptPlayerKillingEnemy(character))
        {
            HighlightedCharacter = character;
            _worldCursorService.SetCursor(WorldCursor.Player);
        }
        else if (_postureObjectPicker.Pick(ray) != null)
        {
            _worldCursorService.SetCursor(WorldCursor.Active);
        }
    }

    private bool IsOtherPlayerExceptPlayerKillingEnemy([NotNullWhen(true)] Character? character)
    {
        var mainCharacter = _predictedMotion.Character;

        return character is { State.ControlType: CharacterControlType.Player } && character != mainCharacter
                                                                             && !CastCheck.IsPlayerKillingEnemy(
                                                                                 mainCharacter.State, character.State);
    }

    private Character? FindFollowTarget(InputEventMouseButton press)
    {
        if (!press.AltPressed || IsForcedAttack(press.CtrlPressed, press.ShiftPressed)
                              || PlayerAttack.ArmedSkill.Skill != null
                              || Nameplates.FindStallSign(press.Position) != null)
        {
            return null;
        }

        var pointerCandidates = PickPointerCandidates(PickRay.From(_camera, press.Position), press.Position);

        if (pointerCandidates.SceneEvent is { IsClickable: true } || pointerCandidates.GroundItem != null)
        {
            return null;
        }

        return IsOtherPlayerExceptPlayerKillingEnemy(pointerCandidates.Character) ? pointerCandidates.Character : null;
    }

    private PointerCandidates PickPointerCandidates(PickRay ray, Vector2 screenPosition)
    {
        var sceneEvent = _sceneEventPicker.Pick(ray);

        if (sceneEvent is { Spot.IsPortal: true }
            && _characterPicker.PickTarget(ray, PlayerAttack.CanAttack) is { } enemy)
        {
            return new PointerCandidates(null, null, enemy);
        }

        return new PointerCandidates(sceneEvent, GroundItems.Pick(ray, screenPosition), _characterPicker.Pick(ray));
    }

    private Character? PickInspectedMonster(PickRay ray, bool isAltPressed)
    {
        return isAltPressed && _characterPicker.Pick(ray) is { } character && IsMonster(character) ? character : null;
    }

    private void ShowAreaMarker(SkillEntry skill, Character? target)
    {
        var area = PlayerAttack.FindArea(skill);

        if (area.Shape == AreaShape.None)
        {
            return;
        }

        var point = skill.Target.Area?.Kind switch
        {
            SkillAreaKind.Area => AimedGroundPoint,
            SkillAreaKind.Splash => target?.Motion.MapPosition,
            _ => null
        };

        if (point is { } areaPoint)
        {
            AreaMarker.ShowArea(_mapGrid,
                PlacedArea.Place(area, _predictedMotion.Character.Motion.MapPosition, areaPoint), skill.IsHelpful);
        }
    }

    private void PlaceSkillRangeIndicator()
    {
        if (PlayerAttack.ArmedSkill.Skill is not { } skill || skill.Id == PlayerAttack.DefaultSkillId)
        {
            SkillRangeIndicator.Clear();

            return;
        }

        SkillRangeIndicator.Place(skill, HighlightedCharacter, AimedGroundPoint);
    }

    private static bool IsMonster([NotNullWhen(true)] Character? character)
    {
        return character is { State.ControlType: CharacterControlType.Monster };
    }

    private static bool IsCheckedLifeTarget(SkillEntry skill, Character target)
    {
        return ArmedSkill.FindCastKind(skill) == CastKind.Character && target.LifeTarget != null;
    }

    private static AttackSignRing SelectRing(SkillEntry? skill, Character target)
    {
        if (skill?.IsHelpful == true)
        {
            return AttackSignRing.Helpful;
        }

        return skill != null && target.LifeTarget == skill.Target.Type
            ? AttackSignRing.Resource
            : AttackSignRing.Harmful;
    }

    private static bool IsForcedAttack(bool isCtrlPressed, bool isShiftPressed)
    {
        return isCtrlPressed && !isShiftPressed;
    }

    private Character? PickSkillTarget(PickRay ray, bool isForced)
    {
        return (isForced ? null : _characterPicker.PickTarget(ray, PlayerAttack.CanCast)) ?? _characterPicker.Pick(ray);
    }

    private bool CanForceCast(SkillEntry skill, [NotNullWhen(true)] Character? target)
    {
        return ArmedSkill.FindCastKind(skill) == CastKind.Character && PlayerAttack.CanForceAttack(target);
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

    private void Attack(Character target, SkillEntry? skill = null, bool repeats = false, bool isForced = false)
    {
        if (skill == null && !isForced && !PlayerAttack.CheckAttack())
        {
            return;
        }

        var now = MeasureNow();

        MarkClickedTarget(target, skill ?? PlayerAttack.DefaultSkill);

        if (skill == null && target == _lastAttackTarget && now <= _attackRepeatEnd)
        {
            return;
        }

        _attackRepeatEnd = now + RepeatWindow;
        _lastAttackTarget = target;

        if (skill != null)
        {
            PlayerAttack.Cast(skill, target, repeats, isForced);
        }
        else
        {
            PlayerAttack.Start(target, isForced);
        }
    }

    private void CastLifeSkill(Character target, SkillEntry skill)
    {
        MarkClickedTarget(target, skill);
        PlayerAttack.Cast(skill, target, repeats: true);
    }

    private void MarkClickedTarget(Character target, SkillEntry? skill)
    {
        _state = MoveInputState.Idle;

        MoveTargetMarker.Hide();
        AttackSign.ShowOn(target, SelectRing(skill, target));
        EmitSignal(SignalName.TargetClicked);
    }

    private void CastOnGround(SkillEntry skill, Vector2 groundPoint, bool repeats)
    {
        _state = MoveInputState.Idle;

        MoveTargetMarker.Hide();
        EmitSignal(SignalName.GroundClicked);
        PlayerAttack.Cast(skill, groundPoint, repeats);
    }

    private void ClickGround(Vector2? groundPoint)
    {
        PlayerAttack.Stop();
        EmitSignal(SignalName.GroundClicked);

        _state = MoveInputState.Pressed;
        _stateCountdown = HoldDuration;

        MoveToClick(groundPoint);
    }

    private void FollowRightButton(InputEventMouseButton click)
    {
        var now = MeasureNow();

        if (click.Pressed)
        {
            _shortClickEnd = now + ShortClickDuration;
            _rightPressPosition = click.Position;

            return;
        }

        var isShortClick = now <= _shortClickEnd
                           && click.Position.DistanceTo(_rightPressPosition) <= ShortClickDistance;

        _shortClickEnd = double.NegativeInfinity;

        if (!isShortClick)
        {
            return;
        }

        if (PlayerAttack.ArmedSkill.Skill != null)
        {
            PlayerAttack.ArmedSkill.Cancel();

            return;
        }

        if (_characterPicker.PickWithMainCharacter(PickRay.From(_camera, click.Position)) is
            { State.ControlType: CharacterControlType.Player } player)
        {
            PlayerMenuRequested?.Invoke(player, click.Position);
        }
    }

    private void HoldSkillCursor()
    {
        if (PlayerAttack.ArmedSkill.Skill == null)
        {
            ReleaseSkillCursor();

            return;
        }

        _isHoldingSkillCursor = true;
        _worldCursorService.Hold(SelectCursor(WorldCursor.Skill,
            _stateRestrictions.CanUseSkills && (_stateRestrictions.CanWalk || !IsPointerOnWorld())));
    }

    private static WorldCursor SelectCursor(WorldCursor cursor, bool isAllowed)
    {
        return isAllowed ? cursor : WorldCursor.Forbid;
    }

    private bool IsPointerOnWorld()
    {
        return !_inputGate.IsBlocked && GetViewport().FindHoveredBlockingControl() == null;
    }

    private void ReleaseSkillCursor()
    {
        if (!_isHoldingSkillCursor)
        {
            return;
        }

        _isHoldingSkillCursor = false;
        _worldCursorService.Release();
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

        if (viewport.FindHoveredBlockingControl() == null
            && _groundPicker.TryPick(_camera, viewport.GetMousePosition(), out var point))
        {
            _predictedMotion.RunToward(point);
        }
    }

    private readonly record struct PointerCandidates(
        PickedSceneEvent? SceneEvent,
        GroundItem? GroundItem,
        Character? Character);
}
