using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Combat;

public partial class PlayerAttack : Node
{
    private const FightStates SendAgainStates = FightStates.TargetOut | FightStates.Stop | FightStates.NoExpend;

    private const MoveStates SendAgainMoveStates = MoveStates.Arrive | MoveStates.Block;

    private const int SitSkillId = 202;

    private const int SetStallSkillId = 241;

    private const int ReadSkillId = 461;

    private readonly List<IDisposable> _subscriptions = [];

    private readonly SkillRepeat _skillRepeat = new();

    private IServerConnection? _connection;

    private PredictedMotion? _predictedMotion;

    private SkillTable _skillTable = null!;

    private int? _lastFightId;

    private int? _unansweredCastSkillId;

    private SkillBag _skillBag = null!;

    private CastCheck _castCheck = null!;

    private AttackSendGuard? _sendGuard;

    private bool _isSendDue;

    private bool _isCasting;

    private bool _resumesAttack;

    private Character? _repeatTarget;

    private Vector2? _repeatPoint;

    [Export] public double SendInterval { get; set; } = 0.3;

    [Export] public int MaximumSendsWithoutFight { get; set; } = 3;

    [Export] public double RepeatInterval { get; set; } = 0.5;

    public event Action? TargetChanged;

    public event Action<LocalizedText>? CastFailed;

    public event Action? SitCast;

    public Character? Target { get; private set; }

    public int DefaultSkillId => _skillBag.DefaultSkillId;

    public SkillEntry? DefaultSkill => _skillTable.TryGetById(DefaultSkillId, out var skill) ? skill : null;

    public ArmedSkill ArmedSkill { get; } = new();

    public Action<int>? StallSetupAction { get; set; }

    public Action? ReadBookAction { get; set; }

    public override void _Ready()
    {
        SetProcess(false);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
        {
            Release();
        }
    }

    public void Setup(IServerConnection connection, PredictedMotion predictedMotion, SkillTable skillTable,
        SkillBag skillBag, CastCheck castCheck)
    {
        Release();

        _connection = connection;
        _predictedMotion = predictedMotion;
        _skillTable = skillTable;
        _skillBag = skillBag;
        _castCheck = castCheck;

        _subscriptions.Add(connection.Subscribe<CharacterCastEvent>(FollowFight));
        _subscriptions.Add(connection.Subscribe<ActionFailedEvent>(FollowFailedAction));
        _subscriptions.Add(connection.Subscribe<CharacterHitEvent>(FollowHit));
        predictedMotion.AttackWalkEnded += FollowWalkEnd;
        predictedMotion.Character.Attack.SwingStarted += StartCooldown;

        SetProcess(true);
    }

    public void Release()
    {
        End();
        ArmedSkill.Cancel();
        _skillRepeat.Stop();
        _unansweredCastSkillId = null;
        _lastFightId = null;

        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();

        if (_predictedMotion is { } predictedMotion)
        {
            predictedMotion.AttackWalkEnded -= FollowWalkEnd;
            predictedMotion.Character.Attack.SwingStarted -= StartCooldown;
        }

        _predictedMotion = null;
        _connection = null;

        SetProcess(false);
    }

    public bool CanAttack([NotNullWhen(true)] Character? character)
    {
        return character is { IsDead: false } && _predictedMotion?.Character is { IsDead: false } attacker
               && !IsLifeSkill(DefaultSkill)
               && (character.State.ControlType == CharacterControlType.Monster
                   || CastCheck.IsPlayerKillingEnemy(attacker.State, character.State));
    }

    public bool CanForceAttack([NotNullWhen(true)] Character? character)
    {
        return character is { IsDead: false } && _predictedMotion?.Character is { IsDead: false } attacker
                                              && character != attacker;
    }

    public bool CanTarget([NotNullWhen(true)] Character? character)
    {
        return character != null && _predictedMotion?.Character is { IsDead: false } caster
                                 && ArmedSkill.CanCastOn(caster.State, character.State);
    }

