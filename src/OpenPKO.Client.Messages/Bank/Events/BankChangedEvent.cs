using OpenPKO.Client.Messages.Inventory.Data;

namespace OpenPKO.Client.Messages.Bank.Events
{
    public record BankChangedEvent(BagSync Sync) : IServerEvent;
}
