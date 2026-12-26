namespace OpenPKO.Client.Messages.NpcDialog.Commands
{
    public class SelectNpcDialogQuestCommand : IServerCommand
    {
        public SelectNpcDialogQuestCommand(uint npcId, byte questIndex)
        {
            NpcId = npcId;
            QuestIndex = questIndex;
        }

        public uint NpcId { get; }

        public byte QuestIndex { get; }
    }
}
