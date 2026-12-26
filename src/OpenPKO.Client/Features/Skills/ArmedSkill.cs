using System;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Skills;

public class ArmedSkill
{
    public event Action? Changed;

    public SkillEntry? Skill { get; private set; }

    public static bool IsAtOnce(SkillEntry skill)
    {
        return skill.Target.Distance <= 0f || skill.Target.Type == SkillTargetType.Self;
    }

    public static CastKind FindCastKind(SkillEntry skill)
    {
        var isArea = skill.Target.Area?.Kind == SkillAreaKind.Area;

        if (IsAtOnce(skill))
        {
            return isArea ? CastKind.CasterPosition : CastKind.Self;
        }

        return isArea ? CastKind.Ground : CastKind.Character;
    }

    public static bool CanCastOn(SkillEntry skill, CharacterState caster, CharacterState target)
    {
        if (FindCastKind(skill) != CastKind.Character)
        {
            return false;
        }

        var isCaster = target.WorldId == caster.WorldId;

        return skill.Target.Type switch
        {
            SkillTargetType.Enemy => target is { IsDead: false, ControlType: CharacterControlType.Monster }
                                     || CastCheck.IsPlayerKillingEnemy(caster, target),
            SkillTargetType.Team => !target.IsDead && (isCaster || IsTeamMember(caster, target)),
            SkillTargetType.PlayerDead => target.IsDead && target.ControlType == CharacterControlType.Player,
            SkillTargetType.ExceptSelf => !isCaster && IsLiveCharacter(target),
            SkillTargetType.Repair or SkillTargetType.Tree or SkillTargetType.Mine or SkillTargetType.Fish
                or SkillTargetType.Salvage => !target.IsDead
                                              && CastCheck.FindLifeTarget(target.ControlType) == skill.Target.Type,
            _ => IsLiveCharacter(target),
        };
    }

    public void Arm(SkillEntry skill)
    {
        Skill = skill;

        Changed?.Invoke();
    }

    public void Cancel()
    {
        if (Skill == null)
        {
            return;
        }

        Skill = null;

        Changed?.Invoke();
    }

    public bool CanCastOn(CharacterState caster, CharacterState target)
    {
        return Skill is { } skill && CanCastOn(skill, caster, target);
    }

    private static bool IsTeamMember(CharacterState caster, CharacterState target)
    {
        return caster.TeamLeaderId != 0 && target.ControlType == CharacterControlType.Player
                                         && target.TeamLeaderId == caster.TeamLeaderId;
    }

    private static bool IsLiveCharacter(CharacterState target)
    {
        return !target.IsDead && target.ControlType is not (CharacterControlType.Npc or CharacterControlType.NpcEvent);
    }
}
