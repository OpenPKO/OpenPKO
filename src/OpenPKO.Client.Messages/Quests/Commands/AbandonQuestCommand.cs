namespace OpenPKO.Client.Messages.Quests.Commands
{
    public class AbandonQuestCommand : IServerCommand
    {
        public AbandonQuestCommand(int questId)
        {
            QuestId = questId;
        }

        public int QuestId { get; }
    }
}
