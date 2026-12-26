namespace OpenPKO.Client.Messages.Play.Events
{
    public record SideChangedEvent(uint WorldId, int Side) : IServerEvent;
}
