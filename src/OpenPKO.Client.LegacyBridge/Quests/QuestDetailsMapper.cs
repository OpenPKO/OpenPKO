using System.Linq;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Legacy.Protocol.Messages.Mission;

namespace OpenPKO.Client.LegacyBridge.Quests
{
    public static class QuestDetailsMapper
    {
        public static QuestDetails ToDetails(MissionContent content)
        {
            return new QuestDetails(
                content.Needs.Select(ToObjective).ToList(),
                content.PrizeSelectType == MissionContent.SelectOne ? QuestRewardMode.SelectOne : QuestRewardMode.All,
                content.Prizes.Select(ToReward).ToList(),
                content.Description);
        }

        public static QuestLogState ToState(byte state)
        {
            return state switch
            {
                MissionLog.Complete => QuestLogState.Complete,
                MissionLog.Failure => QuestLogState.Failed,
                _ => QuestLogState.InProgress
            };
        }

        private static QuestObjective ToObjective(MissionNeed need)
        {
            return need.Type switch
            {
                MissionNeed.Item => new QuestObjective(QuestObjectiveKind.Item, need.Id, need.Count, need.CurrentCount,
                    string.Empty),
                MissionNeed.Kill => new QuestObjective(QuestObjectiveKind.Kill, need.Id, need.Count, need.CurrentCount,
                    string.Empty),
                _ => new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, need.Text)
            };
        }

        private static QuestReward ToReward(MissionPrize prize)
        {
            var kind = prize.Type switch
            {
                MissionPrize.Item => QuestRewardKind.Item,
                MissionPrize.Money => QuestRewardKind.Money,
                MissionPrize.Fame => QuestRewardKind.Fame,
                MissionPrize.TradeTax => QuestRewardKind.TradeTax,
                MissionPrize.FairyExperience => QuestRewardKind.FairyExperience,
                _ => QuestRewardKind.Unknown
            };

            return new QuestReward(kind, prize.Value1, prize.Value2);
        }
    }
}
