namespace OpenPKO.Client.Messages.Stall.Events
{
    public record StallNameChangedEvent(uint CharacterId, string Name) : IServerEvent;
}
