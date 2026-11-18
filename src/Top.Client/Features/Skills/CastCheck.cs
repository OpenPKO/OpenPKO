using System;
using System.Collections.Generic;
using System.Linq;
using Top.Client.Features.SkillStates;
using Top.Client.Messages.Inventory.Data;
using Top.Client.Messages.Play.Data;
using Top.Client.UI.Localization;
using Top.Contracts;
using Top.Contracts.Tables.Skills;

namespace Top.Client.Features.Skills;

public class CastCheck(
    SkillBag skillBag,
    IReadOnlyList<BagItem?> equipment,
    IReadOnlySet<int> itemSkillIds,
    StateRestrictions restrictions,
    Func<CharacterState> findPlayerCharacter,
    Func<SkillEntry, CastRefusal?>? checkCooldown = null)
{
    private const int FirstConchSlot = (int)EquipmentSlot.Necklace;

    private const int LastConchSlot = (int)EquipmentSlot.Ring2;

    private static readonly Dictionary<SkillTargetType, string> LifeTargetRefusalKeys = new()
    {
        [SkillTargetType.Tree] = "skill-check.tree-only",
        [SkillTargetType.Mine] = "skill-check.mine-only",
        [SkillTargetType.Fish] = "skill-check.fish-only",
        [SkillTargetType.Salvage] = "skill-check.salvage-only",
        [SkillTargetType.Repair] = "skill-check.cannot-repair",
    };

    public bool IsBankOpen { get; set; }

    public CastRefusal? CheckArmPress(SkillEntry skill)
    {
        return CheckSkill(skill,
            restrictions.CanUseSkills ? null : new CastRefusal(new LocalizedText("skill-check.cannot-use")));
    }

    public CastRefusal? CheckFireClick(SkillEntry skill)
    {
        return CheckSkill(skill, CheckFireRestriction(skill));
    }

    public CastRefusal? CheckAttackRestriction()
    {
        return restrictions.CanAttack ? null : new CastRefusal(new LocalizedText("skill-check.attack-stopped"));
    }

    public CastRefusal? CheckFireRestriction(SkillEntry skill)
    {
        if (skill.Id == skillBag.DefaultSkillId)
        {
            return CheckAttackRestriction();
        }

        return restrictions.CanUseSkills ? null : new CastRefusal(new LocalizedText("skill-check.skill-stopped"));
    }

    public CastRefusal? CheckCooldown(SkillEntry skill)
    {
        return checkCooldown?.Invoke(skill);
    }

    public static CastRefusal? CheckForm(SkillEntry skill, bool isOnShip)
    {
        if (skill.IsShipSkill == isOnShip)
        {
            return null;
        }

        return new CastRefusal(new LocalizedText(isOnShip ? "skill-check.not-at-sea" : "skill-check.not-on-land"));
    }

    public float? FindCooldown(SkillEntry skill)
    {
        if (!itemSkillIds.Contains(skill.Id))
        {
            return skillBag.Find(skill.Id)?.Cooldown;
        }

        return skill.Cast.Cooldown is { Script: null, Number: > 0f and var cooldown } ? cooldown : null;
    }

    public static CastRefusal? CheckTarget(SkillEntry skill, CharacterState caster, CharacterState target)
    {
        var isCaster = target.WorldId == caster.WorldId;

        if (skill.Target.Type == SkillTargetType.PlayerDead)
        {
            return target is { ControlType: CharacterControlType.Player, IsDead: true }
                ? null
                : Refuse("skill-check.dead-player-only", skill);
        }

        if (target.IsDead)
        {
            return Refuse("skill-check.dead-target", skill);
        }

        if (skill.Target.Type is { } targetType && LifeTargetRefusalKeys.TryGetValue(targetType, out var lifeTargetKey))
        {
            return FindLifeTarget(target.ControlType) == targetType ? null : Refuse(lifeTargetKey, skill);
        }

        switch (skill.Target.Type)
        {
            case SkillTargetType.Self:
                return isCaster ? null : Refuse("skill-check.self-only", skill);
            case SkillTargetType.Team:
                return isCaster || IsPartyMember(caster, target) ? null : Refuse("skill-check.party-only", skill);
            default:
                if (target.ControlType is >= CharacterControlType.MonsterTree
                    and <= CharacterControlType.MonsterDeadShip)
                {
                    return Refuse("skill-check.wrong-target", skill);
                }

                break;
        }

        if (skill.IsHelpful)
        {
            return target.ControlType == CharacterControlType.Monster
                ? Refuse("skill-check.helpful-on-monster", skill)
                : null;
        }

        return FindHarmfulRefusal(caster, target) is { } key ? Refuse(key, skill) : null;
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
               && FindHarmfulRefusal(attacker, target) == null;
    }

    private static bool IsPartyMember(CharacterState caster, CharacterState target)
    {
        return caster.TeamLeaderId > 0 && caster.TeamLeaderId == target.TeamLeaderId;
    }

    private static string? FindHarmfulRefusal(CharacterState caster, CharacterState target)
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

    private CastRefusal? CheckSkill(SkillEntry skill, CastRefusal? restriction)
    {
        if (IsBankOpen)
        {
            return new CastRefusal(new LocalizedText("skill-check.cannot-use"));
        }

        if (restriction != null)
        {
            return restriction;
        }

        if (skillBag.Find(skill.Id) is { } bagSkill)
        {
            if (CheckBagSkill(skill, bagSkill) is { } refusal)
            {
                return refusal;
            }
        }
        else if (!itemSkillIds.Contains(skill.Id))
        {
            return Refuse("skill-check.inactive", skill);
        }

        return CheckCooldown(skill);
    }

    private CastRefusal? CheckBagSkill(SkillEntry skill, BagSkill bagSkill)
    {
        if (!bagSkill.IsActive)
        {
            return Refuse("skill-check.inactive", skill);
        }

        var conchSlots = skill.RequiredEquipment.SelectMany(group => group)
            .Where(match => match.Slot is >= FirstConchSlot and <= LastConchSlot)
            .Select(match => match.Slot)
            .Distinct()
            .ToList();

        if (conchSlots.Count > 0 && bagSkill.EnergyCost > conchSlots.Sum(slot => equipment[slot]?.Energy ?? 0))
        {
            return Refuse("skill-check.no-energy", skill);
        }

        return bagSkill.ManaCost > findPlayerCharacter().Mana ? Refuse("skill-check.no-mana", skill) : null;
    }

    private static CastRefusal Refuse(string key, SkillEntry skill)
    {
        return new CastRefusal(new LocalizedText(key, new Dictionary<string, object> { ["name"] = skill.Name }));
    }
}
