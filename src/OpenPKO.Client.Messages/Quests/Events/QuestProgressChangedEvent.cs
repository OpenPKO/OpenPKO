using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Messages.Quests.Events
{
    public class QuestProgressChangedEvent : IServerEvent
    {
        public QuestProgressChangedEvent(QuestObjectiveKind kind, int targetId, int count, int currentCount)
        {
            Kind = kind;
            TargetId = targetId;
            Count = count;
            CurrentCount = currentCount;
        }

        public QuestObjectiveKind Kind { get; }

        public int TargetId { get; }

        public int Count { get; }

        public int CurrentCount { get; }
    }
}
