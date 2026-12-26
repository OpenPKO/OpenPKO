using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Messages.Quests.Commands;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Messages.Quests.Events;

namespace OpenPKO.Client.Features.Quests;

public class QuestLog
{
    private readonly List<LoggedQuest> _quests = [];

    public IReadOnlyList<LoggedQuest> Quests => _quests;

    public int? SelectedQuestId { get; private set; }

    public LoggedQuest? Find(int questId)
    {
        return _quests.Find(quest => quest.QuestId == questId);
    }

    public IReadOnlyList<SyncQuestDetailsCommand> List(QuestLogListedEvent listed)
    {
        var known = _quests.ToDictionary(quest => quest.QuestId);

        _quests.Clear();
        _quests.AddRange(listed.Entries.Select(entry => known.TryGetValue(entry.QuestId, out var quest)
            ? quest with { State = entry.State }
            : new LoggedQuest(entry.QuestId, entry.State)));

        KeepSelection();

        return _quests.Select(quest => new SyncQuestDetailsCommand(quest.QuestId)).ToList();
    }

    public SyncQuestDetailsCommand Add(QuestLogAddedEvent added)
    {
        var index = _quests.FindIndex(quest => quest.QuestId == added.QuestId);

        if (index < 0)
        {
            _quests.Add(new LoggedQuest(added.QuestId, added.State));
        }
        else
        {
            _quests[index] = _quests[index] with { State = added.State };
        }

        KeepSelection();

        return new SyncQuestDetailsCommand(added.QuestId);
    }

    public bool ChangeState(QuestLogStateChangedEvent changed)
    {
        var index = _quests.FindIndex(quest => quest.QuestId == changed.QuestId);

        if (index < 0)
        {
            return false;
        }

        _quests[index] = _quests[index] with { State = changed.State };

        return true;
    }

    public void Remove(QuestLogRemovedEvent removed)
    {
        _quests.RemoveAll(quest => quest.QuestId == removed.QuestId);

        KeepSelection();
    }

    public bool SetDetails(QuestDetailsShownEvent shown)
    {
        var index = _quests.FindIndex(quest => quest.QuestId == shown.QuestId);

        if (index < 0)
        {
            return false;
        }

        _quests[index] = _quests[index] with { Title = shown.Title, Details = shown.Details };

        return true;
    }

    public SyncQuestDetailsCommand? Select(int questId)
    {
        if (Find(questId) == null)
        {
            return null;
        }

        SelectedQuestId = questId;

        return new SyncQuestDetailsCommand(questId);
    }

    public MarkupPart? FollowLink(int partIndex)
    {
        if (SelectedQuestId is not { } questId || Find(questId)?.Details is not { } details)
        {
            return null;
        }

        return FindLink(NpcDialog.ParseServerText(details.Text), partIndex);
    }

    public MarkupPart? FollowObjectiveLink(int questId, int objectiveIndex, int partIndex)
    {
        var objectives = Find(questId)?.Details?.Objectives ?? [];

        return objectiveIndex >= 0 && objectiveIndex < objectives.Count
            ? FindLink(MarkupParser.Parse(objectives[objectiveIndex].Text), partIndex)
            : null;
    }

    private static MarkupPart? FindLink(IReadOnlyList<MarkupPart> parts, int partIndex)
    {
        return partIndex >= 0 && partIndex < parts.Count && LinkPlaceLookup.IsPlaceLink(parts[partIndex])
            ? parts[partIndex]
            : null;
    }

    public IReadOnlyList<QuestProgress> ApplyProgress(QuestProgressChangedEvent progress)
    {
        var changes = new List<QuestProgress>();

        for (var index = 0; index < _quests.Count; index++)
        {
            if (_quests[index].Details is not { } details)
            {
                continue;
            }

            var objectives = details.Objectives.ToList();

            for (var objective = 0; objective < objectives.Count; objective++)
            {
                if (objectives[objective].Kind != progress.Kind || objectives[objective].TargetId != progress.TargetId)
                {
                    continue;
                }

                objectives[objective] = objectives[objective] with { CurrentCount = progress.CurrentCount };
                changes.Add(new QuestProgress(_quests[index].QuestId, objective));
            }

            _quests[index] = _quests[index] with { Details = details with { Objectives = objectives } };
        }

        return changes;
    }

    public IReadOnlyList<SyncQuestDetailsCommand> SyncItemObjectives(Func<int, int> countInBag)
    {
        return _quests
            .Where(quest => quest.Details?.Objectives.Any(objective => objective.Kind == QuestObjectiveKind.Item
                && Math.Min(countInBag(objective.TargetId), objective.Count) < objective.CurrentCount) == true)
            .Select(quest => new SyncQuestDetailsCommand(quest.QuestId))
            .ToList();
    }

    private void KeepSelection()
    {
        if (SelectedQuestId is { } questId && Find(questId) != null)
        {
            return;
        }

        SelectedQuestId = _quests.Count > 0 ? _quests[0].QuestId : null;
    }
}
