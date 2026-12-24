using Top.Client.Features.Storage;
using Top.Client.Messages.Bank.Commands;
using Top.Client.Messages.Bank.Events;
using Top.Client.Messages.Inventory.Data;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.Bank;

public class BankSession : IStorageAccess
{
    public ItemStorage Storage { get; } = new();

    public bool IsOpen { get; private set; }

    public bool CanDeposit => IsOpen;

    public bool CanWithdraw => IsOpen;

    public bool Accepts(BagItem item, ItemTable items)
    {
        return true;
    }

    public bool Change(BankChangedEvent changed)
    {
        Storage.Change(changed.Sync);

        if (changed.Sync.Type != BagSyncType.Initial)
        {
            return false;
        }

        IsOpen = true;

        return true;
    }

    public CloseBankCommand? Close(uint playerId)
    {
        if (!IsOpen)
        {
            return null;
        }

        IsOpen = false;

        return new CloseBankCommand(playerId);
    }

    public void CloseWithoutCommand()
    {
        IsOpen = false;
    }
}
