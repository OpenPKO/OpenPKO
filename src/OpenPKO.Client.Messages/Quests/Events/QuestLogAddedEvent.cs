using Top.Client.Messages.Quests.Data;

namespace Top.Client.Messages.Quests.Events
{
    public class QuestLogAddedEvent : IServerEvent
    {
        public QuestLogAddedEvent(int questId, QuestLogState state)
        {
            QuestId = questId;
            State = state;
        }

        public int QuestId { get; }

        public QuestLogState State { get; }
    }
}
