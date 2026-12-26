using Top.Client.Messages.Inventory.Data;

namespace Top.Client.Messages.Stall.Data
{
    public record StallItem(int Slot, int Count, long Price, BagItem Item);
}
