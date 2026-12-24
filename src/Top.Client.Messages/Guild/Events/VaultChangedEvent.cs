using Top.Client.Messages.Inventory.Data;

namespace Top.Client.Messages.Guild.Events
{
    public record VaultChangedEvent(BagSync Sync) : IServerEvent;
}
