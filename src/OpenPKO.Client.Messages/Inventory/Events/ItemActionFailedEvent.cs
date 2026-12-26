using OpenPKO.Client.Messages.Inventory.Data;

namespace OpenPKO.Client.Messages.Inventory.Events
{
    public class ItemActionFailedEvent : IServerEvent
    {
        public ItemActionFailedEvent(ItemActionFailure failure)
        {
            Failure = failure;
        }

        public ItemActionFailure Failure { get; }
    }
}
