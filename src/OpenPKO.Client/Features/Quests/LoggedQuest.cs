using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Features.Quests;

public record LoggedQuest(int QuestId, QuestLogState State, string? Title = null, QuestDetails? Details = null);
