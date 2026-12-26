using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Logging;
using RigAnimationEvent = OpenPKO.Contracts.Tables.Rigs.AnimationEvent;

namespace OpenPKO.Client.Features.Combat;

public partial class CharacterAttack : Node
{
    private const FightStates StartingStates = FightStates.Stop;

    private const float NormalSpeed = 1f;

    private static readonly Dictionary<string, PoseMoment> PoseMoments = new Dictionary<string, PoseMoment>
    {
        [RigAnimationEvent.Begin] = new PoseMoment(HitTrigger.Begin, CastEvent.Begin),
        [RigAnimationEvent.Hit] = new PoseMoment(HitTrigger.Hit, CastEvent.Hit),
        [RigAnimationEvent.Mine] = new PoseMoment(HitTrigger.Hit, CastEvent.Hit),
        [RigAnimationEvent.Gather] = new PoseMoment(HitTrigger.Hit, CastEvent.Hit),
        [RigAnimationEvent.End] = new PoseMoment(HitTrigger.End, CastEvent.End),
    };

    private static readonly PoseMoment[] MomentsAfterBegin =
        [PoseMoments[RigAnimationEvent.Hit], PoseMoments[RigAnimationEvent.End]];

    private Character _character = null!;

    private HitQueue _hitQueue = null!;

    private Character? _target;

    private Vector2? _attackPoint;

    private TimeSpan? _skillTime;

    private bool _isServerEnded;

    private bool _hasSwung;

    private bool _isNextSwingDue;

    private SwingPhase _phase;

    private bool _isHitPlayed;

    private int _action;

    private int _nextActionIndex;

    public event Action<SkillEntry>? SwingStarted;

    public SkillEntry? Skill { get; private set; }

    public int? FightId { get; private set; }

    public int? LastFightId { get; private set; }

    public bool IsRunning => Skill != null;

    public bool IsFinishing { get; private set; }

    public static CharacterAttack Create(Character character, HitQueue hitQueue)
    {
        var attack = new CharacterAttack
        {
            Name = nameof(CharacterAttack),
            _character = character,
            _hitQueue = hitQueue,
        };

        attack.SetProcess(false);
        character.AnimationEvent += attack.FollowPose;

        return attack;
    }

    public override void _ExitTree()
    {
        End();
    }

    public override void _Process(double delta)
    {
        if (Skill is not { } skill)
        {
            return;
        }

        if (_character.IsDead)
        {
            End();

            return;
        }

        var target = FindShownTarget();
        var isTurning = _character.Motion.IsTurning;

        if (skill.Target.Distance > 0 && !_character.IsShip && target != _character
            && (target?.Motion.MapPosition ?? _attackPoint) is { } facePoint)
        {
            _character.Motion.FaceToward(facePoint);
        }

        var isFinishing = IsFinishing || (_isServerEnded && _hasSwung);
        var isSwingDue = !isFinishing || _hitQueue.CountWaiting(_character.State.WorldId) > 0;

        if (!isSwingDue && _phase != SwingPhase.Playing)
        {
            End();
        }
        else if (isSwingDue && (_phase == SwingPhase.None || (_isNextSwingDue && _phase == SwingPhase.Ended))
                 && !_character.Motion.IsMoving && !_character.Motion.IsWalkDue
                 && (_character.IsShip || !isTurning))
        {
            Swing(MeasureSkillTime());
        }
    }

    public void Start(SkillEntry skill, Character? target, TimeSpan? skillTime = null, Vector2? attackPoint = null)
    {
        End();

        Skill = skill;
        _target = target;
        _skillTime = skillTime;
        _attackPoint = attackPoint;

        _hitQueue.Open(_character.State.WorldId, skill.Id, skill.Impact.Trigger, skill.Cast.Repeats);
        SetProcess(true);
    }

    public void ChangeFight(int fightId, Vector2? attackPoint)
    {
        if (!IsRunning)
        {
            return;
        }

        _isNextSwingDue |= FightId is { } fight && fight != fightId && !Skill!.Cast.Repeats;
        FightId = fightId;
        LastFightId = fightId;
        _attackPoint = attackPoint ?? _attackPoint;
        _hitQueue.SetFight(_character.State.WorldId, fightId);
    }

    public void Follow(CharacterCastEvent cast, SkillEntry? skill, Character? target)
    {
        var attackPoint = cast.TargetPosition is { } point ? new Vector2(point.X, point.Y) : (Vector2?)null;

        if (IsRunning && FightId == cast.FightId)
        {
            _skillTime = cast.SkillTime;
            _isServerEnded |= cast.FightState != FightStates.None;
            ChangeFight(cast.FightId, attackPoint);

            return;
        }

        if ((cast.FightState & ~StartingStates) != 0)
        {
            return;
        }

        if (skill == null)
        {
            Log.Warning($"the attack of {_character.State.Name} ({cast.WorldId}) does not show, because the skill "
                        + $"table has no skill {cast.SkillId}");

            return;
        }

        Start(skill, target, cast.SkillTime);
        ChangeFight(cast.FightId, attackPoint);
        _isServerEnded = cast.FightState != FightStates.None;
    }

    public void Finish()
    {
        IsFinishing = true;
    }

