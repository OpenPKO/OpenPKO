namespace OpenPKO.Client.Messages.NpcDialog.Commands
{
    public class OpenNpcDialogCommand : IServerCommand
    {
        public OpenNpcDialogCommand(uint npcId)
        {
            NpcId = npcId;
        }

        public uint NpcId { get; }
    }
}
