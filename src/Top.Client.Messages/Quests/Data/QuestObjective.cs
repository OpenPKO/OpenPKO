namespace Top.Client.Messages.Quests.Data
{
    public record QuestObjective(QuestObjectiveKind Kind, int TargetId, int Count, int CurrentCount, string Text);
}
