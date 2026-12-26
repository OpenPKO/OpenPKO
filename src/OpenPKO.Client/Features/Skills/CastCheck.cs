using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Skills;

public class CastCheck(
    SkillBag skillBag,
    IReadOnlyList<BagItem?> equipment,
    IReadOnlySet<int> itemSkillIds,
    StateRestrictions restrictions,
    Func<CharacterState> findPlayerCharacter,
    Func<SkillEntry, CastFailure?>? checkCooldown = null)
{
    private const int FirstConchSlot = (int)EquipmentSlot.Necklace;

    private const int LastConchSlot = (int)EquipmentSlot.Ring2;

    private static readonly Dictionary<SkillTargetType, string> LifeTargetFailureKeys = new()
    {
        [SkillTargetType.Tree] = "skill-check.tree-only",
        [SkillTargetType.Mine] = "skill-check.mine-only",
        [SkillTargetType.Fish] = "skill-check.fish-only",
        [SkillTargetType.Salvage] = "skill-check.salvage-only",
        [SkillTargetType.Repair] = "skill-check.cannot-repair",
    };

    public bool IsBankOpen { get; set; }

    public CastFailure? CheckArmPress(SkillEntry skill)
    {
        return CheckSkill(skill,
            restrictions.CanUseSkills ? null : new CastFailure(new LocalizedText("skill-check.cannot-use")));
    }

    public CastFailure? CheckFireClick(SkillEntry skill)
    {
        return CheckSkill(skill, CheckFireRestriction(skill));
    }

    public CastFailure? CheckAttackRestriction()
    {
        return restrictions.CanAttack ? null : new CastFailure(new LocalizedText("skill-check.attack-stopped"));
    }

    public CastFailure? CheckFireRestriction(SkillEntry skill)
    {
        if (skill.Id == skillBag.DefaultSkillId)
        {
            return CheckAttackRestriction();
        }

        return restrictions.CanUseSkills ? null : new CastFailure(new LocalizedText("skill-check.skill-stopped"));
    }

    public CastFailure? CheckCooldown(SkillEntry skill)
    {
        return checkCooldown?.Invoke(skill);
    }

    public static CastFailure? CheckForm(SkillEntry skill, bool isOnShip)
    {
        if (skill.IsShipSkill == isOnShip)
        {
            return null;
        }

        return new CastFailure(new LocalizedText(isOnShip ? "skill-check.not-at-sea" : "skill-check.not-on-land"));
    }

    public float? FindCooldown(SkillEntry skill)
    {
        if (!itemSkillIds.Contains(skill.Id))
        {
            return skillBag.Find(skill.Id)?.Cooldown;
        }

        return skill.Cast.Cooldown is { Script: null, Number: > 0f and var cooldown } ? cooldown : null;
    }

    public static CastFailure? CheckTarget(SkillEntry skill, CharacterState caster, CharacterState target)
    {
        var isCaster = target.WorldId == caster.WorldId;

        if (skill.Target.Type == SkillTargetType.PlayerDead)
        {
            return target is { ControlType: CharacterControlType.Player, IsDead: true }
                ? null
                : Fail("skill-check.dead-player-only", skill);
        }

        if (target.IsDead)
        {
            return Fail("skill-check.dead-target", skill);
        }

        if (skill.Target.Type is { } targetType && LifeTargetFailureKeys.TryGetValue(targetType, out var lifeTargetKey))
        {
            return FindLifeTarget(target.ControlType) == targetType ? null : Fail(lifeTargetKey, skill);
        }

        switch (skill.Target.Type)
        {
            case SkillTargetType.Self:
                return isCaster ? null : Fail("skill-check.self-only", skill);
            case SkillTargetType.Team:
                return isCaster || IsPartyMember(caster, target) ? null : Fail("skill-check.party-only", skill);
            default:
                if (target.IsResource)
                {
                    return Fail("skill-check.wrong-target", skill);
                }

                break;
        }

        if (skill.IsHelpful)
        {
            return target.ControlType == CharacterControlType.Monster
                ? Fail("skill-check.helpful-on-monster", skill)
                : null;
        }

        return FindHarmfulFailure(caster, target) is { } key ? Fail(key, skill) : null;
    }

    public static SkillTargetType? FindLifeTarget(CharacterControlType controlType) => controlType switch
    {
        CharacterControlType.MonsterTree => SkillTargetType.Tree,
        CharacterControlType.MonsterMine => SkillTargetType.Mine,
        CharacterControlType.MonsterFish => SkillTargetType.Fish,
        CharacterControlType.MonsterDeadShip => SkillTargetType.Salvage,
        CharacterControlType.MonsterRepairable => SkillTargetType.Repair,
        _ => null,
    };

    public static bool IsPlayerKillingEnemy(CharacterState attacker, CharacterState target)
    {
        return target is { ControlType: CharacterControlType.Player, IsDead: false }
               && FindHarmfulFailure(attacker, target) == null;
    }

    private static bool IsPartyMember(CharacterState caster, CharacterState target)
    {
        return caster.TeamLeaderId > 0 && caster.TeamLeaderId == target.TeamLeaderId;
    }

    private static string? FindHarmfulFailure(CharacterState caster, CharacterState target)
    {
        if (target.WorldId == caster.WorldId)
        {
            return "skill-check.harmful-on-self";
        }

        if (IsPartyMember(caster, target) || (caster.Side != 0 && caster.Side == target.Side))
        {
            return "skill-check.harmful-on-party";
        }

        if (caster.PlayerKilling == PlayerKillingFlags.None)
        {
            return target.ControlType == CharacterControlType.Player ? "skill-check.harmful-on-player" : null;
        }

        var isGuildMate = caster.GuildId > 0 && caster.GuildId == target.GuildId;

        return isGuildMate && (caster.PlayerKilling & PlayerKillingFlags.Guild) == 0
            ? "skill-check.harmful-on-guild"
            : null;
    }

    private CastFailure? CheckSkill(SkillEntry skill, CastFailure? restriction)
    {
        if (IsBankOpen)
        {
            return new CastFailure(new LocalizedText("skill-check.cannot-use"));
        }

        if (restriction != null)
        {
            return restriction;
        }

        if (skillBag.Find(skill.Id) is { } bagSkill)
        {
            if (CheckBagSkill(skill, bagSkill) is { } failure)
            {
                return failure;
            }
        }
        else if (!itemSkillIds.Contains(skill.Id))
        {
            return Fail("skill-check.inactive", skill);
        }

        return CheckCooldown(skill);
    }

    private CastFailure? CheckBagSkill(SkillEntry skill, BagSkill bagSkill)
    {
        if (!bagSkill.IsActive)
        {
            return Fail("skill-check.inactive", skill);
        }

        var conchSlots = skill.RequiredEquipment.SelectMany(group => group)
            .Where(match => match.Slot is >= FirstConchSlot and <= LastConchSlot)
            .Select(match => match.Slot)
            .Distinct()
            .ToList();

        if (conchSlots.Count > 0 && bagSkill.EnergyCost > conchSlots.Sum(slot => equipment[slot]?.Energy ?? 0))
        {
            return Fail("skill-check.no-energy", skill);
        }

        return bagSkill.SpCost > findPlayerCharacter().Sp ? Fail("skill-check.no-sp", skill) : null;
    }

    private static CastFailure Fail(string key, SkillEntry skill)
    {
        return new CastFailure(new LocalizedText(key, new Dictionary<string, object> { ["name"] = skill.Name }));
    }
}
