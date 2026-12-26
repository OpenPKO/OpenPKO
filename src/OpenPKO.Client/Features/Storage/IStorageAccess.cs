using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Storage;

public interface IStorageAccess
{
    bool CanDeposit { get; }

    bool CanWithdraw { get; }

    bool Accepts(BagItem item, ItemTable items);
}
