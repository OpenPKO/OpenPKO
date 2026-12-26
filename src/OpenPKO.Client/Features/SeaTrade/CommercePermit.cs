using System.Linq;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.SeaTrade;

public record CommercePermit(int Level, int TaxPoints)
{
    public const int ItemTypeId = 45;

    public static CommercePermit? Find(CharacterInventory inventory, ItemTable items)
    {
        var stack = inventory.Bag.Take(inventory.BagCapacity).FirstOrDefault(stack =>
            stack != null && items.TryGetById(stack.ItemId, out var item) && item.TypeId == ItemTypeId);

        return stack == null ? null : new CommercePermit(stack.Energy, stack.MaxEnergy);
    }
}
