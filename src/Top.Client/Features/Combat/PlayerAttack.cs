using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Godot;
using Top.Client.Features.Characters;
using Top.Client.Features.Characters.Movement;
using Top.Client.Messages;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Contracts.Tables.Skills;
using Top.Logging;

namespace Top.Client.Features.Combat;

public partial class PlayerAttack : Node
{
    private const FightStates SendAgainStates = FightStates.TargetOut | FightStates.Stop | FightStates.NoExpend;

    private const MoveStates SendAgainMoveStates = MoveStates.Arrive | MoveStates.Block;

    private readonly List<IDisposable> _subscriptions = [];

    private PredictedMotion? _predictedMotion;

    private SkillTable _skillTable = null!;

    private AttackSendGuard? _sendGuard;

    private bool _isSendDue;

    [Export] public double SendInterval { get; set; } = 0.3;

    [Export] public int MaximumSendsWithoutFight { get; set; } = 3;

    public event Action? TargetChanged;

    public Character? Target { get; private set; }

    public int DefaultSkillId { get; set; }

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

    public void Setup(IServerConnection connection, PredictedMotion predictedMotion, SkillTable skillTable)
    {
        Release();

        _predictedMotion = predictedMotion;
        _skillTable = skillTable;

        _subscriptions.Add(connection.Subscribe<CharacterCastEvent>(FollowFight));
        _subscriptions.Add(connection.Subscribe<ActionFailedEvent>(FollowFailedAction));
        predictedMotion.AttackWalkEnded += FollowWalkEnd;

        SetProcess(true);
    }

    public void Release()
    {
        End();

        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();

        if (_predictedMotion is { } predictedMotion)
        {
            predictedMotion.AttackWalkEnded -= FollowWalkEnd;
        }

        _predictedMotion = null;

        SetProcess(false);
    }

    public bool CanAttack([NotNullWhen(true)] Character? character)
    {
        return character is { State.ControlType: CharacterControlType.Monster, IsDead: false }
               && _predictedMotion?.Character is { IsBoat: false, IsDead: false };
    }

    public void Start(Character target)
    {
        if ((target == Target && !_predictedMotion!.Character.Attack.IsFinishing) || !CanAttack(target))
        {
            return;
        }

        if (!_skillTable.TryGetById(DefaultSkillId, out var skill))
        {
            Log.Warning($"the attack on {target.State.Name} did not start, because the skill table has no default "
                        + $"skill {DefaultSkillId}");

            return;
        }

        Target = target;
        TargetChanged?.Invoke();
        _predictedMotion!.Character.Attack.Start(skill, target);
        _isSendDue = false;
        _sendGuard = new AttackSendGuard(SendInterval, MaximumSendsWithoutFight, MeasureNow());

        Log.Info($"attack on {target.State.Name} ({target.State.WorldId}) with skill {skill.Id}");

        _predictedMotion.MoveToAttack(target, skill.Id, MeasureRange(target, skill));
    }

    public void Stop()
    {
        if (Target == null)
        {
            return;
        }

        End();
        _predictedMotion!.Stop();
    }

    public override void _Process(double delta)
    {
        if (Target is not { } target || _predictedMotion is not { Character: var character } predictedMotion)
        {
            return;
        }

        var attack = character.Attack;

        if (!IsInstanceValid(target) || !target.IsInsideTree() || character.IsDead
            || attack.Skill is not { } skill)
        {
            End();

            return;
        }

        if (target.IsDead)
        {
            attack.Finish();
        }
        else if (predictedMotion.IsAttacking)
        {
            _isSendDue = false;
        }
        else if (!attack.IsFinishing && (!_isSendDue || !ContinueAttack(target, predictedMotion, skill)))
        {
            attack.Finish();
        }
    }

    private static double MeasureNow()
    {
        return Time.GetTicksMsec() / 1000.0;
    }

    private float MeasureRange(Character target, SkillEntry skill)
    {
        return _predictedMotion!.Character.Entry.Size.Radius + target.Entry.Size.Radius + skill.Target.Distance;
    }

    private bool ContinueAttack(Character target, PredictedMotion predictedMotion, SkillEntry skill)
    {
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

        predictedMotion.MoveToAttack(target, skill.Id, MeasureRange(target, skill));

        return true;
    }

    private void FollowFight(CharacterCastEvent cast)
    {
        if (_predictedMotion is not { } predictedMotion || cast.WorldId != predictedMotion.Character.State.WorldId)
        {
            return;
        }

        predictedMotion.Character.Attack.ChangeFight(cast.FightId,
            cast.TargetPosition is { } targetPosition ? new Vector2(targetPosition.X, targetPosition.Y) : null);

        if (cast.FightState == FightStates.None)
        {
            _sendGuard?.CountFight();

            return;
        }

        Log.Info($"the fight of {predictedMotion.Character.State.Name} ended with {cast.FightState}");

        predictedMotion.EndAttack();
        _isSendDue = (cast.FightState & ~SendAgainStates) == 0;
    }

    private void FollowWalkEnd(MoveStates moveState)
    {
        _isSendDue = (moveState & ~SendAgainMoveStates) == 0;
    }

    private void FollowFailedAction(ActionFailedEvent failed)
    {
        if (failed.WorldId == _predictedMotion?.Character.State.WorldId)
        {
            _isSendDue = true;
        }
    }

    private void End()
    {
        var hadTarget = Target != null;

        Target = null;
        _isSendDue = false;

        if (hadTarget)
        {
            TargetChanged?.Invoke();
        }

        if (_predictedMotion?.Character is { } character && IsInstanceValid(character))
        {
            character.Attack.End();
        }
    }
}
