using Top.Client.Messages.Inventory.Data;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.Storage;

public interface IStorageAccess
{
    bool CanDeposit { get; }

    bool CanWithdraw { get; }

    bool Accepts(BagItem item, ItemTable items);
}
