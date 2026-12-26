using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Skills;

public class SkillBag
{
    private readonly List<BagSkill> _skills = [];

    public event Action? Changed;

    public IReadOnlyList<BagSkill> Skills => _skills;

    public CooldownClock CooldownClock { get; } = new();

    public int DefaultSkillId { get; private set; }

    public static int? FindTopLevel(SkillEntry skill, int job)
    {
        if (skill == null)
        {
            throw new ArgumentNullException(nameof(skill));
        }

        return skill.IsPlayerUpgradable && IsForJob(skill, job) ? skill.MaxLevel : null;
    }

    public static bool IsForJob(SkillEntry skill, int job)
    {
        if (skill == null)
        {
            throw new ArgumentNullException(nameof(skill));
        }

        return skill.RequiredJobIds.Length == 0 || skill.RequiredJobIds.Contains(job);
    }

    public static bool IsDisabled(SkillEntry skill, BagSkill bagSkill)
    {
        if (skill == null)
        {
            throw new ArgumentNullException(nameof(skill));
        }

        if (bagSkill == null)
        {
            throw new ArgumentNullException(nameof(bagSkill));
        }

        return !bagSkill.IsActive && !skill.ShowsAsUsable;
    }

    public BagSkill? Find(int skillId)
    {
        return _skills.Find(skill => skill.Id == skillId);
    }

    public void Change(SkillBagChangedEvent changed)
    {
        if (changed == null)
        {
            throw new ArgumentNullException(nameof(changed));
        }

        DefaultSkillId = changed.DefaultSkillId;

        if (changed.SyncType == SkillBagSyncType.Initial)
        {
            _skills.Clear();
            _skills.AddRange(changed.Skills);
        }
        else if (changed.SyncType is SkillBagSyncType.Add or SkillBagSyncType.Modify)
        {
            foreach (var skill in changed.Skills)
            {
                Put(skill);
            }
        }

        Changed?.Invoke();
    }

    public void Clear()
    {
        _skills.Clear();
        DefaultSkillId = 0;
        CooldownClock.Clear();

        Changed?.Invoke();
    }

    private void Put(BagSkill skill)
    {
        var index = _skills.FindIndex(held => held.Id == skill.Id);

        if (skill.Level == 0)
        {
            if (index >= 0)
            {
                _skills.RemoveAt(index);
            }
        }
        else if (index >= 0)
        {
            _skills[index] = skill;
        }
        else
        {
            _skills.Add(skill);
        }
    }
}
