namespace OpenPKO.Client.Messages.Play.Commands
{
    public class TriggerEntityEventCommand : IServerCommand
    {
        public TriggerEntityEventCommand(uint entityId)
        {
            EntityId = entityId;
        }

        public uint EntityId { get; }
    }
}
