namespace OpenPKO.Client.Messages.Play.Events
{
    public record ItemUsedEvent(uint WorldId, int ItemId) : IServerEvent;
}
