namespace OpenPKO.Client.Messages.Stall.Events
{
    public record StallOpenedEvent(uint SellerId) : IServerEvent;
}
