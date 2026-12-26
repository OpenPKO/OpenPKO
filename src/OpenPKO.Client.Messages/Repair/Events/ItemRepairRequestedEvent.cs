namespace OpenPKO.Client.Messages.Repair.Events
{
    public record ItemRepairRequestedEvent(string ItemName, int Gold) : IServerEvent;
}
