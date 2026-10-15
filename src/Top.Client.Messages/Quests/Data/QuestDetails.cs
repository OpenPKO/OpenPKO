using System.Collections.Generic;

namespace Top.Client.Messages.Quests.Data
{
    public record QuestDetails(
        IReadOnlyList<QuestObjective> Objectives,
        QuestRewardMode RewardMode,
        IReadOnlyList<QuestReward> Rewards,
        string Text);
}
