using OpenPKO.Client.Messages.Inventory.Data;

namespace OpenPKO.Client.Messages.Guild.Events
{
    public record VaultChangedEvent(BagSync Sync) : IServerEvent;
}
