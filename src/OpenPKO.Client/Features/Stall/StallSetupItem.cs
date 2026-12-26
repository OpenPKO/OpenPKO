using OpenPKO.Client.Messages.Inventory.Data;

namespace OpenPKO.Client.Features.Stall;

public record StallSetupItem(int BagSlot, BagItem Item, int Count, long Price);