    public bool CanCast([NotNullWhen(true)] Character? character)
    {
        return CanTarget(character)
               && CastCheck.CheckTarget(ArmedSkill.Skill!, _predictedMotion!.Character.State, character.State) == null;
    }

    public bool CheckCast(Character? target)
    {
        return CheckCast(ArmedSkill.Skill!, target);
    }

    public bool CheckCast(SkillEntry skill, Character? target)
    {
        var caster = _predictedMotion!.Character.State;

        return Report(_castCheck.CheckFireClick(skill)
                      ?? (target != null ? CastCheck.CheckTarget(skill, caster, target.State) : null));
    }

    public bool CheckAttack()
    {
        return Report(_castCheck.CheckAttackRestriction());
    }

    public bool CheckCooldown(SkillEntry? skill)
    {
        return skill != null && Report(_castCheck.CheckCooldown(skill));
    }

    public CastArea FindArea(SkillEntry skill)
    {
        return _skillBag.Find(skill.Id)?.Area ?? CastArea.None;
    }

    public void Start(Character target, bool isForced = false)
    {
        if (!(isForced ? CanForceAttack(target) : CanAttack(target)))
        {
            return;
        }

        if (target == Target && _isCasting)
        {
            _resumesAttack = true;
        }
        else if (target != Target || _predictedMotion!.Character.Attack.IsFinishing)
        {
            StartDefaultAttack(target);
        }
    }

    public SkillEntry? FindLifeSkill(Character target)
    {
        if (target is not { IsDead: false, LifeTarget: { } lifeTarget })
        {
            return null;
        }

        if (DefaultSkill is { } defaultSkill && defaultSkill.Target.Type == lifeTarget)
        {
            return defaultSkill;
        }

        return lifeTarget == SkillTargetType.Repair
            ? null
            : _skillBag.Skills.Where(bagSkill => bagSkill.IsActive)
                .Select(bagSkill => _skillTable.TryGetById(bagSkill.Id, out var skill) ? skill : null)
                .FirstOrDefault(skill => skill is { IsPlayerUpgradable: true } && skill.Target.Type == lifeTarget);
    }

    public void UseSkill(int skillId)
    {
        if (_predictedMotion?.Character is not { IsDead: false } caster
            || !_skillTable.TryGetById(skillId, out var skill) || skill.Type == SkillType.Passive)
        {
            return;
        }

        if (caster.SkillStates.HasToggleState(skill))
        {
            Log.Info($"turn off skill {skill.Id} of {caster.State.Name}: remove state {skill.Cast.ToggleStateId}");
            _connection!.Send(new RemoveSkillStateCommand(caster.State.WorldId, skill.Cast.ToggleStateId));

            return;
        }

        if (!Report(_castCheck.CheckArmPress(skill)))
        {
            return;
        }

        if (skill.Id is SetStallSkillId or ReadSkillId)
        {
            OpenForm(skill, caster);

            return;
        }

        if (ArmedSkill.IsAtOnce(skill))
        {
            Cast(skill, caster);

            if (skill.Id == SitSkillId)
            {
                SitCast?.Invoke();
            }
        }
        else
        {
            ArmedSkill.Arm(skill);
        }
    }

    public void UseSkillItem(int skillId)
    {
        if (_predictedMotion?.Character is not { IsDead: false } caster
            || !_skillTable.TryGetById(skillId, out var skill) || !Report(CastCheck.CheckForm(skill, caster.IsShip)))
        {
            return;
        }

        UseSkill(skillId);
    }

    public void Cast(SkillEntry skill, Character target, bool repeats = false, bool isForced = false)
    {
        ArmedSkill.Cancel();

        if (skill.Id == DefaultSkillId && target.LifeTarget == null)
        {
            Start(target, isForced);

            return;
        }

        var resumesAttack = !repeats && target == Target && (!_isCasting || _resumesAttack);

        Begin(target, skill, isCast: true);
        _resumesAttack = resumesAttack;

        if (repeats)
        {
            StartRepeat(skill, target, null);
        }
    }

