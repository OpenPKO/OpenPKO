using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.SkillStates;

public class SkillStateList(SkillStateTable table)
{
    private const int CoralItemType = 29;

    private List<SkillState> _states = [];

    public event Action<SkillStateChange>? Changed;

    public IReadOnlyList<SkillState> States => _states;

    public SkillState? Find(int id)
    {
        return _states.Find(state => state.Id == id);
    }

    public bool HasToggleState(SkillEntry skill)
    {
        return skill.Cast.ToggleStateId != 0 && Find(skill.Cast.ToggleStateId) != null;
    }

    public IReadOnlyList<EquipmentSlot> FindChargedSlots(IReadOnlyList<BagItem?> equipment, ItemTable items)
    {
        return _states.Select(state => state.Entry.ChargedEquipSlot)
            .OfType<int>()
            .Where(slot => slot < equipment.Count && equipment[slot] is { } item
                                                  && items.TryGetById(item.ItemId, out var entry)
                                                  && entry.TypeId == CoralItemType)
            .Select(slot => (EquipmentSlot)slot)
            .ToList();
    }

    public void Change(IReadOnlyList<CharacterSkillState> states, SkillStateListType type, DateTime now)
    {
        if (states == null)
        {
            throw new ArgumentNullException(nameof(states));
        }

        if (states.Count == 0 && type != SkillStateListType.Full)
        {
            return;
        }

        var changed = type == SkillStateListType.Cast ? new List<SkillState>(_states) : [];

        foreach (var state in states)
        {
            if (state.Level == 0 || !table.TryGetById(state.Id, out var entry))
            {
                continue;
            }

            var known = Find(state.Id);
            var listed = type == SkillStateListType.Full
                ? new SkillState(entry, state.Level, state.TimeLeft, now, state.Duration)
                : known != null ? known with { Level = state.Level }
                : new SkillState(entry, state.Level, null, now);
            var index = changed.FindIndex(other => other.Id == state.Id);

            if (index >= 0)
            {
                changed[index] = listed;
            }
            else
            {
                changed.Add(listed);
            }
        }

        Replace(changed);
    }

    public void Clear()
    {
        Replace([]);
    }

    private void Replace(List<SkillState> states)
    {
        var old = _states;

        _states = states;

        var added = states.Where(state => !old.Exists(other => other.Id == state.Id)).ToArray();
        var removed = old.Where(state => !states.Exists(other => other.Id == state.Id)).ToArray();
        var kept = states.Where(state => old.Exists(other => other.Id == state.Id)).ToArray();

        if (added.Length > 0 || removed.Length > 0
                             || kept.Any(state => !old.Find(other => other.Id == state.Id)!.HasSameLevelAndTime(state)))
        {
            Changed?.Invoke(new SkillStateChange(added, removed, kept));
        }
    }
}
