using System.Collections.Generic;
using System.Linq;
using Top.Client.Features.Combat;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.SkillStates;

public class StateListQueue(HitQueue hitQueue)
{
    private readonly List<QueuedStateList> _lists = [];

    public void Add(uint worldId, IReadOnlyList<CharacterSkillState> states, SkillStateListType type)
    {
        _lists.Add(new QueuedStateList(worldId, states, type, hitQueue.ListQueued(worldId)));
    }

    public IReadOnlyList<QueuedStateList> TakeReady()
    {
        if (_lists.Count == 0)
        {
            return [];
        }

        var ready = _lists.FindAll(queued => !queued.HitsAhead.Any(hitQueue.IsQueued));

        _lists.RemoveAll(ready.Contains);

        return ready;
    }

    public void Clear()
    {
        _lists.Clear();
    }
}
