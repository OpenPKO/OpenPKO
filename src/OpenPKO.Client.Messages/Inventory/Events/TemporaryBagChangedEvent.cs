using System;
using OpenPKO.Client.Messages.Inventory.Data;

namespace OpenPKO.Client.Messages.Inventory.Events
{
    public class TemporaryBagChangedEvent : IServerEvent
    {
        public TemporaryBagChangedEvent(BagSync sync)
        {
            Sync = sync ?? throw new ArgumentNullException(nameof(sync));
        }

        public BagSync Sync { get; }
    }
}
