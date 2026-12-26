namespace OpenPKO.Client.Messages.NpcDialog.Commands
{
    public class SelectNpcDialogOptionCommand : IServerCommand
    {
        public SelectNpcDialogOptionCommand(uint npcId, byte pageId, byte optionIndex)
        {
            NpcId = npcId;
            PageId = pageId;
            OptionIndex = optionIndex;
        }

        public uint NpcId { get; }

        public byte PageId { get; }

        public byte OptionIndex { get; }
    }
}
