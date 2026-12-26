using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Messages.Quests.Events
{
    public class QuestLogStateChangedEvent : IServerEvent
    {
        public QuestLogStateChangedEvent(int questId, QuestLogState state)
        {
            QuestId = questId;
            State = state;
        }

        public int QuestId { get; }

        public QuestLogState State { get; }
    }
}