    public void Cast(SkillEntry skill, Vector2 groundPoint, bool repeats = false)
    {
        if (_predictedMotion?.Character is not { IsDead: false } caster)
        {
            return;
        }

        ArmedSkill.Cancel();
        Begin(caster, skill, isCast: true, groundPoint);

        if (repeats)
        {
            StartRepeat(skill, caster, groundPoint);
        }
    }

    public void StopRepeat()
    {
        _skillRepeat.Stop();
    }

    public void Stop()
    {
        if (Target == null)
        {
            return;
        }

        if (_unansweredCastSkillId is { } skillId)
        {
            _skillBag.CooldownClock.Stop(skillId);
        }

        End();
        _predictedMotion!.Stop();
    }

    public void End()
    {
        var hadTarget = Target != null;

        Target = null;
        _isSendDue = false;
        _isCasting = false;
        _resumesAttack = false;

        if (hadTarget)
        {
            TargetChanged?.Invoke();
        }

        if (_predictedMotion?.Character is { } character && IsInstanceValid(character))
        {
            character.Attack.End();
        }
    }

    public override void _Process(double delta)
    {
        if (!_isCasting)
        {
            RepeatCast();
        }

        if (Target is not { } target || _predictedMotion is not { Character: var character } predictedMotion)
        {
            return;
        }

        var attack = character.Attack;

        if (!IsInstanceValid(target) || !target.IsInsideTree() || character.IsDead)
        {
            End();
        }
        else if (attack.Skill is not { } skill)
        {
            EndCast(target);
        }
        else if (target.IsDead)
        {
            attack.Finish();
        }
        else if (predictedMotion.IsAttacking)
        {
            _isSendDue = false;
        }
        else if (_isCasting)
        {
            attack.FinishAfterSwing();
        }
        else if (!attack.IsFinishing && (!_isSendDue || !ContinueAttack(target, predictedMotion, skill)))
        {
            attack.Finish();
        }
    }

    private bool Report(CastFailure? failure)
    {
        if (failure?.Text is { } text)
        {
            CastFailed?.Invoke(text);
        }

        return failure == null;
    }

    private void OpenForm(SkillEntry skill, Character caster)
    {
        ArmedSkill.Cancel();

        if (skill.Id == ReadSkillId)
        {
            (ReadBookAction ?? ReportNotAvailable)();

            return;
        }

        var level = _skillBag.Find(skill.Id)?.Level ?? 0;
        var job = caster.State.Job;

        if (!SkillBag.IsForJob(skill, job) || level > skill.MaxLevel)
        {
            Log.Error($"the stall setup of {caster.State.Name} did not open, because skill {skill.Id} level {level} "
                      + $"is more than its maximum for job {job}");

            return;
        }

        (StallSetupAction ?? (_ => ReportNotAvailable()))(level);
    }

    private void ReportNotAvailable()
    {
        CastFailed?.Invoke(new LocalizedText("skill-check.not-available"));
    }

    private static bool IsLifeSkill(SkillEntry? skill)
    {
        return skill?.Target.Type is SkillTargetType.Tree or SkillTargetType.Mine or SkillTargetType.Fish
            or SkillTargetType.Salvage or SkillTargetType.Repair;
    }

    private static double MeasureNow()
    {
        return Time.GetTicksMsec() / 1000.0;
    }

    private void StartDefaultAttack(Character target)
    {
        if (!_skillTable.TryGetById(DefaultSkillId, out var skill))
        {
            Log.Warning($"the attack on {target.State.Name} did not start, because the skill table has no default "
                        + $"skill {DefaultSkillId}");

            return;
        }

        Begin(target, skill, isCast: false);
    }

