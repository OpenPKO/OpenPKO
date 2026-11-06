using System;
using System.Collections.Generic;
using System.Linq;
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
    Func<SkillEntry, CastRefusal?>? checkCooldown = null)
{
    private const int FirstConchSlot = (int)EquipmentSlot.Necklace;

    private const int LastConchSlot = (int)EquipmentSlot.Ring2;

    public bool IsBankOpen { get; set; }

    public CastRefusal? CheckUse(SkillEntry skill, CharacterState caster)
    {
        if (IsBankOpen)
        {
            return new CastRefusal(new LocalizedText("skill-check.bank-open"));
        }

        if (skillBag.Find(skill.Id) is { } bagSkill)
        {
            if (CheckBagSkill(skill, bagSkill, caster) is { } refusal)
            {
                return refusal;
            }
        }
        else if (!itemSkillIds.Contains(skill.Id))
        {
            return Refuse("skill-check.inactive", skill);
        }

        return checkCooldown?.Invoke(skill);
    }

    public static CastRefusal? CheckForm(SkillEntry skill, bool isOnBoat)
    {
        if (skill.IsBoatSkill == isOnBoat)
        {
            return null;
        }

        return new CastRefusal(new LocalizedText(isOnBoat ? "skill-check.not-at-sea" : "skill-check.not-on-land"));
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
        var isPartyMember = caster.TeamLeaderId > 0 && caster.TeamLeaderId == target.TeamLeaderId;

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

        switch (skill.Target.Type)
        {
            case SkillTargetType.Self:
                return isCaster ? null : Refuse("skill-check.self-only", skill);
            case SkillTargetType.Team:
                return isCaster || isPartyMember ? null : Refuse("skill-check.party-only", skill);
            // TODO: the life skill target checks of the original (messages 155-158 and 167).
            default:
                if (target.ControlType is >= CharacterControlType.MonsterTree
                    and <= CharacterControlType.MonsterDeadBoat)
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

        if (isCaster)
        {
            return Refuse("skill-check.harmful-on-self", skill);
        }

        return isPartyMember ? Refuse("skill-check.harmful-on-party", skill) : null;
    }

    private CastRefusal? CheckBagSkill(SkillEntry skill, BagSkill bagSkill, CharacterState caster)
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

        return bagSkill.ManaCost > caster.Mana ? Refuse("skill-check.no-mana", skill) : null;
    }

    private static CastRefusal Refuse(string key, SkillEntry skill)
    {
        return new CastRefusal(new LocalizedText(key, new Dictionary<string, object> { ["name"] = skill.Name }));
    }
}
