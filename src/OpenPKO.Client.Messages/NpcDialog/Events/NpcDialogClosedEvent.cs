namespace OpenPKO.Client.Messages.NpcDialog.Events
{
    public class NpcDialogClosedEvent : IServerEvent
    {
        public NpcDialogClosedEvent(uint npcId)
        {
            NpcId = npcId;
        }

        public uint NpcId { get; }
    }
}
