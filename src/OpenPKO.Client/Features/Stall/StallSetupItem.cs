using Top.Client.Messages.Inventory.Data;

namespace Top.Client.Features.Stall;

public record StallSetupItem(int BagSlot, BagItem Item, int Count, long Price);