    private void Begin(Character target, SkillEntry skill, bool isCast, Vector2? groundPoint = null)
    {
        var predictedMotion = _predictedMotion!;

        Target = target;
        TargetChanged?.Invoke();
        _isCasting = isCast;
        _resumesAttack = false;
        _unansweredCastSkillId = isCast ? skill.Id : _unansweredCastSkillId;
        predictedMotion.Character.Attack.Start(skill, groundPoint == null ? target : null, MeasureSkillTime(skill),
            groundPoint);
        _isSendDue = false;
        _sendGuard = new AttackSendGuard(SendInterval, MaximumSendsWithoutFight, MeasureNow());
        _skillRepeat.Delay(MeasureReadyTime(skill));

        Log.Info($"{(isCast ? "cast" : "attack")} on {target.State.Name} ({target.State.WorldId}) with skill "
                 + $"{skill.Id}");

        SendAttack(predictedMotion, target, skill, groundPoint);
    }

    private void SendAttack(PredictedMotion predictedMotion, Character target, SkillEntry skill, Vector2? groundPoint)
    {
        var castKind = ArmedSkill.FindCastKind(skill);

        if (castKind == CastKind.CasterPosition)
        {
            predictedMotion.CastAtServerPosition(skill.Id);
        }
        else if (groundPoint is { } point)
        {
            predictedMotion.MoveToAttack(point, skill.Id, MeasureRange(null, skill));
        }
        else if (castKind == CastKind.Ground)
        {
            predictedMotion.MoveToAttack(target.Motion.RemainingPoints.LastOrDefault(target.Motion.MapPosition),
                skill.Id, MeasureRange(null, skill));
        }
        else
        {
            predictedMotion.MoveToAttack(target, skill.Id, MeasureRange(target, skill));
        }
    }

    private void StartRepeat(SkillEntry skill, Character target, Vector2? groundPoint)
    {
        _repeatTarget = target;
        _repeatPoint = groundPoint;
        _skillRepeat.Start(skill, RepeatInterval, MeasureNow());
    }

    private void RepeatCast()
    {
        if (_skillRepeat.Skill is not { } skill || _repeatTarget is not { } target
            || _skillBag.CooldownClock.IsRunning(skill.Id, DateTime.UtcNow))
        {
            return;
        }

        if (_skillRepeat.TakeTurn(MeasureNow(), () => CanRepeatCast(skill, target)))
        {
            Begin(target, skill, isCast: true, _repeatPoint);
        }
    }

    private bool CanRepeatCast(SkillEntry skill, Character target)
    {
        if (_predictedMotion is not { Character: { IsDead: false } caster } predictedMotion)
        {
            return false;
        }

        if (!Report(_castCheck.CheckFireRestriction(skill)) || _castCheck.CheckFireClick(skill) != null)
        {
            return false;
        }

        return _repeatPoint is { } point
            ? predictedMotion.IsInRange(point, MeasureRange(null, skill))
            : IsInstanceValid(target) && target.IsInsideTree()
                                      && ArmedSkill.CanCastOn(skill, caster.State, target.State)
                                      && CastCheck.CheckTarget(skill, caster.State, target.State) == null;
    }

    private void EndCast(Character target)
    {
        if (_isCasting && _resumesAttack && CanAttack(target))
        {
            _resumesAttack = false;

            StartDefaultAttack(target);
        }
        else
        {
            End();
        }
    }

    private TimeSpan? MeasureSkillTime(SkillEntry skill)
    {
        return skill.Cast.Cooldown != null && _castCheck.FindCooldown(skill) is { } cooldown
            ? TimeSpan.FromSeconds(cooldown)
            : null;
    }

    private double MeasureReadyTime(SkillEntry skill)
    {
        return MeasureNow() + (MeasureSkillTime(skill) ?? _predictedMotion!.Character.State.AttackTime).TotalSeconds;
    }

    private float MeasureRange(Character? target, SkillEntry skill)
    {
        return AttackRange.Measure(_predictedMotion!.Character.Entry.Size.Radius, skill.Target.Distance,
            target?.Entry.Size.Radius ?? 0f);
    }

