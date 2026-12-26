namespace OpenPKO.Client.Messages.Stall.Events
{
    public record StallClosedEvent(uint SellerId) : IServerEvent;
}
