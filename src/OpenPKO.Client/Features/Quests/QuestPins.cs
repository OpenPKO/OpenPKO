using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Client.Features.Quests;

public class QuestPins
{
    public const int MaximumCount = 3;

    private readonly List<int> _pinnedQuestIds;

    public QuestPins(bool isAutoPinOn, IEnumerable<int> pinnedQuestIds)
    {
        IsAutoPinOn = isAutoPinOn;
        _pinnedQuestIds = pinnedQuestIds.Distinct().Take(MaximumCount).ToList();
    }

    public bool IsAutoPinOn { get; private set; }

    public IReadOnlyList<int> PinnedQuestIds => _pinnedQuestIds;

    public bool IsPinned(int questId)
    {
        return _pinnedQuestIds.Contains(questId);
    }

    public bool CanPin(int questId)
    {
        return !IsPinned(questId) && _pinnedQuestIds.Count < MaximumCount;
    }

    public bool Pin(int questId)
    {
        if (!CanPin(questId))
        {
            return false;
        }

        _pinnedQuestIds.Add(questId);

        return true;
    }

    public bool Unpin(int questId)
    {
        return _pinnedQuestIds.Remove(questId);
    }

    public void ChangeAutoPin(bool isOn)
    {
        IsAutoPinOn = isOn;
    }

    public bool PinAcceptedQuest(int questId)
    {
        return IsAutoPinOn && Pin(questId);
    }

    public bool UnpinRemovedQuest(int questId, IReadOnlyList<LoggedQuest> quests)
    {
        if (!Unpin(questId))
        {
            return false;
        }

        if (IsAutoPinOn && quests.LastOrDefault(quest => quest.QuestId != questId && !IsPinned(quest.QuestId))
                is { } newest)
        {
            Pin(newest.QuestId);
        }

        return true;
    }

    public bool UnpinMissingQuests(IReadOnlyList<LoggedQuest> quests)
    {
        return _pinnedQuestIds.RemoveAll(questId => quests.All(quest => quest.QuestId != questId)) > 0;
    }
}
