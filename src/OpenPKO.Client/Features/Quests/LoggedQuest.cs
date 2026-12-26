using Top.Client.Messages.Quests.Data;

namespace Top.Client.Features.Quests;

public record LoggedQuest(int QuestId, QuestLogState State, string? Title = null, QuestDetails? Details = null);
