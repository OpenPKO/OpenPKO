using OpenPKO.Client.Messages.Inventory.Data;

namespace OpenPKO.Client.Messages.Stall.Data
{
    public record StallItem(int Slot, int Count, long Price, BagItem Item);
}
