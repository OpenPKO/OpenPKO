namespace OpenPKO.Client.Messages.Quests.Commands
{
    public class SyncQuestDetailsCommand : IServerCommand
    {
        public SyncQuestDetailsCommand(int questId)
        {
            QuestId = questId;
        }

        public int QuestId { get; }
    }
}
