namespace OpenPKO.Client.Messages.NpcDialog.Commands
{
    public class AcceptQuestCommand : IServerCommand
    {
        public AcceptQuestCommand(uint npcId)
        {
            NpcId = npcId;
        }

        public uint NpcId { get; }
    }
}