    private bool ContinueAttack(Character target, PredictedMotion predictedMotion, SkillEntry skill)
    {
        if (!CanAttack(target))
        {
            Log.Info($"the attack on {target.State.Name} stopped, because the target cannot be attacked now");

            return false;
        }

        if (_sendGuard!.IsSpent)
        {
            Log.Info($"the attack on {target.State.Name} stopped after {MaximumSendsWithoutFight} new sends with no "
                     + "fight");

            return false;
        }

        var now = MeasureNow();

        if (!_sendGuard.CanSend(now))
        {
            return true;
        }

        _isSendDue = false;
        _sendGuard.CountSend(now);

        SendAttack(predictedMotion, target, skill, null);

        return true;
    }

    private void FollowFight(CharacterCastEvent cast)
    {
        if (_predictedMotion is not { } predictedMotion || cast.WorldId != predictedMotion.Character.State.WorldId)
        {
            return;
        }

        _skillBag.CooldownClock.FollowFight(cast.SkillId, cast.FightState);
        StartServerCooldown(cast);

        if (cast.SkillId == _unansweredCastSkillId)
        {
            _unansweredCastSkillId = null;
        }
        predictedMotion.Character.Attack.ChangeFight(cast.FightId,
            cast.TargetPosition is { } targetPosition ? new Vector2(targetPosition.X, targetPosition.Y) : null);

        if (cast.FightState == FightStates.None || cast.FightState.HasFlag(FightStates.Stop))
        {
            _sendGuard?.CountFight();
        }

        if (cast.FightState == FightStates.None)
        {
            return;
        }

        Log.Info($"the fight of {predictedMotion.Character.State.Name} ended with {cast.FightState}");

        predictedMotion.EndAttack();
        _isSendDue = (cast.FightState & ~SendAgainStates) == 0;
    }

    private void FollowWalkEnd(MoveStates moveState)
    {
        _isSendDue = (moveState & ~SendAgainMoveStates) == 0;

        if ((moveState & (MoveStates.InRange | MoveStates.Cancel)) != MoveStates.InRange)
        {
            FinishRefusedCast();
        }
        else if (_skillRepeat.Skill is { } skill)
        {
            _skillRepeat.Delay(MeasureReadyTime(skill));
        }
    }

    private void FollowFailedAction(ActionFailedEvent failed)
    {
        if (failed.WorldId == _predictedMotion?.Character.State.WorldId)
        {
            _isSendDue = true;

            FinishRefusedCast();
        }
    }

    private void FollowHit(CharacterHitEvent hit)
    {
        if (Target is not { } target || hit.WorldId != target.State.WorldId
            || hit.SourceId != _predictedMotion?.Character.State.WorldId || hit.Target.Attributes.Hp != null
            || target.LifeTarget == null)
        {
            return;
        }

        Log.Info($"the gather on {target.State.Name} stopped, because a hit did not change its HP");

        StopRepeat();
        Stop();
    }

    private void FinishRefusedCast()
    {
        if (_isCasting && _predictedMotion is { IsAttacking: false, Character.Attack: var attack })
        {
            attack.Finish();

            if (attack.Skill is { } skill)
            {
                _skillBag.CooldownClock.Stop(skill.Id);
            }
        }
    }

    private void StartServerCooldown(CharacterCastEvent cast)
    {
        var isNewFight = cast.FightId != _lastFightId;

        _lastFightId = cast.FightId;

        if (isNewFight && (cast.FightState & FightStates.Off) == 0
                       && _skillTable.TryGetById(cast.SkillId, out var skill))
        {
            StartCooldown(skill);
        }
    }

    private void StartCooldown(SkillEntry skill)
    {
        if (_castCheck.FindCooldown(skill) is { } cooldown)
        {
            _skillBag.CooldownClock.Start(skill.Id, cooldown, DateTime.UtcNow);
        }
    }
}
