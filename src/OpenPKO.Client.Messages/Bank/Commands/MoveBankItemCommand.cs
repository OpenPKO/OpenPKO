using Top.Client.Messages.Storage.Data;

namespace Top.Client.Messages.Bank.Commands
{
    public record MoveBankItemCommand(uint WorldId, StorageMove Move) : IServerCommand;
}
