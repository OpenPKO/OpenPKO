using System.Collections.Generic;

namespace OpenPKO.Client.Messages.Inventory.Data
{
    public record BagSync(int? Capacity, IReadOnlyList<BagSlot> Slots)
    {
        public BagSyncType Type { get; init; }
    }
}