    public void FinishAfterSwing()
    {
        _isServerEnded = true;
    }

    public void End()
    {
        if (!IsRunning)
        {
            return;
        }

        PlayMomentsAfterStop();

        Skill = null;
        FightId = null;
        _target = null;
        _attackPoint = null;
        _skillTime = null;
        _isServerEnded = false;
        _hasSwung = false;
        _isNextSwingDue = false;
        _phase = SwingPhase.None;
        _nextActionIndex = 0;
        IsFinishing = false;

        SetProcess(false);
        _hitQueue.Close(_character.State.WorldId);
        _character.EndSwing();
    }

    private TimeSpan MeasureSkillTime()
    {
        return _skillTime ?? _character.State.AttackTime;
    }

    private Character? FindShownTarget()
    {
        return _target is { } target && IsInstanceValid(target) && target.IsInsideTree() ? target : null;
    }

    private Vector2 FindAttackPoint(Character target)
    {
        return _attackPoint ?? target.Motion.MapPosition;
    }

    private void Swing(TimeSpan time)
    {
        var skill = Skill!;
        var actionIds = skill.Cast.ActionIds;
        var isFirstSwing = !_hasSwung;

        _phase = SwingPhase.Ended;
        _hasSwung = true;
        _isNextSwingDue = false;

        if (isFirstSwing)
        {
            SwingStarted?.Invoke(skill);
        }

        if (actionIds.Length == 0)
        {
            return;
        }

        _action = actionIds.Length == 1 ? actionIds[0]
            : skill.Cast.PicksRandomAction ? actionIds[Random.Shared.Next(actionIds.Length)]
            : actionIds[_nextActionIndex++ % actionIds.Length];

        _character.Swing(_action, skill.Cast.Repeats && actionIds.Length == 1 ? PlayMode.Loop : PlayMode.Once,
            _character.IsShip ? TimeSpan.Zero : time, skill.Cast.Repeats ? 0f : NormalSpeed);
    }

    private void FollowPose(int action, string name)
    {
        if (Skill is not { } skill || _phase == SwingPhase.None)
        {
            return;
        }

        var attackerId = _character.State.WorldId;

        if (action != _action)
        {
            if (name == RigAnimationEvent.Begin)
            {
                PlayMomentsAfterStop();
                _phase = SwingPhase.None;
                _hitQueue.StopPose(attackerId);
            }

            return;
        }

        if (!PoseMoments.TryGetValue(name, out var moment))
        {
            return;
        }

        var target = FindShownTarget();

        if (moment.Trigger == HitTrigger.Begin)
        {
            _phase = SwingPhase.Playing;
            _isHitPlayed = false;
            _hitQueue.StartPose(attackerId, _character.CountHitEvents(action));
        }

        _isHitPlayed |= moment.Trigger == HitTrigger.Hit;

        PlayMoment(skill, moment, target);

        if (moment.Trigger != HitTrigger.End)
        {
            return;
        }

        _phase = SwingPhase.Ended;

        var isFinishing = IsFinishing || _isServerEnded;

        if (isFinishing && (!skill.Cast.Repeats || _hitQueue.CountWaiting(attackerId) == 0))
        {
            End();
        }
        else if (skill.Cast is { Repeats: true, ActionIds.Length: > 1 })
        {
            Swing(_hitQueue.FindLoopTime(attackerId, MeasureSkillTime()));
        }
    }

    private void PlayMomentsAfterStop()
    {
        if (Skill is not { } skill || FightId == null || _phase != SwingPhase.Playing || _character.IsDead)
        {
            return;
        }

        _phase = SwingPhase.Ended;

        var target = FindShownTarget();

        foreach (var moment in MomentsAfterBegin)
        {
            if (moment.Trigger != HitTrigger.Hit || !_isHitPlayed)
            {
                PlayMoment(skill, moment, target);
            }
        }
    }

    private void PlayMoment(SkillEntry skill, PoseMoment moment, Character? target)
    {
        var attackPoint = target != null ? FindAttackPoint(target) : _attackPoint;

        if (_hitQueue.ReleaseAtMoment(_character.State.WorldId, moment.Trigger) && attackPoint is { } point)
        {
            _character.PlayImpact(skill.Impact, target, point);
        }

        _character.PlaySkillSounds(skill, moment.CastEvent);

        if (attackPoint != null)
        {
            PlayCast(skill, moment.CastEvent, target);
        }

        if (moment.Trigger == HitTrigger.Hit && _character.State.ControlType == CharacterControlType.Player)
        {
            target?.PlayHitPose();
        }
    }

    private async void PlayCast(SkillEntry skill, CastEvent castEvent, Character? target)
    {
        await _character.PlayCastEffects(skill, castEvent, target);

        if (target == null || skill.Cast.Projectile?.At != castEvent || skill.Impact.Trigger != HitTrigger.Projectile)
        {
            return;
        }

        _character.PlayImpact(skill.Impact, target, FindAttackPoint(target));

        if (Skill == skill)
        {
            _hitQueue.ReleaseAtMoment(_character.State.WorldId, HitTrigger.Projectile);
        }
    }

    private record PoseMoment(HitTrigger Trigger, CastEvent CastEvent);

    private enum SwingPhase
    {
        None,
        Playing,
        Ended,
    }
}
