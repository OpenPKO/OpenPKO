using Top.Client.Messages.Inventory.Data;

namespace Top.Client.Messages.Bank.Events
{
    public record BankChangedEvent(BagSync Sync) : IServerEvent;
}
