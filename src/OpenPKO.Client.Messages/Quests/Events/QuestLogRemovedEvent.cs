namespace OpenPKO.Client.Messages.Quests.Events
{
    public class QuestLogRemovedEvent : IServerEvent
    {
        public QuestLogRemovedEvent(int questId)
        {
            QuestId = questId;
        }

        public int QuestId { get; }
    }
}
